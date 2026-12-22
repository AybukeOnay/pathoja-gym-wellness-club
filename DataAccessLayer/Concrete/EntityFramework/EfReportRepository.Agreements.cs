using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
namespace DataAccessLayer.Concrete.EntityFramework;
public partial class EfReportRepository
{
    public Task<List<TeacherEarningAgreement>> GetTeacherAgreementsAsync(int teacher)=>_db.Set<TeacherEarningAgreement>().AsNoTracking().Include(a=>a.FixedCurrency).Where(a=>a.TeacherId==teacher).OrderByDescending(a=>a.StartDate).ToListAsync();
    public async Task<string?> AddTeacherAgreementAsync(TeacherEarningAgreement agreement)
    {
        if(!agreement.UseFixedRate && !agreement.ReferralPercentage.HasValue)return "En az bir çalışma şekli seçiniz.";
        if(agreement.FixedAmount.HasValue&&(!agreement.UseFixedRate||agreement.FixedAmount<0||agreement.FixedAmount>999999999||decimal.Round(agreement.FixedAmount.Value,2)!=agreement.FixedAmount||!await _db.Currency.AnyAsync(c=>c.Id==agreement.FixedCurrencyId&&c.Active)))return "Sabit ücret ve para birimi geçersiz.";
        if(!agreement.FixedAmount.HasValue&&agreement.FixedCurrencyId.HasValue)return "Sabit ücret bilgisi eksik.";
        await using var tx=await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Teacher\" WHERE \"Id\"={agreement.TeacherId} FOR UPDATE");
        if(!await _db.User.AnyAsync(u=>u.Id==agreement.CreatedByUserId && u.Active && u.UserRoleId==1))return "İşlem yetkisi doğrulanamadı.";
        if(!await _db.Teacher.AnyAsync(t=>t.Id==agreement.TeacherId && t.Active && t.User.Active))return "Aktif eğitmen seçiniz.";
        var retry=await _db.Set<TeacherEarningAgreement>().SingleOrDefaultAsync(a=>a.RequestId==agreement.RequestId);
        if(retry!=null)return retry.TeacherId==agreement.TeacherId && retry.UseFixedRate==agreement.UseFixedRate && retry.FixedAmount==agreement.FixedAmount && retry.FixedCurrencyId==agreement.FixedCurrencyId && retry.ReferralPercentage==agreement.ReferralPercentage && retry.StartDate==agreement.StartDate?null:"İstek değişti. Formu yeniden açınız.";
        var rows=await _db.Set<TeacherEarningAgreement>().Where(a=>a.TeacherId==agreement.TeacherId).OrderBy(a=>a.StartDate).ToListAsync();
        if(rows.Any(a=>a.StartDate==agreement.StartDate))return "Bu başlangıç tarihi için anlaşma var. Değişiklik için yeni tarihli dönem ekleyiniz.";
        var prior=rows.LastOrDefault(a=>a.StartDate<agreement.StartDate);var next=rows.FirstOrDefault(a=>a.StartDate>agreement.StartDate);
        if(prior!=null)prior.EndDate=agreement.StartDate;agreement.EndDate=next?.StartDate;
        _db.Set<TeacherEarningAgreement>().Add(agreement);await _db.SaveChangesAsync();await tx.CommitAsync();return null;
    }
}
