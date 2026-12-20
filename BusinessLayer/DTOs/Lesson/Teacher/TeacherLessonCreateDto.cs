using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Teacher
{
    public class TeacherLessonCreateDto
    {
        public int? PackageSnapshotId { get; set; }
        public List<int> AbsentPackageIds { get; set; } = new();
        public List<int> AttendedPackageIds { get; set; } = new();
        public bool IsException { get; set; }
        public string? ExceptionReason { get; set; }
        public int? LessonGroupId { get; set; }
        public int CategoryBranchId { get; set; }
        public DateTime? StartTime { get; set; }
        public int? DurationMinutes { get; set; } = 50;
        public List<int> MemberIds { get; set; } = new();
        public string? Notes { get; set; }
    }
}
