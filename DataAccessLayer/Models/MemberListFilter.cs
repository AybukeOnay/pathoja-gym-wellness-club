namespace DataAccessLayer.Models;
public class MemberListFilter{public int? CategoryId{get;set;}public int? BranchId{get;set;}public string? PackageState{get;set;}}
public record MemberFilterOption(int Id,string Text);
