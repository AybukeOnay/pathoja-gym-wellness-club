using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Category
{
    public class CategoryListDto
    {
        public int Id { get; set; }
        public string CategorySlug { get; set; } = string.Empty;
        public string? Title { get; set; } = string.Empty;        
        public string? Description { get; set; }                 
        public string? ImageUrl { get; set; } = string.Empty;     
        public List<string> Branches { get; set; } = new List<string>(); 
        public List<int> BranchIds { get; set; } = new();
        public bool IsWide { get; set; } = false;
    }
}
