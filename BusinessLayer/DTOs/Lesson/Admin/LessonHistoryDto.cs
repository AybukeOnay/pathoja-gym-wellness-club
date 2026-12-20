using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Admin
{
    public class LessonHistoryDto
    {
        public string Action { get; set; } = string.Empty;
        public string ActorName { get; set; } = string.Empty;
        public DateTime PerformedAt { get; set; }
        public string? Reason { get; set; }
        public int Revision { get; set; }
        public List<LessonHistoryFieldDto> Changes { get; set; } = new();
    }
}
