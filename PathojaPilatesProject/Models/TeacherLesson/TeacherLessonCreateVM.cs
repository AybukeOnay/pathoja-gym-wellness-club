using BusinessLayer.DTOs.Lesson.Teacher;

namespace PathojaPilatesProject.Models.TeacherLesson
{
    public class TeacherLessonCreateVM
    {
        public TeacherLessonCreateDto Lesson { get; set; } = new();
        public TeacherLessonOptionsDto Options { get; set; } = new();
    }
}
