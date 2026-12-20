namespace DataAccessLayer.Models.Reports;

public class InstitutionReportSource
{
    public int ActiveMemberCount {get;set;}
    public int TotalApprovedLessonCount {get;set;}
    public int TodayLessonCount {get;set;}
    public int ActiveStaffCount {get;set;}
    public Dictionary<string,decimal> CurrentBalances {get;set;}=new();
    public Dictionary<string,int> DebitedRights { get;set; } = new();
    public int UnpricedLessons { get; set; }
    public List<InstitutionOption> Branches { get; set; } = new();
    public List<InstitutionOption> Categories { get; set; } = new();
    public List<InstitutionOption> Teachers { get; set; } = new();
    public List<InstitutionLesson> Lessons { get; set; } = new();
    public List<InstitutionVisit> Visits { get; set; } = new();
    public List<InstitutionMoney> Money { get; set; } = new();
    public List<InstitutionSale> Sales { get; set; } = new();
    public List<InstitutionAdjustment> Adjustments { get; set; } = new();
}
public record InstitutionOption(int Id, string Name);
public class InstitutionLesson
{
    public int Id { get; set; }
    public DateTime Time { get; set; }
    public int BranchId { get; set; }
    public string Branch { get; set; } = "";
    public int CategoryId { get; set; }
    public string Category { get; set; } = "";
    public int TeacherId { get; set; }
    public string Teacher { get; set; } = "";
    public EntityLayer.Concrete.LessonStatus Status { get; set; }
}
public record InstitutionVisit(int LessonId, int MemberId, bool Attended, string MemberName="");
public record InstitutionMoney(string Currency, decimal Unit, decimal? TeacherAmount, decimal? ClubAmount, bool IsReturn,DateTime? Time=null,int? LessonId=null);
public record InstitutionSale(string Currency, decimal PackagePrice, decimal NetPrice, decimal? BeforeVat=null);
public record InstitutionAdjustment(string Currency, decimal Amount);

