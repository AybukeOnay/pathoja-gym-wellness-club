namespace EntityLayer.Concrete;

public class FixedLessonRate
{
    public int Id { get; set; }
    public Guid RequestId { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int ParticipantCount { get; set; }
    public int CurrencyId { get; set; }
    public Currency Currency { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int? CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
    public DateTime CreatedAt { get; set; }
}

// One immutable earning posting per lesson, never one full fee per student.
public class FixedLessonEarning
{
    public int Id { get; set; }
    public int LessonSessionId { get; set; }
    public LessonSession LessonSession { get; set; } = null!;
    public int LessonRevision { get; set; }
    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public DateTime LessonTime { get; set; }
    public int CategoryId { get; set; }
    public int ParticipantCount { get; set; }
    public int CurrencyId { get; set; }
    public string CurrencyCode { get; set; } = "";
    public int FixedLessonRateId { get; set; }
    public FixedLessonRate FixedLessonRate { get; set; } = null!;
    public decimal Revenue { get; set; }
    public decimal TeacherAmount { get; set; }
    public decimal ClubAmount { get; set; }
    public bool IsReturn { get; set; }
    public int? ReversesEarningId { get; set; }
    public FixedLessonEarning? ReversesEarning { get; set; }
    public string SourceMovementIds { get; set; } = "";
    public string MemberNames { get; set; } = "";
    public string PackageName { get; set; } = "";
    public bool ReferralSharePending { get; set; }
    public int ActorUserId { get; set; }
    public User ActorUser { get; set; } = null!;
    public DateTime RecordedAt { get; set; }
    public string Reason { get; set; } = "";
}
