using BusinessLayer.DTOs.Member.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.Member;

public class LowLessonVM
{
    public int? BranchId { get; set; }
    public int Threshold { get; set; } = 2;
    public string? Search { get; set; }
    public Guid RequestId { get; set; } = Guid.NewGuid();
    public bool EmailAvailable { get; set; }
    public bool SmsAvailable { get; set; }
    public List<SelectListItem> Branches { get; set; } = new();
    public List<LowLessonMemberDto> Items { get; set; } = new();
    public AdminPaginationVM Pagination { get; set; } = new();
}
