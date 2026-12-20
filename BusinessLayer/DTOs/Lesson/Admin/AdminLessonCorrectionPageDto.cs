using BusinessLayer.DTOs.Lesson.Teacher;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Admin
{
    public class AdminLessonCorrectionPageDto
    {
        public AdminLessonCorrectionDto Lesson { get; set; } = new();
        public TeacherLessonOptionsDto Options { get; set; } = new();
        public string TeacherName { get; set; } = string.Empty;
        public bool CanEdit { get; set; }
    }
}
