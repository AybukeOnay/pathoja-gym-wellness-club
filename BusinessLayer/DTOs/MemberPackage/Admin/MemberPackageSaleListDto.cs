using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.MemberPackage.Admin
{
    public class MemberPackageSaleListDto
    {
        public int Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = string.Empty;
        public string? TeacherName { get; set; }

        public DateTime SoldAt { get; set; }
        public int ParticipantCount { get; set; }
        public int TotalLessonCount { get; set; }
        public bool IsCancellable { get; set; }
        public int? LessonDurationMinutes { get; set; }
        public string? CampaignName { get; set; }
        public decimal TotalOriginalPrice => Members.Sum(x => x.OriginalPrice);
        public decimal TotalDiscount => Members.Sum(x => x.TotalDiscount);
        public decimal CurrentTotalPrice => Members.Sum(x => x.CurrentPrice);
        public decimal TotalSalePrice { get; set; }

        public List<MemberPackageSalePersonDto> Members { get; set; } = new();
    }
}
