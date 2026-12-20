using BusinessLayer.DTOs.Category.Admin;
namespace BusinessLayer.Abstract;
public interface ICategoryAdminService
{
    Task<CategoryAdminPageDto> GetPageAsync(string? search,int? branchId,bool? active,int page);
    Task<CategoryEditDto?> GetForEditAsync(int id);
    Task<List<CategoryAdminOptionDto>> GetParentOptionsAsync(int? currentId=null);
    Task<List<CategoryAdminOptionDto>> GetPackageCategoryOptionsAsync(int branchId);
    Task<int> SaveAsync(CategoryEditDto dto);
}
