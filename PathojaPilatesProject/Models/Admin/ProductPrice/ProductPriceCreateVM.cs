using BusinessLayer.DTOs.ProductPrice.Admin;

namespace PathojaPilatesProject.Models.Admin.ProductPrice
{
    public class ProductPriceCreateVM
    {
        public ProductPriceCreateDto Price { get; set; } = new();
        public ProductPriceCreateOptionsDto Options { get; set; } = new();
    }
}
