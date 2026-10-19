using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.ProductPrice.Admin
{
    public class ProductPriceCreateDto
    {
        public int ProductId { get; set; }
        public int ProductFeatureId { get; set; }
        public int BranchId { get; set; }
        public int CurrencyId { get; set; }
        public decimal? Price { get; set; }
        public int? CampaignId { get; set; }
    }
}
