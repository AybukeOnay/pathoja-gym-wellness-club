using BusinessLayer.DTOs.CategoryBranch.Admin;
using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Abstract
{
    public interface ICategoryBranchService : IGenericService<CategoryBranch>
    {
        Task<CategoryBranchAssignmentDto?> GetAssignmentAsync(int? branchId);
        Task UpdateAssignmentAsync(CategoryBranchUpdateDto dto);
    }
}
