using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.ProductPrice.Admin
{
    public class ProductPriceCampaignOptionDto
    {
        public int Id { get; set; }
        public int CurrencyId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal? DiscountPercentage { get; set; }
        public decimal? DiscountAmount { get; set; }
    }
}
