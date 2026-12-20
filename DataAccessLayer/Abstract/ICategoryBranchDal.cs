using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public enum CategoryBranchSaveResult
    {
        Saved,
        InvalidBranch,
        InvalidCategory
    }

    public interface ICategoryBranchDal : IGenericDal<CategoryBranch>
    {
        Task<List<Branch>> GetActiveBranchesForAdminAsync();
        Task<List<Category>> GetCategoriesForBranchAsync(int branchId);
        Task<List<int>> GetActiveCategoryIdsAsync(int branchId);
        Task<CategoryBranchSaveResult> SaveBranchCategoriesAsync(int branchId, List<int> categoryIds);
    }
}
