using BusinessLayer.DTOs.Teacher;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.Teacher
{
    public class TeacherListVM
    {
        public string? Search { get; set; }
        public string Status { get; set; } = "active";
        public List<TeacherListDto> Items { get; set; } = new();
        public AdminPaginationVM Pagination { get; set; } = new();
    }
}