using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Admin
{
    public class LessonApprovalListDto
    {
        public bool IsException { get; set; }
        public string? ExceptionReason { get; set; }
        public int Id { get; set; }
        public string StatusText { get; set; } = string.Empty;
        public bool CanApprove { get; set; }
        public bool CanReject { get; set; }
        public string? ApprovalWarning { get; set; }
        public string? PackageName { get; set; }
        public List<LessonApprovalPackageDto> PackageCharges { get; set; } = new();
        public bool CanCorrect { get; set; }
        public string? LastReason { get; set; }
        public int Revision { get; set; }

        public int TeacherId { get; set; }
        public string TeacherName { get; set; } = string.Empty;

        public string BranchName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public DateTime CreatedAt { get; set; }

        public List<string> MemberNames { get; set; } = new();
        public string? Notes { get; set; }
    }
    public class LessonApprovalPackageDto
    {
        public string MemberName { get; set; } = string.Empty;
        public string PackageName { get; set; } = string.Empty;
        public int RemainingLessons { get; set; }
        public bool Attended { get; set; }
    }
}
