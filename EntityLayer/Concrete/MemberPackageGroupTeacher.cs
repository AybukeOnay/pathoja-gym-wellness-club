using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EntityLayer.Concrete
{
    public class MemberPackageGroupTeacher
    {
        public int Id { get; set; }

        public int MemberPackageGroupId { get; set; }
        public MemberPackageGroup MemberPackageGroup { get; set; } = null!;

        public int TeacherId { get; set; }
        public Teacher Teacher { get; set; } = null!;

        public int CategoryBranchId { get; set; }
        public CategoryBranch CategoryBranch { get; set; } = null!;

        public int AssignedByUserId { get; set; }
        public User AssignedByUser { get; set; } = null!;

        [MaxLength(201)]
        public string TeacherNameAtAssignment { get; set; } = string.Empty;

        public DateTime AssignedAt { get; set; }
        public DateTime? UnassignedAt { get; set; }

        public bool Active { get; set; } = true;
    }
}
