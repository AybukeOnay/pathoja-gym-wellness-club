using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.MemberPackage.Admin
{
    public class MemberPackageSaleMemberDto
    {
        public int MemberId { get; set; }

        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal? SalePrice { get; set; }

        public int GiftLessonCount {get;set;}
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal? VatPercentage {get;set;}
        public string? DiscountReason { get; set; }
    }
}
