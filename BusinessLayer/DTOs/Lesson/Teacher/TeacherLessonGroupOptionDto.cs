namespace BusinessLayer.DTOs.Lesson.Teacher;

public class TeacherLessonGroupOptionDto
{
    public string Key { get; set; } = string.Empty;
    public List<int> PackageIds { get; set; } = new();
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public int CategoryBranchId { get; set; }
    public int? DurationMinutes { get; set; }
    public List<int> MemberIds { get; set; } = new();
}
