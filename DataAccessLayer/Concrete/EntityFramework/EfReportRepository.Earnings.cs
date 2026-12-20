using DataAccessLayer.Models.Reports;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
namespace DataAccessLayer.Concrete.EntityFramework;
public partial class EfReportRepository
{
    public async Task<TeacherEarningSource?> GetTeacherEarningsAsync(int teacherId,DateTime fromUtc,DateTime toUtc){
        var name=await _db.Teacher.AsNoTracking().Where(t=>t.Id==teacherId).Select(t=>t.User.Name+" "+t.User.LastName).SingleOrDefaultAsync();if(name==null)return null;
        var rows=await _db.MemberPackageMovement.AsNoTracking().Where(m=>(m.Type==MemberPackageMovementType.LessonDebit || m.Type==MemberPackageMovementType.LessonReturn) && (m.PerformingTeacherIdAtUse??m.LessonSession!.TeacherId)==teacherId && (m.LessonStartTimeAtUse??m.LessonSession!.StartTime)>=fromUtc && (m.LessonStartTimeAtUse??m.LessonSession!.StartTime)<toUtc)
            .OrderByDescending(m=>m.LessonStartTimeAtUse??m.LessonSession!.StartTime).ThenByDescending(m=>m.Id).Select(m=>new TeacherEarningRecord{
                Id=m.Id,CategoryId=m.MemberPackage.MemberPackageGroup.Product.CategoryId,Capacity=m.MemberPackage.MemberPackageGroup.ParticipantCount,LessonId=m.LessonSessionId!.Value,MemberId=m.MemberPackage.MemberId,MemberName=m.MemberPackage.MemberNameAtSale,PackageName=m.MemberPackage.MemberPackageGroup.ProductName,Currency=m.MemberPackage.MemberPackageGroup.CurrencyCode,
                LessonTime=m.LessonStartTimeAtUse??m.LessonSession!.StartTime,RecordedAt=m.CreatedAt,IsReturn=m.Type==MemberPackageMovementType.LessonReturn,Reversed=_db.MemberPackageMovement.Any(r=>r.ReversesMovementId==m.Id),UnitAmount=m.UnitAmount??0m,Percentage=m.TeacherShareRate,ReferralAmount=m.TeacherShareAmount??0m,TeacherAmount=m.TeacherShareAmount,ClubAmount=m.ClubShareAmount,RuleCode=m.EarningRuleCode
            }).ToListAsync();rows=rows.Where(m=>m.TeacherAmount.HasValue || !m.IsReturn && !m.Reversed).ToList();
            var fixedRows=await _db.FixedLessonEarning.AsNoTracking().Where(e=>e.TeacherId==teacherId && e.LessonTime>=fromUtc && e.LessonTime<toUtc).Select(e=>new TeacherEarningRecord{Id=-e.Id,CategoryId=e.CategoryId,Capacity=e.ParticipantCount,LessonId=e.LessonSessionId,MemberName=e.MemberNames,PackageName=e.PackageName,Currency=e.CurrencyCode,LessonTime=e.LessonTime,RecordedAt=e.RecordedAt,IsReturn=e.IsReturn,Reversed=_db.FixedLessonEarning.Any(r=>r.ReversesEarningId==e.Id),UnitAmount=e.Revenue,TeacherAmount=e.TeacherAmount,ClubAmount=e.ClubAmount,RuleCode="fixed-lesson-v1",FixedAmount=e.TeacherAmount,IsFixedLesson=true,ReferralPending=e.ReferralSharePending}).ToListAsync();
            var batches=await _db.Set<LessonEarningPayout>().AsNoTracking().Where(p=>p.TeacherId==teacherId && p.Batch.LessonTime>=fromUtc && p.Batch.LessonTime<toUtc).Select(p=>new TeacherEarningRecord{Id=-100000000-p.Id,CategoryId=p.Batch.CategoryId,Capacity=p.Batch.ParticipantCount,LessonId=p.Batch.LessonSessionId,MemberName=p.Batch.MemberNames,PackageName=p.Batch.PackageName,Currency=p.Batch.CurrencyCode,LessonTime=p.Batch.LessonTime,RecordedAt=p.Batch.RecordedAt,IsReturn=p.Batch.IsReturn,Reversed=_db.Set<LessonEarningBatch>().Any(r=>r.ReversesBatchId==p.Batch.Id),UnitAmount=p.BasisAmount,TeacherAmount=p.FixedAmount+p.ReferralAmount,ClubAmount=p.Batch.PerformingTeacherId==teacherId?p.Batch.ClubAmount:0m,RuleCode="teacher-agreement-v2",IsFixedLesson=p.FixedAmount>0,FixedAmount=p.FixedAmount,ReferralAmount=p.ReferralAmount,Percentage=p.ReferralPercentage,PerformingTeacherName=p.Batch.PerformingTeacher.User.Name+" "+p.Batch.PerformingTeacher.User.LastName,IsReferralIncome=p.Batch.PerformingTeacherId!=teacherId}).ToListAsync();
            var batchCovered=await _db.Set<LessonEarningBatch>().Where(b=>b.PerformingTeacherId==teacherId && b.LessonTime>=fromUtc && b.LessonTime<toUtc && !b.IsReturn && !_db.Set<LessonEarningBatch>().Any(r=>r.ReversesBatchId==b.Id)).Select(b=>b.LessonSessionId).Distinct().ToListAsync();
            var covered=await _db.FixedLessonEarning.Where(e=>e.TeacherId==teacherId && e.LessonTime>=fromUtc && e.LessonTime<toUtc && !e.IsReturn && !_db.FixedLessonEarning.Any(r=>r.ReversesEarningId==e.Id)).Select(e=>e.LessonSessionId).Distinct().ToListAsync();
            rows=rows.Where(m=>m.TeacherAmount.HasValue || !covered.Contains(m.LessonId) && !batchCovered.Contains(m.LessonId)).Concat(fixedRows).Concat(batches).OrderByDescending(m=>m.LessonTime).ThenByDescending(m=>m.RecordedAt).ToList();
            var categoryIds=rows.Select(r=>r.CategoryId).Distinct().ToArray();var names=await _db.Category.AsNoTracking().Where(c=>categoryIds.Contains(c.Id)).Select(c=>new{c.Id,Name=c.Category_L.Where(t=>t.Language.Code=="TR").Select(t=>t.Name).FirstOrDefault()}).ToDictionaryAsync(c=>c.Id,c=>c.Name??"Kategori");
            foreach(var row in rows)row.Category=names.GetValueOrDefault(row.CategoryId)??"Kategori";
            var assigned=await _db.TeacherCategoryBranch.AsNoTracking().Where(a=>a.TeacherId==teacherId && a.Active).Select(a=>new{Id=a.CategoryBranch.CategoryId,Name=a.CategoryBranch.Category.Category_L.Where(t=>t.Language.Code=="TR").Select(t=>t.Name).FirstOrDefault()}).Distinct().ToListAsync();
            var activity=await ActivityLessons(teacherId,fromUtc,toUtc).ToListAsync();
            var legacy=await _db.LessonSession.CountAsync(l=>l.TeacherId==teacherId && l.Status==LessonStatus.Approved && l.StartTime>=fromUtc && l.StartTime<toUtc && !_db.MemberPackageMovement.Any(m=>m.LessonSessionId==l.Id && m.Type==MemberPackageMovementType.LessonDebit));return new(){TeacherName=name,Activity=activity,Items=rows,LegacyLessonCount=legacy,Categories=assigned.Select(a=>(a.Id,a.Name??"Kategori")).ToList()};
    }
    public Task<List<TeacherCommissionRule>> GetCommissionRulesAsync(int teacherId)=>_db.Set<TeacherCommissionRule>().AsNoTracking().Where(r=>r.TeacherId==teacherId).OrderByDescending(r=>r.StartDate).ToListAsync();
    public async Task<string?> AddCommissionRuleAsync(TeacherCommissionRule rule){
        await using var tx=await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Teacher\" WHERE \"Id\"={rule.TeacherId} FOR UPDATE");
        if(!await _db.User.AnyAsync(u=>u.Id==rule.CreatedByUserId && u.Active && u.UserRoleId==1))return "İşlem yetkisi doğrulanamadı.";
        if(!await _db.Teacher.AnyAsync(t=>t.Id==rule.TeacherId && t.Active && t.User.Active && t.User.UserRoleId==2))return "Aktif bir eğitmen seçiniz.";
        var retry=await _db.Set<TeacherCommissionRule>().AsNoTracking().SingleOrDefaultAsync(r=>r.RequestId==rule.RequestId);
        if(retry!=null)return retry.TeacherId==rule.TeacherId && retry.Percentage==rule.Percentage && retry.StartDate==rule.StartDate?null:"İstek değişti; sayfayı yenileyiniz.";
        var rules=await _db.Set<TeacherCommissionRule>().Where(r=>r.TeacherId==rule.TeacherId).OrderBy(r=>r.StartDate).ToListAsync();
        if(rules.Any(r=>r.StartDate==rule.StartDate))return "Bu başlangıç tarihi için zaten bir oran tanımı var. Yeni oran için farklı bir başlangıç tarihi seçiniz.";
        var previous=rules.LastOrDefault(r=>r.StartDate<rule.StartDate);var next=rules.FirstOrDefault(r=>r.StartDate>rule.StartDate);
        if(previous!=null)previous.EndDate=rule.StartDate;rule.EndDate=next?.StartDate;
        _db.Set<TeacherCommissionRule>().Add(rule);await _db.SaveChangesAsync();await tx.CommitAsync();return null;
    }
}

