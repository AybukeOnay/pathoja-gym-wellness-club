using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Admin
{
    public class LessonRejectDto
    {
        public int Id { get; set; }
        public int Revision { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
