using DataAccessLayer.Models.Reports;
namespace BusinessLayer.DTOs.Reports;
public class TeacherCommissionCreateDto
{
    public int TeacherId {get;set;}public Guid RequestId {get;set;}=Guid.NewGuid();public decimal? Percentage {get;set;}
    public DateOnly? StartDate {get;set;}
}
public class CommissionRuleDto{public decimal Percentage {get;set;}public DateOnly StartDate {get;set;}public DateOnly? EndDate {get;set;}}
public class TeacherEarningsDto
{
public DateOnly? Date {get;set;}public bool Daily {get;set;}public string PeriodLabel {get;set;}="";
    public int TeacherId {get;set;}public string TeacherName {get;set;}=string.Empty;public string Month {get;set;}=string.Empty;public string MonthLabel {get;set;}=string.Empty;
    public string? Currency {get;set;}public List<string> Currencies {get;set;}=new();
    public decimal TeacherTotal {get;set;}public decimal ClubTotal {get;set;}public decimal BaseTotal {get;set;}
    public int PendingCount {get;set;} public List<FixedRateOption> Categories {get;set;}=new();public EarningsQuery Filter {get;set;}=new();
    public int LegacyLessonCount {get;set;}public int UnknownCount {get;set;}public int LessonCount {get;set;}public int TotalCount {get;set;}public int PageNumber {get;set;}
    public List<TeacherEarningRecord> Items {get;set;}=new();public List<CommissionRuleDto> Rules {get;set;}=new();
    public List<FixedRateOption> AgreementCurrencies {get;set;}=new();
    public TeacherAgreementEditDto Agreement {get;set;}=new();
    public List<TeacherAgreementRow> Agreements {get;set;}=new();
    public TeacherCommissionCreateDto Rule {get;set;}=new();
}
