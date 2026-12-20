using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Admin
{
    public class LessonHistoryPageDto
    {
        public List<LessonHistoryDto> Items { get; set; } = new();
        public int PageNumber { get; set; }
        public int TotalCount { get; set; }
    }
}
