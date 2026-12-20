namespace BusinessLayer.DTOs.Lesson.Teacher;

public class TeacherLessonPackageOptionDto
{
    public int Id { get; set; }
    public int CategoryBranchId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool IsCancellable { get; set; }
    public int? DurationMinutes { get; set; }
}
public class TeacherLessonMemberPackageOptionDto
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}
