using BusinessLayer.DTOs.Lesson.Teacher;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PathojaPilatesProject.Models.TeacherLesson
{
    public class TeacherLessonUpdateVM
    {
        public TeacherLessonUpdateDto Lesson { get; set; } = new();
        
        [BindNever, ValidateNever]
        public TeacherLessonOptionsDto Options { get; set; } = new();
        
        [BindNever, ValidateNever]
        public bool CanEdit { get; set; }
        
        [BindNever, ValidateNever]
        public bool AllowResubmit { get; set; }
    }
}
