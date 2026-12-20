using BusinessLayer.DTOs.Product.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.Product
{
    public class ProductListVM
    {
        public int? CategoryId { get; set; }
        public List<ProductListDto> Items { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
        public AdminPaginationVM Pagination{ get; set; } = new();
        public string Status { get; set; } = "all";
        public int? BranchId { get; set; }
        public List<SelectListItem> Branches { get; set; } = new();
    }
}
