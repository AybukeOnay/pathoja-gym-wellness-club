using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Reports;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using System.Globalization;
namespace BusinessLayer.Concrete;
public partial class ReportManager:IReportService
{
    private readonly IReportDal _dal;public ReportManager(IReportDal dal){_dal=dal;}
    public static readonly TimeZoneInfo Zone=TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    public static DateTime MonthStart(string? month){
        if(string.IsNullOrEmpty(month)){var now=TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,Zone);return new DateTime(now.Year,now.Month,1);}
        if(!DateTime.TryParseExact(month,"yyyy-MM",CultureInfo.InvariantCulture,DateTimeStyles.None,out var parsed)||parsed.Year<1900||parsed.Year>2100)throw new ArgumentException("Geçerli bir ay seçiniz.");return DateTime.SpecifyKind(parsed,DateTimeKind.Unspecified);
    }
    public async Task<MemberActivityReportDto?> GetMemberActivityAsync(int memberId,string? month,int page=1,DateOnly? date=null,bool daily=false){
        var window=Period(month,date,daily);var start=window.Start;var end=window.End;var data=await _dal.GetMemberActivityAsync(memberId,TimeZoneInfo.ConvertTimeToUtc(start,Zone),TimeZoneInfo.ConvertTimeToUtc(end,Zone));if(data==null)return null;
        var wallets=(await _dal.GetMemberWalletsAsync(memberId)).Select(p=>new MemberWalletDto{MemberPackageId=p.Id,PackageName=p.MemberPackageGroup.ProductName,BranchName=p.MemberPackageGroup.BranchName,Currency=p.MemberPackageGroup.CurrencyCode,RemainingLessons=p.RemainingLessonCount,Balance=EntityLayer.Rules.MemberPackageLedger.Project(p,p.Movements.OrderByDescending(m=>m.Revision).FirstOrDefault()).RemainingAmount,EndDate=p.EndDate}).ToList();
        var attended=data.Lessons.Where(l=>l.Status==LessonStatus.Approved && l.Attended).ToList();
        var days=attended.Select(l=>TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(l.StartTime,DateTimeKind.Utc),Zone).Day).ToList();
        var absences=data.Lessons.Where(l=>l.Status==LessonStatus.Approved && !l.Attended && l.Charged).ToList();
        page=Math.Clamp(page,1,Math.Max(1,(int)Math.Ceiling(data.Lessons.Count/10d)));
        return new(){Date=window.Date,Daily=daily,PeriodLabel=window.Label,Wallets=wallets,WalletTotals=wallets.GroupBy(w=>w.Currency).Select(g=>new MemberWalletTotal(g.Key,g.Sum(w=>w.Balance))).ToList(),MemberId=memberId,MemberName=data.MemberName,Month=start.ToString("yyyy-MM"),MonthLabel=window.Label,AttendedLessons=attended.Count,AttendedDays=days.Distinct().Count(),ChargedAbsences=absences.Count,Pending=data.Lessons.Count(l=>l.Status==LessonStatus.Pending),PageNumber=page,TotalCount=data.Lessons.Count,Items=data.Lessons.Skip((page-1)*10).Take(10).ToList(),Days=window.Days.Select(d=>new ReportDayDto{Day=d,Attended=days.Count(x=>x==d),AbsentCharge=absences.Count(l=>TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(l.StartTime,DateTimeKind.Utc),Zone).Day==d)}).ToList(),Teachers=attended.GroupBy(l=>new{l.TeacherId,l.TeacherName}).Select(g=>new ReportTeacherDto{Name=g.Key.TeacherName,Count=g.Count()}).OrderByDescending(t=>t.Count).ThenBy(t=>t.Name).ToList()};
    }
}
