using BusinessLayer.DTOs.Lesson.Admin;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.Lesson
{
    public class LessonHistoryVM
    {
        public int LessonId { get; set; }
        public string BackController { get; set; } = string.Empty;
        public List<LessonHistoryDto> Items { get; set; } = new();
        public AdminPaginationVM Pagination { get; set; } = new();
    }
}
