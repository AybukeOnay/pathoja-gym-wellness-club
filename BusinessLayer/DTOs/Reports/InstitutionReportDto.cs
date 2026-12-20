using DataAccessLayer.Models.Reports;
namespace BusinessLayer.DTOs.Reports;

public class InstitutionReportDto
{
public DateOnly? Date {get;set;}public bool Daily {get;set;}public string PeriodLabel {get;set;}="";
    public string Month { get; set; } = "";
    public string MonthLabel { get; set; } = "";
    public int? BranchId { get; set; }
    public int? CategoryId { get; set; }
    public int? TeacherId { get; set; }
    public string Tab { get; set; } = "overview";
    public InstitutionReportSource Source { get; set; } = new();
    public int LessonCount { get; set; }
    public int MemberCount { get; set; }
    public int AttendanceCount { get; set; }
    public int TeacherCount { get; set; }
    public int PendingCount { get; set; }
    public List<InstitutionBreakdown> Branches { get; set; } = new();
    public List<InstitutionBreakdown> Categories { get; set; } = new();
    public List<InstitutionBreakdown> Teachers { get; set; } = new();
    public List<ReportDayDto> Days { get; set; } = new();
    public List<InstitutionBudget> Budget { get; set; } = new();
    public List<InstitutionLesson> Items { get; set; } = new();
    public int Page { get; set; }
}
public record InstitutionBreakdown(string Name, int Lessons, int Members, int Attendances);
public class InstitutionBudget
{
    public string Currency { get; set; } = "";
    public int LessonCount {get;set;}
    public decimal PackageSales { get; set; }
    public decimal Discount { get; set; }
    public decimal NetSales { get; set; }
    public decimal Adjustments { get; set; }
    public decimal Recognized { get; set; }
    public decimal TeacherAmount { get; set; }
    public decimal ClubAmount { get; set; }
    public decimal UncomputedAmount { get; set; }
    public int UncomputedRights { get; set; }
    public int DebitedRights { get; set; }
}
