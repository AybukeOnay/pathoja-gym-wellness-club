using BusinessLayer.DTOs.LessonGroup.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.LessonGroup;

public class LessonGroupListVM
{
    public int? BranchId { get; set; }
    public string Status {get;set;}="all";
    public bool CanCreate {get;set;}
    public string? Search { get; set; }
    public List<SelectListItem> Branches { get; set; } = new();
    public List<LessonGroupListDto> Items { get; set; } = new();
    public AdminPaginationVM Pagination { get; set; } = new();
}
public class LessonGroupEditVM
{
    public LessonGroupUpdateDto Group { get; set; } = new();
    public List<LessonGroupPackageDto> Packages { get; set; } = new();
}
