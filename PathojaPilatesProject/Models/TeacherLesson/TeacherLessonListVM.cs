using BusinessLayer.DTOs.Lesson.Teacher;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.TeacherLesson
{
    public class TeacherLessonListVM
    {
        public DataAccessLayer.Models.TeacherLessonQuery Filter{get;set;}=new();public List<TeacherLessonOptionDto> Categories{get;set;}=new();public List<TeacherLessonOptionDto> Branches{get;set;}=new();
        public List<TeacherLessonListDto> Items { get; set; } = new();
        public AdminPaginationVM Pagination { get; set; } = new();
    }
}
