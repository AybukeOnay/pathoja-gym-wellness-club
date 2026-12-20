using BusinessLayer.DTOs.Product.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PathojaPilatesProject.Models.Admin.Product
{
    public class ProductCreateVM
    {
        public ProductCreateDto Product { get; set; } = new();
        public List<SelectListItem> Branches { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
    }
}
