using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.CategoryBranch.Admin
{
    public class CategoryBranchAssignmentDto
    {
        public int? BranchId { get; set; }
        public List<CategoryBranchItemDto> Branches { get; set; } = new();
        public List<CategoryBranchItemDto> Categories { get; set; } = new();
    }
}
