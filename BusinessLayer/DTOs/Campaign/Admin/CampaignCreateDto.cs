using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Campaign.Admin
{
    public class CampaignCreateDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Details { get; set; }
        public int CurrencyId { get; set; }
        public string DiscountType { get; set; } = "percentage";
        public decimal? DiscountValue { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool Active { get; set; } = true;
    }
}
