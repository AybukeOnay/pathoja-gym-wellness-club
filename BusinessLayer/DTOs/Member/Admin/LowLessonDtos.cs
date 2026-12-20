using EntityLayer.Concrete;

namespace BusinessLayer.DTOs.Member.Admin;

public class LowLessonSendDto
{
    public Guid RequestId { get; set; }
    public List<int> MemberIds { get; set; } = new();
    public bool AllFiltered { get; set; }
    public int? BranchId { get; set; }
    public string? Search { get; set; }
    public int Threshold { get; set; } = 2;
    public LessonNotificationChannel Channel { get; set; } = LessonNotificationChannel.Email;
    public string Subject { get; set; } = "Ders paketiniz hakkında";
    public string Note { get; set; } = "Paketinizi yenilemek veya bilgi almak için bizimle iletişime geçebilirsiniz.";
    public string? PreviewHash { get; set; }
}
public class LowLessonMemberDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public List<string> Packages { get; set; } = new();
    public string? LastStatus { get; set; }
    public DateTime? LastNotificationAt { get; set; }
}
public class LowLessonPreviewDto
{
    public string Hash { get; set; } = string.Empty;
    public List<LowLessonRecipientDto> Recipients { get; set; } = new();
    public List<string> Skipped { get; set; } = new();
}
public class LowLessonRecipientDto
{
    public int MemberId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string StateHash { get; set; } = string.Empty;
}
public class LowLessonPageDto
{
    public List<LowLessonMemberDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
}
