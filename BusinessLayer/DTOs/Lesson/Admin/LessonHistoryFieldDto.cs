using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Admin
{
    public class LessonHistoryFieldDto
    {
        public string Field { get; set; } = string.Empty;
        public string? Before { get; set; }
        public string? After { get; set; }
    }
}
