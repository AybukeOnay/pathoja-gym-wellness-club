using BusinessLayer.DTOs.Lesson.Admin;
using BusinessLayer.DTOs.Lesson.Teacher;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PathojaPilatesProject.Models.Admin.Lesson
{
    public class LessonCorrectionVM
    {
        public AdminLessonCorrectionDto Lesson { get; set; } = new();
        
        [BindNever, ValidateNever]
        public TeacherLessonOptionsDto Options { get; set; } = new();
        
        [BindNever, ValidateNever]
        public string TeacherName { get; set; } = string.Empty;
        
        [BindNever, ValidateNever]
        public bool CanEdit { get; set; }
    }
}
