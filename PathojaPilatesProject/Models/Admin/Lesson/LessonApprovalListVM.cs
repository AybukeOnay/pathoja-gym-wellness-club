using BusinessLayer.DTOs.Lesson.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.Lesson
{
    public class LessonApprovalListVM
    {
        public int? TeacherId { get; set; }
        public string Status { get; set; } = "pending";
        public List<LessonApprovalListDto> Items { get; set; } = new();
        public List<SelectListItem> Teachers { get; set; } = new();
        public AdminPaginationVM Pagination { get; set; } = new();
    }
}
