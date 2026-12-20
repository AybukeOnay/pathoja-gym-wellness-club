using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EntityLayer.Concrete
{
    public class MemberPackage
    {
        public int Id { get; set; }

        public int MemberPackageGroupId { get; set; }
        public MemberPackageGroup MemberPackageGroup { get; set; } = null!;

        public int MemberId { get; set; }
        public Member Member { get; set; } = null!;

        [MaxLength(201)]
        public string MemberNameAtSale { get; set; } = string.Empty;

        public decimal SalePrice { get; set; }
        public decimal? SaleBaseAmount { get; set; }
        public decimal? VatPercentage { get; set; }
        public decimal VatAmount { get; set; }
        public int GiftLessonCount { get; set; }
        public int State { get; set; } // 0 active, 1 transferred, 2 closed; exhausted rights display as completed.

        [MaxLength(500)]
        public string? DiscountReason { get; set; }

        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }

        public int OriginalLessonCount { get; set; }
        public decimal CurrentPrice { get; set; }
        [ConcurrencyCheck]
        public int Revision { get; set; }
        public ICollection<MemberPackageMovement> Movements { get; set; } = new List<MemberPackageMovement>();

        public int TotalLessonCount { get; set; }
        public int UsedLessonCount { get; set; }

        [NotMapped]
        public int RemainingLessonCount => TotalLessonCount - UsedLessonCount;
    }
}
