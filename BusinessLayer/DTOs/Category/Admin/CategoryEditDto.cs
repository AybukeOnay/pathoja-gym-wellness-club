namespace BusinessLayer.DTOs.Category.Admin;
public class CategoryEditDto
{
    public bool HasSales {get;set;}
    public List<int> LockedBranchIds {get;set;}=new();
    public int Id {get;set;}
    public string? Version {get;set;}
    public string Name {get;set;}=string.Empty;
    public string? Header {get;set;}
    public string? Description {get;set;}
    public int? ParentCategoryId {get;set;}
    public bool Active {get;set;}=true;
    public List<int> BranchIds {get;set;}=new();
}
public class CategoryAdminOptionDto { public int Id {get;set;} public string Text {get;set;}=string.Empty; }
public class CategoryAdminListDto
{
    public int Id {get;set;} public string Name {get;set;}=string.Empty;
    public string? ParentName {get;set;} public bool Active {get;set;}
    public string Version {get;set;}=string.Empty;
    public List<string> BranchNames {get;set;}=new();
}
public class CategoryAdminPageDto
{
    public int PageNumber {get;set;} public int TotalCount {get;set;}
    public List<CategoryAdminListDto> Items {get;set;}=new();
}
