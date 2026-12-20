using BusinessLayer.DTOs.Reports;
using EntityLayer.Concrete;
using FluentValidation;
using FluentValidation.Results;
namespace BusinessLayer.Concrete;
public partial class ReportManager
{
    public async Task<FixedRatesPageDto> GetFixedRatesAsync()
    {
        var options=await _dal.GetFixedRateOptionsAsync();
        return new(){Categories=options.Categories.Select(c=>new FixedRateOption(c.Id,c.Category_L.FirstOrDefault(l=>l.Language.Code=="TR")?.Name??"Kategori",c.ParentCategoryId)).OrderBy(c=>c.Text).ToList(),
            Currencies=options.Currencies.Select(c=>new FixedRateOption(c.Id,c.Code)).ToList(),
            Items=(await _dal.GetFixedRatesAsync()).Select(r=>new FixedRateRow(r.Id,r.Category.Category_L.FirstOrDefault(l=>l.Language.Code=="TR")?.Name??"Kategori",r.ParticipantCount,r.Currency.Code,r.Amount,r.StartDate,r.EndDate){CategoryId=r.CategoryId}).OrderBy(r=>r.Category).ThenBy(r=>r.Capacity).ThenByDescending(r=>r.Start).ToList(),
            Rate=new(){CurrencyId=options.Currencies.FirstOrDefault(c=>c.Code=="TRY")?.Id??0,StartDate=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,Zone))}};
    }
    public async Task AddFixedRateAsync(FixedRateCreateDto dto,int actor)
    {
        if(dto.RequestId==Guid.Empty || dto.CategoryId<=0 || dto.CurrencyId<=0 || dto.ParticipantCount<1 || dto.ParticipantCount>100 || !dto.Amount.HasValue || dto.Amount<0 || dto.Amount>999999999 || decimal.Round(dto.Amount.Value,2)!=dto.Amount || !dto.StartDate.HasValue || dto.StartDate.Value.Year<2000 || dto.StartDate.Value.Year>2100)
            throw new ValidationException(new[]{new ValidationFailure("","Kategori, kişi sayısı, para birimi, en fazla iki ondalıklı ders ücreti ve geçerli başlangıç tarihi giriniz.")});
        var error=await _dal.AddFixedRateAsync(new FixedLessonRate{RequestId=dto.RequestId,CategoryId=dto.CategoryId,CurrencyId=dto.CurrencyId,ParticipantCount=dto.ParticipantCount,Amount=dto.Amount.Value,StartDate=dto.StartDate.Value,CreatedByUserId=actor,CreatedAt=DateTime.UtcNow});
        if(error!=null)throw new ValidationException(new[]{new ValidationFailure("",error)});
    }
    public Task<int> CalculateMissingFixedEarningsAsync(int teacherId,string? month,int actor)
    {
        if(teacherId<=0)throw new ArgumentException("Geçerli eğitmen seçiniz.");
        var start=MonthStart(month);
        return _dal.CalculateMissingFixedEarningsAsync(teacherId,TimeZoneInfo.ConvertTimeToUtc(start,Zone),TimeZoneInfo.ConvertTimeToUtc(start.AddMonths(1),Zone),actor);
    }
}
