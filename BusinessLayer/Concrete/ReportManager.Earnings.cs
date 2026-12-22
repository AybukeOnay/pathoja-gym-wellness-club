using BusinessLayer.DTOs.Reports;
using EntityLayer.Concrete;
using FluentValidation;
using FluentValidation.Results;
using System.Globalization;
namespace BusinessLayer.Concrete;
public partial class ReportManager
{
    public async Task<TeacherEarningsDto?> GetTeacherEarningsAsync(int teacherId,string? month,string? currency,int page=1,EarningsQuery? filter=null){
        filter??=new();var window=Period(month,filter.Date,filter.Daily);var start=window.Start;var agreements=await _dal.GetTeacherAgreementsAsync(teacherId);var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,Zone));var current=agreements.FirstOrDefault(a=>a.StartDate<=today && (!a.EndDate.HasValue || today<a.EndDate));var data=await _dal.GetTeacherEarningsAsync(teacherId,TimeZoneInfo.ConvertTimeToUtc(start,Zone),TimeZoneInfo.ConvertTimeToUtc(window.End,Zone));if(data==null)return null;
        var agreementCurrencies=(await _dal.GetFixedRateOptionsAsync()).Currencies;var currencies=data.Items.Select(i=>i.Currency).Distinct().OrderBy(c=>c).ToList();currency=currencies.Contains(currency??"")?currency:currencies.FirstOrDefault(c=>c=="TRY")??currencies.FirstOrDefault();
        filter??=new();if(filter.From>filter.To)throw new ArgumentException("Tarih aralığı geçersiz.");
        bool Matches(int category,int capacity,DateTime time)=> (!filter.CategoryId.HasValue||filter.CategoryId==category)&&(!filter.Capacity.HasValue||filter.Capacity==capacity)&&(!filter.From.HasValue||DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(time,DateTimeKind.Utc),Zone))>=filter.From)&&(!filter.To.HasValue||DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(time,DateTimeKind.Utc),Zone))<=filter.To);
        var facts=data.Activity.Where(l=>Matches(l.CategoryId,l.Capacity,l.Time)).ToList();
        var rows=data.Items.Where(i=>i.Currency==currency && (!filter.CategoryId.HasValue || i.CategoryId==filter.CategoryId) && (!filter.Capacity.HasValue || i.Capacity==filter.Capacity) && (!filter.From.HasValue || DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(i.LessonTime,DateTimeKind.Utc),Zone))>=filter.From) && (!filter.To.HasValue || DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(i.LessonTime,DateTimeKind.Utc),Zone))<=filter.To)).ToList();var known=rows.Where(i=>i.TeacherAmount.HasValue && i.ClubAmount.HasValue).ToList();
        decimal Sum(Func<DataAccessLayer.Models.Reports.TeacherEarningRecord,decimal> value)=>known.Sum(i=>(i.IsReturn?-1:1)*value(i));
        page=Math.Clamp(page,1,Math.Max(1,(int)Math.Ceiling(rows.Count/10d)));
        return new(){Date=window.Date,Daily=filter.Daily,PeriodLabel=window.Label,TeacherId=teacherId,TeacherName=data.TeacherName,Month=start.ToString("yyyy-MM"),MonthLabel=window.Label,Currency=currency,Currencies=currencies,
            PendingCount=facts.Count(l=>l.Status==LessonStatus.Pending),Categories=data.Categories.Select(c=>new FixedRateOption(c.Id,c.Name)).ToList(),Filter=filter,
            AgreementCurrencies=agreementCurrencies.Select(c=>new FixedRateOption(c.Id,c.Code)).ToList(),Agreement=new(){TeacherId=teacherId,FixedAmount=current?.FixedAmount,FixedCurrencyId=current?.FixedCurrencyId??agreementCurrencies.FirstOrDefault(c=>c.Code=="TRY")?.Id,UseFixedRate=current?.UseFixedRate??true,HasReferralPercentage=current?.ReferralPercentage.HasValue==true,ReferralPercentage=current?.ReferralPercentage,StartDate=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,Zone))},Agreements=agreements.Select(a=>new TeacherAgreementRow(a.UseFixedRate,a.ReferralPercentage,a.StartDate,a.EndDate,a.FixedAmount,a.FixedCurrency?.Code)).ToList(),LegacyLessonCount=data.LegacyLessonCount,TeacherTotal=Sum(i=>i.TeacherAmount!.Value),ClubTotal=Sum(i=>i.ClubAmount!.Value),BaseTotal=Sum(i=>i.UnitAmount),UnknownCount=rows.Count(i=>!i.IsReturn && !i.Reversed && !i.TeacherAmount.HasValue),LessonCount=facts.Count(l=>l.Status==LessonStatus.Approved),TotalCount=rows.Count,PageNumber=page,Items=rows.Skip((page-1)*10).Take(10).ToList(),Rules=(await _dal.GetCommissionRulesAsync(teacherId)).Select(r=>new CommissionRuleDto{Percentage=r.Percentage,StartDate=r.StartDate,EndDate=r.EndDate}).ToList(),Rule=new(){TeacherId=teacherId,Percentage=45,StartDate=new DateOnly(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,Zone).Year,1,1)}};
    }
    public async Task AddCommissionRuleAsync(TeacherCommissionCreateDto dto,int actorId){
        if(dto.TeacherId<=0 || dto.RequestId==Guid.Empty || !dto.Percentage.HasValue || dto.Percentage<0 || dto.Percentage>100 || decimal.Round(dto.Percentage.Value,2)!=dto.Percentage || !dto.StartDate.HasValue || dto.StartDate.Value.Year<2000 || dto.StartDate.Value.Year>2100)
            throw new ValidationException(new[]{new ValidationFailure("","Oran 0–100 arasında, en fazla iki ondalıklı olmalı; başlangıç tarihi seçilmelidir.")});
        var error=await _dal.AddCommissionRuleAsync(new TeacherCommissionRule{TeacherId=dto.TeacherId,RequestId=dto.RequestId,Percentage=dto.Percentage.Value,StartDate=dto.StartDate.Value,CreatedAt=DateTime.UtcNow,CreatedByUserId=actorId});
        if(error!=null)throw new ValidationException(new[]{new ValidationFailure("",error)});
    }
}
