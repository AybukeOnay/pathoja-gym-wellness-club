using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Category.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using FluentValidation;
using FluentValidation.Results;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
namespace BusinessLayer.Concrete;
public class CategoryAdminManager:ICategoryAdminService
{
    private readonly ICategoryDal _dal;private readonly ILanguageDal _languages;private readonly IValidator<CategoryEditDto> _validator;
    public CategoryAdminManager(ICategoryDal dal,ILanguageDal languages,IValidator<CategoryEditDto> validator){_dal=dal;_languages=languages;_validator=validator;}
    private static string Name(Category c)=>c.Category_L.FirstOrDefault(l=>l.Language?.Code=="TR")?.Name??c.Slug;
    public async Task<CategoryAdminPageDto> GetPageAsync(string? search,int? branchId,bool? active,int page){
        var result=await _dal.GetCategoryAdminPageAsync(search?.Trim(),branchId,active,page,10);
        return new(){PageNumber=result.Page,TotalCount=result.TotalCount,Items=result.Items.Select(c=>new CategoryAdminListDto{Id=c.Id,Name=Name(c),ParentName=c.ParentCategory==null?null:Name(c.ParentCategory),Active=c.Active,Version=CategoryAdminState.Version(c),BranchNames=c.CategoryBranches.Where(b=>b.Active && b.Branch.Active).Select(b=>b.Branch.Name).OrderBy(n=>n).ToList()}).ToList()};
    }
    public async Task<CategoryEditDto?> GetForEditAsync(int id){
        var graph=await _dal.GetCategoryAdminGraphAsync();var c=graph.FirstOrDefault(c=>c.Id==id);if(c==null)return null;
        var subtree=new HashSet<int>{id};bool expanded;do{expanded=false;foreach(var node in graph.Where(n=>n.ParentCategoryId.HasValue && subtree.Contains(n.ParentCategoryId.Value)))expanded|=subtree.Add(node.Id);}while(expanded);
        var sold=(await _dal.GetSoldCategoryIdsAsync()).Any(subtree.Contains);
        var tr=c.Category_L.FirstOrDefault(l=>l.Language?.Code=="TR");
        return new(){HasSales=sold,LockedBranchIds=sold?c.CategoryBranches.Where(b=>b.Active && b.Branch.Active).Select(b=>b.BranchId).ToList():new(),Id=c.Id,Version=CategoryAdminState.Version(c),Name=tr?.Name??c.Slug,Header=tr?.Header,Description=tr?.Description,ParentCategoryId=c.ParentCategoryId,Active=c.Active,BranchIds=c.CategoryBranches.Where(b=>b.Active && b.Branch.Active).Select(b=>b.BranchId).ToList()};
    }
    public async Task<List<CategoryAdminOptionDto>> GetParentOptionsAsync(int? currentId=null){
        var all=await _dal.GetCategoryAdminGraphAsync();var excluded=new HashSet<int>();if(currentId.HasValue)excluded.Add(currentId.Value);
        bool changed;do{changed=false;foreach(var c in all.Where(c=>c.ParentCategoryId.HasValue && excluded.Contains(c.ParentCategoryId.Value)))changed|=excluded.Add(c.Id);}while(changed);
        return all.Where(c=>!excluded.Contains(c.Id)).Select(c=>new CategoryAdminOptionDto{Id=c.Id,Text=(c.ParentCategory==null?Name(c):Name(c.ParentCategory)+" / "+Name(c))+(!c.Active?" (Pasif)":"")}).OrderBy(c=>c.Text).ToList();
    }
    public async Task<List<CategoryAdminOptionDto>> GetPackageCategoryOptionsAsync(int branchId){
        var all=await _dal.GetCategoryAdminGraphAsync();
        bool Available(Category c){var seen=new HashSet<int>();while(true){if(!c.Active || !seen.Add(c.Id))return false;if(!c.ParentCategoryId.HasValue)return true;var parent=all.FirstOrDefault(x=>x.Id==c.ParentCategoryId);if(parent==null)return false;c=parent;}}
        return all.Where(c=>Available(c) && !all.Any(x=>x.ParentCategoryId==c.Id) && c.CategoryBranches.Any(b=>b.Active && b.BranchId==branchId && b.Branch.Active)).Select(c=>new CategoryAdminOptionDto{Id=c.Id,Text=c.ParentCategory==null?Name(c):Name(c.ParentCategory)+" / "+Name(c)}).OrderBy(c=>c.Text).ToList();
    }
    public async Task<int> SaveAsync(CategoryEditDto dto){
        var normalized=new CategoryEditDto{Id=dto.Id,Version=dto.Version,Name=dto.Name?.Trim()??"",Header=string.IsNullOrWhiteSpace(dto.Header)?null:dto.Header.Trim(),Description=string.IsNullOrWhiteSpace(dto.Description)?null:dto.Description.Trim(),ParentCategoryId=dto.ParentCategoryId,Active=dto.Active,BranchIds=dto.BranchIds?.Distinct().ToList()??new()};
        var validation=await _validator.ValidateAsync(normalized);if(!validation.IsValid)throw new ValidationException(validation.Errors);
        var language=(await _languages.GetAllAsync()).FirstOrDefault(l=>l.Active && l.Code=="TR");if(language==null)throw Error("","Aktif Türkçe dil tanımı bulunamadı.");
        var slug=normalized.Name.Replace('İ','i').ToLowerInvariant().Replace('ı','i').Replace('ş','s').Replace('ğ','g').Replace('ç','c').Replace('ö','o').Replace('ü','u').Normalize(NormalizationForm.FormD);
        slug=new string(slug.Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray());slug=Regex.Replace(slug,"[^a-z0-9]+","-").Trim('-');if(slug.Length==0)slug="kategori";
        var candidate=new Category{Id=normalized.Id,ParentCategoryId=normalized.ParentCategoryId,Active=normalized.Active,Slug=slug,Category_L=new List<Category_L>{new(){LanguageId=language.Id,Name=normalized.Name,Header=normalized.Header,Description=normalized.Description}}};
        var result=await _dal.SaveCategoryForAdminAsync(candidate,normalized.BranchIds,normalized.Version);
        if(result.Result==CategoryAdminSaveResult.Saved)return result.Id;
        var failure=result.Result switch{
            CategoryAdminSaveResult.SalesParentLocked=>("ParentCategoryId","Paket satışı bulunan kategorinin üst kategorisi değiştirilemez. İsim değişikliği yapabilirsiniz."),
            CategoryAdminSaveResult.SalesBranchesLocked=>("BranchIds","Paket satışı bulunan kategorinin mevcut şube bağlantıları kaldırılamaz. Yalnızca ek şube seçebilirsiniz."),
            CategoryAdminSaveResult.Conflict=>("Version","Kategori başka bir işlemde değişti. Paneli kapatıp yeniden açınız."),
            CategoryAdminSaveResult.NotFound=>("","Kategori bulunamadı."),
            CategoryAdminSaveResult.InvalidParent=>("ParentCategoryId","Kategori kendisine veya alt kategorisine bağlanamaz."),
            CategoryAdminSaveResult.InactiveParent=>("ParentCategoryId","Aktif kategori için aktif bir üst kategori seçiniz."),
            CategoryAdminSaveResult.ParentHasProducts=>("ParentCategoryId","Bu kategoride paketler var. Paket tanımlı kategoriye ilk alt kategori eklenemez."),
            CategoryAdminSaveResult.ActiveChildren=>("Active","Önce aktif alt kategorileri pasife alınız. Mevcut paket ve satış kayıtları korunur."),
            CategoryAdminSaveResult.InvalidBranches=>("BranchIds","Seçilen şubelerden biri pasif veya bulunamadı."),
            CategoryAdminSaveResult.DuplicateName=>("Name","Bu üst kategori altında aynı isimli bir kategori zaten var."),
            _=>("","Kategori kaydedilemedi. Dil tanımlarını kontrol ediniz.")};
        throw Error(failure.Item1,failure.Item2);
    }
    private static ValidationException Error(string field,string message)=>new(new[]{new ValidationFailure(field,message)});
}
