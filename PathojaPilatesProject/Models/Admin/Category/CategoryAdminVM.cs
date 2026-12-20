using BusinessLayer.DTOs.Category.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Common;
namespace PathojaPilatesProject.Models.Admin.Category;
public class CategoryAdminListVM
{
    public string? Search {get;set;} public int? BranchId {get;set;} public string Status {get;set;}="all";
    public List<CategoryAdminListDto> Items {get;set;}=new();
    public List<SelectListItem> Branches {get;set;}=new();
    public AdminPaginationVM Pagination {get;set;}=new();
}
public class CategoryAdminEditVM
{
    public CategoryEditDto Category {get;set;}=new();
    public List<SelectListItem> Parents {get;set;}=new();
    public List<SelectListItem> Branches {get;set;}=new();
}
