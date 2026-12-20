using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Admin
{
    public class LessonApproveDto
    {
        public List<LessonApprovalItemDto> Lessons { get; set; } = new();
    }
}
