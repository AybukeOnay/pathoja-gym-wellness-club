using BusinessLayer.DTOs.Reports;
using DataAccessLayer.Models.Reports;
using EntityLayer.Concrete;
using System.Globalization;

namespace BusinessLayer.Concrete;
public partial class ReportManager
{
    public async Task<InstitutionReportDto> GetInstitutionReportAsync(string? month, int? branchId, int? categoryId, int? teacherId, string? tab, int page = 1, DateOnly? date=null,bool daily=false)
    {
        var window=Period(month,date,daily);var start=window.Start;
        var source = await _dal.GetInstitutionReportAsync(TimeZoneInfo.ConvertTimeToUtc(start, Zone), TimeZoneInfo.ConvertTimeToUtc(window.End, Zone), branchId, categoryId, teacherId);
        if (branchId.HasValue && !source.Branches.Any(x => x.Id == branchId) || categoryId.HasValue && !source.Categories.Any(x => x.Id == categoryId) || teacherId.HasValue && !source.Teachers.Any(x => x.Id == teacherId))
            throw new ArgumentException("Geçerli bir filtre seçiniz.");
        var approved = source.Lessons.Where(l => l.Status == LessonStatus.Approved).ToList();
        var ids = approved.Select(l => l.Id).ToHashSet();
        var visits = source.Visits.Where(v => v.Attended && ids.Contains(v.LessonId)).ToList();
        List<InstitutionBreakdown> Breakdown(Func<InstitutionLesson, (int Id, string Name)> key) => approved.GroupBy(key).Select(g =>
        {
            var groupIds = g.Select(l => l.Id).ToHashSet();
            var attendees = visits.Where(v => groupIds.Contains(v.LessonId)).ToList();
            return new InstitutionBreakdown(g.Key.Name, g.Count(), attendees.Select(v => v.MemberId).Distinct().Count(), attendees.Count);
        }).OrderByDescending(g => g.Lessons).ThenBy(g => g.Name).ToList();
        var currencies = source.Sales.Select(s => s.Currency).Concat(source.Money.Select(m => m.Currency)).Concat(source.Adjustments.Select(a => a.Currency)).Distinct().OrderBy(c => c);
        var budget = currencies.Select(currency =>
        {
            var money = source.Money.Where(m => m.Currency == currency).ToList();
            var sales = source.Sales.Where(s => s.Currency == currency).ToList();
            decimal Sum(Func<InstitutionMoney, decimal> value) => money.Sum(m => (m.IsReturn ? -1 : 1) * value(m));
            return new InstitutionBudget
            {
                LessonCount=money.Where(m=>m.LessonId.HasValue && ids.Contains(m.LessonId.Value)).Select(m=>m.LessonId).Distinct().Count(),
                Currency = currency, PackageSales = sales.Sum(s => s.PackagePrice), NetSales = sales.Sum(s => s.NetPrice),
                Discount = sales.Sum(s => Math.Max(0m, s.PackagePrice - (s.BeforeVat??s.NetPrice))), Adjustments = source.Adjustments.Where(a => a.Currency == currency).Sum(a => a.Amount),
                Recognized = Sum(m => m.Unit), TeacherAmount = Sum(m => m.TeacherAmount ?? 0), ClubAmount = Sum(m => m.ClubAmount ?? 0),
                UncomputedAmount = Sum(m => !m.TeacherAmount.HasValue || !m.ClubAmount.HasValue ? m.Unit : 0),
                UncomputedRights = money.Sum(m => !m.TeacherAmount.HasValue || !m.ClubAmount.HasValue ? (m.IsReturn ? -1 : 1) : 0),
                DebitedRights = source.DebitedRights.GetValueOrDefault(currency)
            };
        }).ToList();
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(source.Lessons.Count / 10d)));
        var localDays = visits.Join(approved, v => v.LessonId, l => l.Id, (v, l) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(l.Time, DateTimeKind.Utc), Zone).Day).ToList();
        return new InstitutionReportDto
        {
            Date=window.Date,Daily=daily,PeriodLabel=window.Label,Month=window.Month,MonthLabel=window.Label,
            BranchId = branchId, CategoryId = categoryId, TeacherId = teacherId, Tab = tab is "attendance" or "budget" ? tab : "overview", Source = source,
            LessonCount = approved.Count, MemberCount = visits.Select(v => v.MemberId).Distinct().Count(), AttendanceCount = visits.Count,
            TeacherCount = approved.Select(l => l.TeacherId).Distinct().Count(), PendingCount = source.Lessons.Count(l => l.Status == LessonStatus.Pending),
            Branches = Breakdown(l => (l.BranchId, l.Branch)), Categories = Breakdown(l => (l.CategoryId, l.Category)), Teachers = Breakdown(l => (l.TeacherId, l.Teacher)), Budget = budget,
            Days = window.Days.Select(day => new ReportDayDto { Day = day, Attended = localDays.Count(d => d == day) }).ToList(),
            Items = source.Lessons.Skip((page - 1) * 10).Take(10).ToList(), Page = page
        };
    }
}

