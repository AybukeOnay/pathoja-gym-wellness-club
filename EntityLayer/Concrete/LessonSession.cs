using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EntityLayer.Concrete
{
    public class LessonSession
    {
        public int Id { get; set; }

        public int TeacherId { get; set; }
        public Teacher Teacher { get; set; } = null!;

        public int? PackageSnapshotId { get; set; }
        public MemberPackageGroup? PackageSnapshot { get; set; }
        public bool IsException { get; set; }
        [MaxLength(500)] public string? ExceptionReason { get; set; }
        public int? LessonGroupId { get; set; }
        public LessonGroup? LessonGroup { get; set; }

        public int CategoryBranchId { get; set; }
        public CategoryBranch CategoryBranch { get; set; } = null!;

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public DateTime CreatedAt { get; set; }

        public string? Notes { get; set; }

        public LessonStatus Status { get; set; } = LessonStatus.Pending;

        public int? ReviewedByUserId { get; set; }
        public User? ReviewedByUser { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewNote { get; set; }

        [ConcurrencyCheck]
        public int Revision { get; set; }

        public ICollection<LessonHistory> History { get; set; } = new List<LessonHistory>();
        public ICollection<LessonParticipant> Participants { get; set; } = new List<LessonParticipant>();
    }
}
