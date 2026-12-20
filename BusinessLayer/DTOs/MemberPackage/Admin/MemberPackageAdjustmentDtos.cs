using EntityLayer.Concrete;

namespace BusinessLayer.DTOs.MemberPackage.Admin;

public class MemberPackageAdjustmentDto
{
    public int MemberPackageId { get; set; }
    public int Revision { get; set; }
    public Guid RequestId { get; set; }
    public MemberPackageMovementType Type { get; set; } = MemberPackageMovementType.Gift;
    public int? LessonCount { get; set; }
    public decimal? Amount { get; set; }
    public int? RemainingLessons { get; set; }
    public decimal? RemainingAmount { get; set; }
    public string? Reason { get; set; }
}
public class MemberPackageAdjustmentPageDto
{
    public MemberPackageAdjustmentDto Adjustment { get; set; } = new();
    public string MemberName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public int OriginalLessons { get; set; }
    public decimal OriginalSalePrice { get; set; }
    public int TotalLessons { get; set; }
    public int UsedLessons { get; set; }
    public int RemainingLessons => TotalLessons - UsedLessons;
    public decimal CurrentPrice { get; set; }
    public decimal RemainingAmount { get; set; }
    public decimal UsedAmount { get; set; }
    public List<MemberPackageMovementDto> History { get; set; } = new();
    public int HistoryPage { get; set; }
    public int HistoryTotal { get; set; }
}
public class MemberPackageMovementDto
{
    public int BeforeRemainingLessons {get;set;}
    public int AfterRemainingLessons {get;set;}
    public decimal BeforeBalance {get;set;}
    public decimal AfterBalance {get;set;}
    public string TypeText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public int BeforeTotal { get; set; }
    public int AfterTotal { get; set; }
    public int UsedAtChange { get; set; }
    public decimal BeforeAmount { get; set; }
    public decimal AfterAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
}
