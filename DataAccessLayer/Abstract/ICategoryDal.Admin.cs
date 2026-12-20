using EntityLayer.Concrete;
namespace DataAccessLayer.Abstract;
public enum CategoryAdminSaveResult { Saved,NotFound,Conflict,InvalidParent,ParentHasProducts,InvalidBranches,DuplicateName,InvalidLanguage,InactiveParent,ActiveChildren,SalesParentLocked,SalesBranchesLocked }
public partial interface ICategoryDal
{
    Task<List<Category>> GetCategoryAdminGraphAsync();
    Task<List<int>> GetSoldCategoryIdsAsync();
    Task<(List<Category> Items,int TotalCount,int Page)> GetCategoryAdminPageAsync(string? search,int? branchId,bool? active,int page,int pageSize);
    Task<(CategoryAdminSaveResult Result,int Id)> SaveCategoryForAdminAsync(Category category,List<int> branchIds,string? version);
}
