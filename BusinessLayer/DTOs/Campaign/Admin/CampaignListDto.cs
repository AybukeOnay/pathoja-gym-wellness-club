using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Campaign.Admin
{
    public class CampaignListDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Details { get; set; }
        public string CurrencyCode { get; set; } = string.Empty;
        public bool CurrencyActive { get; set; }
        public string DiscountType { get; set; } = string.Empty;
        public decimal? DiscountValue { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool Active { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
