using BusinessLayer.DTOs.ProductPrice.Admin;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.ProductPrice
{
    public class ProductPriceListVM
    {
        public ProductPriceListPageDto Prices { get; set; } = new();
        public AdminPaginationVM Pagination { get; set; } = new();
    }
}
