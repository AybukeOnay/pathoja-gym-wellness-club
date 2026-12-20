using System.ComponentModel.DataAnnotations;

namespace EntityLayer.Concrete;

public enum MemberPackageMovementType { Purchase = 0, Gift = 1, PaidAddition = 2, Correction = 3, LessonDebit = 4, LessonReturn = 5 }

// Immutable change history. The original receipt and package tariff are never rewritten.
public class MemberPackageMovement
{
    public int Id { get; set; }
    public Guid RequestId { get; set; }
    [MaxLength(64)] public string? RequestHash { get; set; }
    public int MemberPackageId { get; set; }
    public MemberPackage MemberPackage { get; set; } = null!;
    public MemberPackageMovementType Type { get; set; }
    public int? LessonSessionId { get; set; }
    public LessonSession? LessonSession { get; set; }
    public int? LessonRevision { get; set; }
    public decimal? UnitAmount { get; set; }
    public MemberPackageMovementType? UsageSource { get; set; }
    public int? ReversesMovementId { get; set; }
    public MemberPackageMovement? ReversesMovement { get; set; }
    public int? PerformingTeacherIdAtUse {get;set;}
    public int? ReferredByTeacherIdAtUse {get;set;}
    public int? TeacherCommissionRuleId {get;set;}
    public TeacherCommissionRule? TeacherCommissionRule {get;set;}
    public DateTime? LessonStartTimeAtUse {get;set;}
    public decimal? TeacherShareRate {get;set;}
    public decimal? TeacherShareAmount {get;set;}
    public decimal? ClubShareAmount {get;set;}
    [MaxLength(60)]public string? EarningRuleCode {get;set;}
    public int Revision { get; set; }
    public int BeforeTotalLessons { get; set; }
    public int AfterTotalLessons { get; set; }
    public int UsedLessonsAtChange { get; set; }
    public decimal BeforeAmount { get; set; }
    public decimal AfterAmount { get; set; }
    public decimal UsedAmountAtChange { get; set; }
    public string BeforeLotsJson { get; set; } = "[]";
    public string AfterLotsJson { get; set; } = "[]";
    [MaxLength(500)] public string Reason { get; set; } = string.Empty;
    public int ActorUserId { get; set; }
    public User ActorUser { get; set; } = null!;
    [MaxLength(201)] public string ActorName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
