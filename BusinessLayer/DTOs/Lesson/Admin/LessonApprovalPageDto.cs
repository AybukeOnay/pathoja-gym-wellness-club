using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Admin
{
    public class LessonApprovalPageDto
    {
        public List<LessonApprovalListDto> Items { get; set; } = new();
        public List<LessonApprovalTeacherDto> Teachers { get; set; } = new();

        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }
}
