using DataAccessLayer.Models.Reports;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Concrete.EntityFramework;
public partial class EfReportRepository
{
    public Task<List<FixedLessonRate>> GetFixedRatesAsync() => _db.FixedLessonRate.AsNoTracking()
        .Include(r=>r.Category).ThenInclude(c=>c.Category_L).ThenInclude(l=>l.Language).Include(r=>r.Currency)
        .OrderBy(r=>r.CategoryId).ThenBy(r=>r.ParticipantCount).ThenByDescending(r=>r.StartDate).ToListAsync();
    public async Task<(List<Category> Categories,List<Currency> Currencies)> GetFixedRateOptionsAsync() => (
        await _db.Category.AsNoTracking().Where(c=>c.Active).Include(c=>c.Category_L).ThenInclude(l=>l.Language).ToListAsync(),
        await _db.Currency.AsNoTracking().Where(c=>c.Active).OrderBy(c=>c.Code).ToListAsync());

    public async Task<string?> AddFixedRateAsync(FixedLessonRate rate)
    {
        await using var tx=await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Category\" WHERE \"Id\"={rate.CategoryId} FOR UPDATE");
        if(!await _db.User.AnyAsync(u=>u.Id==rate.CreatedByUserId && u.Active && u.UserRoleId==1))return "İşlem yetkisi doğrulanamadı.";
        if(!await _db.Category.AnyAsync(c=>c.Id==rate.CategoryId && c.Active) || !await _db.Currency.AnyAsync(c=>c.Id==rate.CurrencyId && c.Active))return "Aktif kategori ve para birimi seçiniz.";
        var retry=await _db.FixedLessonRate.SingleOrDefaultAsync(r=>r.RequestId==rate.RequestId);
        if(retry!=null)return retry.CategoryId==rate.CategoryId && retry.ParticipantCount==rate.ParticipantCount && retry.CurrencyId==rate.CurrencyId && retry.Amount==rate.Amount && retry.StartDate==rate.StartDate?null:"İstek değişti. Sayfayı yenileyiniz.";
        var rows=await _db.FixedLessonRate.Where(r=>r.CategoryId==rate.CategoryId && r.ParticipantCount==rate.ParticipantCount && r.CurrencyId==rate.CurrencyId).OrderBy(r=>r.StartDate).ToListAsync();
        if(rows.Any(r=>r.StartDate==rate.StartDate))return "Bu tarihle başlayan bir tarife var. Mevcut tarifeyi değiştirmek yerine yeni başlangıç tarihi seçiniz.";
        var previous=rows.LastOrDefault(r=>r.StartDate<rate.StartDate);var next=rows.FirstOrDefault(r=>r.StartDate>rate.StartDate);
        if(previous!=null)previous.EndDate=rate.StartDate;
        rate.EndDate=next?.StartDate;
        _db.FixedLessonRate.Add(rate);await _db.SaveChangesAsync();await tx.CommitAsync();return null;
    }
    public async Task<int> CalculateMissingFixedEarningsAsync(int teacherId,DateTime fromUtc,DateTime toUtc,int actor)
    {
        var ids=await _db.LessonSession.AsNoTracking().Where(l=>l.TeacherId==teacherId && l.Status==LessonStatus.Approved && l.StartTime>=fromUtc && l.StartTime<toUtc &&
            _db.MemberPackageMovement.Any(m=>m.LessonSessionId==l.Id && m.Type==MemberPackageMovementType.LessonDebit && !m.TeacherShareAmount.HasValue && !_db.MemberPackageMovement.Any(r=>r.ReversesMovementId==m.Id)) &&
            !_db.FixedLessonEarning.Any(e=>e.LessonSessionId==l.Id && !e.IsReturn && !_db.FixedLessonEarning.Any(r=>r.ReversesEarningId==e.Id)) && !_db.Set<LessonEarningBatch>().Any(b=>b.LessonSessionId==l.Id && !b.IsReturn && !_db.Set<LessonEarningBatch>().Any(r=>r.ReversesBatchId==b.Id))).OrderBy(l=>l.Id).Select(l=>l.Id).ToListAsync();
        var count=0;
        foreach(var id in ids)
        {
            await using var tx=await _db.Database.BeginTransactionAsync();
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"LessonSession\" WHERE \"Id\"={id} FOR UPDATE");
            if(!await _db.User.AnyAsync(u=>u.Id==actor && u.Active && u.UserRoleId==1))throw new InvalidOperationException("İşlem yetkisi doğrulanamadı.");
            var lesson=await _db.LessonSession.AsNoTracking().SingleAsync(l=>l.Id==id);
            if(lesson.TeacherId==teacherId && lesson.Status==LessonStatus.Approved && lesson.StartTime>=fromUtc && lesson.StartTime<toUtc &&
                await FixedLessonEarningsWorkflow.CaptureAsync(_db,lesson,actor,"Tanımlı ders tarifesiyle eksik hakediş hesaplandı."))count++;
            await tx.CommitAsync();_db.ChangeTracker.Clear();
        }
        return count;
    }
}
