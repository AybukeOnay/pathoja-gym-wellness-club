using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.ProductPrice.Admin
{
    public class ProductPriceListDto
    {
        public int Id { get; set; }
        public int? ProductFeatureId { get; set; }
        public int? TotalLessonCount { get; set; }
        public int? LessonDurationMinutes { get; set; }
        public bool? IsCancellable { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string? TeacherName { get; set; }
        public string CurrencyCode { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal NetPrice { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool Active { get; set; }
        public string? CampaignName { get; set; }
    }
}
