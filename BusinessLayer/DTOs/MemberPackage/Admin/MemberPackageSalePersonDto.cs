using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.MemberPackage.Admin
{
    public class MemberPackageSalePersonDto
    {
        public int MemberPackageId { get; set; }
        public int MemberId { get; set; }
        public string Name { get; set; } = string.Empty;

        public decimal RemainingBalance {get;set;} public decimal CurrentUnitPrice=>RemainingLessonCount>0?decimal.Round(RemainingBalance/RemainingLessonCount,2,MidpointRounding.AwayFromZero):0m;
        public int State {get;set;}
        public int GiftLessonCount {get;set;}
        public decimal VatAmount {get;set;} public decimal? VatPercentage {get;set;} public decimal BaseSaleAmount {get;set;}
        public decimal PersonalSurcharge {get;set;}
        public string StateText=>State==1?"Devredildi":State==2?"Pasif":RemainingLessonCount==0?"Tamamlandı":EndDate.HasValue && EndDate.Value<DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")))?"Süresi doldu":"Aktif";
        public decimal OriginalPrice { get; set; }
        public decimal CampaignDiscount { get; set; }
        public decimal PersonalDiscount { get; set; }
        public decimal TotalDiscount => CampaignDiscount + PersonalDiscount;
        public decimal SalePrice { get; set; }
        public string? DiscountReason { get; set; }
        public int OriginalLessonCount { get; set; }
        public int UsedLessonCount { get; set; }
        public int RemainingLessonCount => TotalLessonCount - UsedLessonCount;
        public decimal CurrentPrice { get; set; }
        public int TotalLessonCount { get; set; }

        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }
}
