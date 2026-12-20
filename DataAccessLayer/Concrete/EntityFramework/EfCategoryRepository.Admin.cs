using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
namespace DataAccessLayer.Concrete.EntityFramework;
public partial class EfCategoryRepository
{
    private IQueryable<Category> AdminGraph() => _context.Category.AsNoTracking()
        .Include(c=>c.Category_L).ThenInclude(l=>l.Language)
        .Include(c=>c.CategoryBranches).ThenInclude(b=>b.Branch)
        .Include(c=>c.ParentCategory).ThenInclude(c=>c!.Category_L).ThenInclude(l=>l.Language).AsSplitQuery();
    public Task<List<int>> GetSoldCategoryIdsAsync()=>_context.MemberPackageGroup.AsNoTracking().Select(s=>s.Product.CategoryId).Distinct().ToListAsync();
    public Task<List<Category>> GetCategoryAdminGraphAsync()=>AdminGraph().ToListAsync();
    public async Task<(List<Category> Items,int TotalCount,int Page)> GetCategoryAdminPageAsync(string? search,int? branchId,bool? active,int page,int pageSize)
    {
        var query=AdminGraph();
        if(active.HasValue)query=query.Where(c=>c.Active==active.Value);
        if(branchId.HasValue)query=query.Where(c=>c.CategoryBranches.Any(b=>b.BranchId==branchId && b.Active));
        if(!string.IsNullOrWhiteSpace(search)){
            var term="%"+search.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";
            query=query.Where(c=>c.Category_L.Any(l=>l.Language.Code=="TR" && EF.Functions.ILike(l.Name,term,"\\")));
        }
        var count=await query.CountAsync();pageSize=Math.Clamp(pageSize,1,100);page=Math.Clamp(page,1,Math.Max(1,(int)Math.Ceiling(count/(double)pageSize)));
        var items=await query.OrderBy(c=>c.Category_L.Where(l=>l.Language.Code=="TR").Select(l=>l.Name).FirstOrDefault()).ThenBy(c=>c.Id).Skip((page-1)*pageSize).Take(pageSize).ToListAsync();
        return(items,count,page);
    }
    public async Task<(CategoryAdminSaveResult Result,int Id)> SaveCategoryForAdminAsync(Category candidate,List<int> branchIds,string? version)
    {
        await using var tx=await _context.Database.BeginTransactionAsync();
        await _context.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(73100421)");
        await _context.Database.ExecuteSqlRawAsync("SELECT 1 FROM \"Branch\" ORDER BY \"Id\" FOR UPDATE");
        await _context.Database.ExecuteSqlRawAsync("SELECT 1 FROM \"Category\" ORDER BY \"Id\" FOR UPDATE");
        var categories=await _context.Category.Include(c=>c.Category_L).ThenInclude(l=>l.Language).Include(c=>c.CategoryBranches).ToListAsync();
        var current=candidate.Id==0?null:categories.FirstOrDefault(c=>c.Id==candidate.Id);
        if(candidate.Id!=0 && current==null)return(CategoryAdminSaveResult.NotFound,0);
        if(current!=null && CategoryAdminState.Version(current)!=version)return(CategoryAdminSaveResult.Conflict,current.Id);
        var selected=branchIds.Distinct().ToArray();
        var activeBranches=await _context.Branch.Where(b=>b.Active).Select(b=>b.Id).ToArrayAsync();
        if(selected.Except(activeBranches).Any())return(CategoryAdminSaveResult.InvalidBranches,0);
        if(current!=null){
            var subtree=new HashSet<int>{current.Id};bool expanded;
            do{expanded=false;foreach(var c in categories.Where(c=>c.ParentCategoryId.HasValue && subtree.Contains(c.ParentCategoryId.Value)))expanded|=subtree.Add(c.Id);}while(expanded);
            if(await _context.MemberPackageGroup.AnyAsync(s=>subtree.Contains(s.Product.CategoryId))){
                if(candidate.ParentCategoryId!=current.ParentCategoryId)return(CategoryAdminSaveResult.SalesParentLocked,current.Id);
                var protectedBranches=current.CategoryBranches.Where(b=>b.Active && activeBranches.Contains(b.BranchId)).Select(b=>b.BranchId);
                if(protectedBranches.Except(selected).Any())return(CategoryAdminSaveResult.SalesBranchesLocked,current.Id);
            }
        }
        if(candidate.ParentCategoryId.HasValue){
            var parent=categories.FirstOrDefault(c=>c.Id==candidate.ParentCategoryId);
            if(parent==null)return(CategoryAdminSaveResult.InvalidParent,0);
            var visited=new HashSet<int>();var ancestor=parent;
            while(ancestor!=null){
                if(ancestor.Id==candidate.Id || !visited.Add(ancestor.Id))return(CategoryAdminSaveResult.InvalidParent,0);
                if(candidate.Active && !ancestor.Active)return(CategoryAdminSaveResult.InactiveParent,0);
                ancestor=ancestor.ParentCategoryId.HasValue?categories.FirstOrDefault(c=>c.Id==ancestor.ParentCategoryId):null;
            }
            if(!categories.Any(c=>c.ParentCategoryId==parent.Id) && await _context.Product.AnyAsync(p=>p.CategoryId==parent.Id))return(CategoryAdminSaveResult.ParentHasProducts,0);
        }
        if(!candidate.Active && categories.Any(c=>c.ParentCategoryId==candidate.Id && c.Active))return(CategoryAdminSaveResult.ActiveChildren,0);
        var localized=candidate.Category_L.Single();
        if(!await _context.Language.AnyAsync(l=>l.Id==localized.LanguageId && l.Active && l.Code=="TR"))return(CategoryAdminSaveResult.InvalidLanguage,0);
        var compare=CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        if(categories.Any(c=>c.Id!=candidate.Id && c.ParentCategoryId==candidate.ParentCategoryId && c.Category_L.Any(l=>l.LanguageId==localized.LanguageId && compare.Compare(l.Name.Trim(),localized.Name,CompareOptions.IgnoreCase)==0)))return(CategoryAdminSaveResult.DuplicateName,0);
        if(current==null){
            var baseSlug=candidate.Slug;var suffix=1;
            while(categories.Any(c=>c.Slug==candidate.Slug))candidate.Slug=baseSlug[..Math.Min(baseSlug.Length,110)]+"-"+(++suffix);
            current=candidate;current.CategoryBranches=new List<CategoryBranch>();_context.Category.Add(current);
        } else {
            current.ParentCategoryId=candidate.ParentCategoryId;current.Active=candidate.Active;
            var text=current.Category_L.FirstOrDefault(l=>l.LanguageId==localized.LanguageId);
            if(text==null)current.Category_L.Add(localized);
            else{text.Name=localized.Name;text.Header=localized.Header;text.Description=localized.Description;}
        }
        foreach(var relation in current.CategoryBranches.Where(b=>activeBranches.Contains(b.BranchId)))relation.Active=selected.Contains(relation.BranchId);
        foreach(var id in selected.Where(id=>!current.CategoryBranches.Any(b=>b.BranchId==id)))current.CategoryBranches.Add(new CategoryBranch{BranchId=id,Active=true});
        await _context.SaveChangesAsync();await tx.CommitAsync();return(CategoryAdminSaveResult.Saved,current.Id);
    }
}
