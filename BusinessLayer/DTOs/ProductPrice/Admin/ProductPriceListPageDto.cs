using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.ProductPrice.Admin
{
    public class ProductPriceListPageDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public bool ProductActive { get; set; }
        public bool CanDefinePrice { get; set; }
        public List<ProductPriceFeatureSummaryDto> Features { get; set; } = new();
        public List<ProductPriceListDto> Items { get; set; } = new();
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }
}
