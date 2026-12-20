using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EntityLayer.Concrete
{
    public class MemberPackageGroup
    {
        public int Id { get; set; }
        public Guid RequestId { get; set; }
        
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        
        public int ProductFeatureId { get; set; }
        public ProductFeature ProductFeature { get; set; } = null!;

        public int ProductPriceId { get; set; }
        public ProductPrice ProductPrice { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int CurrencyId { get; set; }
        public Currency Currency { get; set; } = null!;

        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;

        public DateTime SoldAt { get; set; }

        [MaxLength(100)]
        public string ProductName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string BranchName { get; set; } = string.Empty;

        [MaxLength(20)]
        public string CurrencyCode { get; set; } = string.Empty;

        public int FeatureRevision { get; set; }
        public int ParticipantCount { get; set; }
        public int TotalLessonCount { get; set; }
        public int? LessonDurationMinutes { get; set; }
        public bool IsCancellable { get; set; }

        [MaxLength(150)]
        public string? CampaignNameAtSale { get; set; }

        public decimal ReferencePricePerPerson { get; set; }
        public decimal ReferenceNetPricePerPerson { get; set; }
        public decimal TotalSalePrice { get; set; }

        public ICollection<MemberPackage> MemberPackages { get; set; } = new List<MemberPackage>();
        public ICollection<MemberPackageGroupTeacher> TeacherAssignments { get; set; } = new List<MemberPackageGroupTeacher>();
    }
}

