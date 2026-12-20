using DataAccessLayer.Models.Reports;
namespace BusinessLayer.DTOs.Reports;
public class MemberActivityReportDto
{
public DateOnly? Date {get;set;}public bool Daily {get;set;}public string PeriodLabel {get;set;}="";
    public List<MemberWalletDto> Wallets {get;set;}=new(); public List<MemberWalletTotal> WalletTotals {get;set;}=new();
    public int MemberId {get;set;}public string MemberName {get;set;}=string.Empty;
    public string Month {get;set;}=string.Empty;public string MonthLabel {get;set;}=string.Empty;
    public int AttendedLessons {get;set;}public int AttendedDays {get;set;}public int ChargedAbsences {get;set;}public int Pending {get;set;}
    public int PageNumber {get;set;}public int TotalCount {get;set;}
    public List<MemberActivityRecord> Items {get;set;}=new();
    public List<ReportDayDto> Days {get;set;}=new();public List<ReportTeacherDto> Teachers {get;set;}=new();
}
public class ReportDayDto{public int Day {get;set;}public int Attended {get;set;}public int AbsentCharge {get;set;}}
public class ReportTeacherDto{public string Name {get;set;}=string.Empty;public int Count {get;set;}}
