using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Teacher
{
    public class TeacherLessonListDto
    {
        public bool IsException { get; set; }
        public string? ExceptionReason { get; set; }
        public int Id { get; set; }
        public int Revision { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public string BranchName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;

        public List<string> MemberNames { get; set; } = new();

        public string StatusText { get; set; } = string.Empty;
        public string? ReviewNote { get; set; }
        public bool CanEdit { get; set; }
    }
}
