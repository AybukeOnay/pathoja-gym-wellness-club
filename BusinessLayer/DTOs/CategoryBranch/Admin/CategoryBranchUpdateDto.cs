using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.CategoryBranch.Admin
{
    public class CategoryBranchUpdateDto
    {
        public int BranchId { get; set; }
        public List<int> CategoryIds { get; set; } = new();
    }
}
