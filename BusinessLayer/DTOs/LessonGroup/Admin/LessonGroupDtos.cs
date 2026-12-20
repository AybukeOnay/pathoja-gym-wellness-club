namespace BusinessLayer.DTOs.LessonGroup.Admin;

public class LessonGroupUpdateDto
{
    public int Id { get; set; }
    public int Revision { get; set; }
    public int BranchId { get; set; }
    public string? Name { get; set; }
    public List<int> MemberPackageIds { get; set; } = new();
}
public class LessonGroupPackageDto
{
    public int Id { get; set; }
    public int Capacity { get; set; }
    public string Text { get; set; } = string.Empty;
}
public class LessonGroupListDto {
    public bool IsUnmatched {get;set;}
    public bool Active {get;set;}
    public bool HasLessonHistory {get;set;}
    public int OccupiedCount {get;set;}
    public bool CanEdit => Active && !HasLessonHistory;
    public int Id { get; set; }
    public int Revision { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool IsReady => Active && OccupiedCount == Capacity && Capacity > 1;
    public bool IsCancellable { get; set; }
    public int? DurationMinutes { get; set; }
    public List<LessonGroupPersonDto> Members { get; set; } = new();
}
public class LessonGroupPersonDto {
    public bool PreviousMembership {get;set;}
    public string Name { get; set; } = string.Empty;
    public int Remaining { get; set; }
}
public class LessonGroupPageDto
{
    public List<LessonGroupListDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
}
