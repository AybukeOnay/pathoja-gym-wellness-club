using System.ComponentModel.DataAnnotations;

namespace EntityLayer.Concrete;

public enum LessonNotificationChannel { Email = 1, Sms = 2 }
public enum LessonNotificationStatus { Pending = 0, Processing = 1, Sent = 2, Failed = 3, Unknown = 4, Skipped = 5 }
public class LowLessonNotification
{
    public int Id { get; set; }
    public Guid BatchId { get; set; }
    [MaxLength(64)] public string BatchHash { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public LessonNotificationChannel Channel { get; set; }
    public LessonNotificationStatus Status { get; set; }
    [MaxLength(201)] public string MemberName { get; set; } = string.Empty;
    [MaxLength(200)] public string Recipient { get; set; } = string.Empty;
    [MaxLength(120)] public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    [MaxLength(64)] public string PackageStateHash { get; set; } = string.Empty;
    public int? BranchId { get; set; }
    public int Threshold { get; set; }
    public int CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? SentAt { get; set; }
    [MaxLength(500)] public string? Result { get; set; }
}
