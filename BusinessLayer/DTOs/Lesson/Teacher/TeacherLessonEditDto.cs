using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Teacher
{
    public class TeacherLessonEditDto
    {
        public TeacherLessonUpdateDto Lesson { get; set; } = new();
        public TeacherLessonOptionsDto Options { get; set; } = new();
        public bool CanEdit { get; set; }
        public bool AllowResubmit { get; set; }
    }
}
