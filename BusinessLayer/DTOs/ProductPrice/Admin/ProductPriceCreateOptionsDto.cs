using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.ProductPrice.Admin
{
    public class ProductPriceCreateOptionsDto
    {
        public string ProductName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public bool CanDefinePrice { get; set; }
        public List<ProductPriceOptionDto> Features { get; set; } = new();
        public List<ProductPriceOptionDto> Branches { get; set; } = new();
        public List<ProductPriceOptionDto> Currencies { get; set; } = new();
        public List<ProductPriceCampaignOptionDto> Campaigns { get; set; } = new();
    }
}
