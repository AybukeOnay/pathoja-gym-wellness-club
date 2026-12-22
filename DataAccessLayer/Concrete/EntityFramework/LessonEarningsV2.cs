using DataAccessLayer.Concrete.Context;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
namespace DataAccessLayer.Concrete.EntityFramework;
public static class LessonEarningsV2
{
    public static async Task<TeacherEarningAgreement?> AgreementAsync(AppDbContext db,int teacher,DateTime time)
    {
        var day=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(time,DateTimeKind.Utc),TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
        return await db.Set<TeacherEarningAgreement>().AsNoTracking().SingleOrDefaultAsync(a=>a.TeacherId==teacher && a.StartDate<=day && (!a.EndDate.HasValue || day<a.EndDate));
    }
    // Caller holds the lesson row lock and transaction. Every change appends a full reversal plus a replacement batch.
    public static async Task<bool> CaptureAsync(AppDbContext db,LessonSession lesson,int actor,string reason)
    {
        var debits=await db.MemberPackageMovement.AsNoTracking().Where(m=>m.LessonSessionId==lesson.Id && m.Type==MemberPackageMovementType.LessonDebit && !db.MemberPackageMovement.Any(r=>r.ReversesMovementId==m.Id)).Include(m=>m.MemberPackage).ThenInclude(p=>p.MemberPackageGroup).ThenInclude(g=>g.Product).Include(m=>m.MemberPackage).ThenInclude(p=>p.Member).OrderBy(m=>m.Id).ToListAsync();
        if(lesson.PackageSnapshotId==null || debits.Count==0 || debits.Any(m=>m.TeacherShareAmount.HasValue))return false;
        if(debits.Select(m=>m.MemberPackage.MemberPackageGroup.CurrencyId).Distinct().Count()!=1)return false;
        var source=await db.MemberPackageGroup.AsNoTracking().Include(g=>g.Product).SingleAsync(g=>g.Id==lesson.PackageSnapshotId);
        var currency=debits[0].MemberPackage.MemberPackageGroup.CurrencyId;
        var key=string.Join(",",debits.Select(m=>m.Id));
        var old=await db.Set<LessonEarningBatch>().AsNoTracking().Include(b=>b.Payouts).SingleOrDefaultAsync(b=>b.LessonSessionId==lesson.Id && !b.IsReturn && !db.Set<LessonEarningBatch>().Any(r=>r.ReversesBatchId==b.Id));
        if(old!=null && old.SourceMovementIds==key && old.PerformingTeacherId==lesson.TeacherId && old.LessonTime==lesson.StartTime && old.CategoryId==source.Product.CategoryId && old.ParticipantCount==source.ParticipantCount)return false;
        var legacy=await db.FixedLessonEarning.AsNoTracking().SingleOrDefaultAsync(e=>e.LessonSessionId==lesson.Id && !e.IsReturn && !db.FixedLessonEarning.Any(r=>r.ReversesEarningId==e.Id));
        if(old==null && legacy!=null && legacy.SourceMovementIds==key && legacy.TeacherId==lesson.TeacherId && legacy.LessonTime==lesson.StartTime)return false;
        var refs=debits.ToDictionary(m=>m.MemberPackageId,m=>m.MemberPackage.Member.ReferredByTeacherId);
        if(old!=null){var frozen=JsonSerializer.Deserialize<Dictionary<int,int?>>(old.ReferralSnapshotJson)??new();foreach(var id in refs.Keys.ToList())if(frozen.TryGetValue(id,out var referrer))refs[id]=referrer;}
        var agreementIds=refs.Values.Where(v=>v.HasValue).Select(v=>v!.Value).Append(lesson.TeacherId).Distinct();
        var agreements=new Dictionary<int,TeacherEarningAgreement?>();foreach(var id in agreementIds)agreements[id]=await AgreementAsync(db,id,lesson.StartTime);
        var performing=agreements[lesson.TeacherId];
        var ownPercentage=performing?.ReferralPercentage.HasValue==true && refs.Values.Any(id=>id==lesson.TeacherId);
        var fixedCapacity=ownPercentage?debits.Count(m=>refs[m.MemberPackageId]!=lesson.TeacherId):source.ParticipantCount;
        var needsFixed=(performing?.UseFixedRate??true) && fixedCapacity>0;
        var customFixed=needsFixed&&performing?.FixedAmount.HasValue==true&&performing.FixedCurrencyId==currency?performing.FixedAmount:null;
        var rate=needsFixed&&!customFixed.HasValue?await FixedLessonEarningsWorkflow.FindRateAsync(db,source.Product.CategoryId,fixedCapacity,currency,lesson.StartTime):null;
        var missingRate=needsFixed && !customFixed.HasValue && rate==null;
        if(old!=null){db.Set<LessonEarningBatch>().Add(CloneReturn(old,lesson.Revision,actor,reason));await db.SaveChangesAsync();}
        if(legacy!=null){db.FixedLessonEarning.Add(new(){LessonSessionId=legacy.LessonSessionId,LessonRevision=lesson.Revision,TeacherId=legacy.TeacherId,LessonTime=legacy.LessonTime,CategoryId=legacy.CategoryId,ParticipantCount=legacy.ParticipantCount,CurrencyId=legacy.CurrencyId,CurrencyCode=legacy.CurrencyCode,FixedLessonRateId=legacy.FixedLessonRateId,Revenue=legacy.Revenue,TeacherAmount=legacy.TeacherAmount,ClubAmount=legacy.ClubAmount,IsReturn=true,ReversesEarningId=legacy.Id,SourceMovementIds=legacy.SourceMovementIds,MemberNames=legacy.MemberNames,PackageName=legacy.PackageName,ReferralSharePending=legacy.ReferralSharePending,ActorUserId=actor,RecordedAt=DateTime.UtcNow,Reason=reason});await db.SaveChangesAsync();}
        if(missingRate)return false;
        var revenue=debits.Sum(m=>m.UnitAmount??0m);
        var batch=new LessonEarningBatch{LessonSessionId=lesson.Id,LessonRevision=lesson.Revision,PerformingTeacherId=lesson.TeacherId,LessonTime=lesson.StartTime,CategoryId=source.Product.CategoryId,ParticipantCount=source.ParticipantCount,CurrencyId=currency,CurrencyCode=source.CurrencyCode,FixedLessonRateId=rate?.Id,Revenue=revenue,SourceMovementIds=key,ReferralSnapshotJson=JsonSerializer.Serialize(refs),MemberNames=string.Join(", ",debits.Select(m=>m.MemberPackage.MemberNameAtSale)),PackageName=source.ProductName,ActorUserId=actor,RecordedAt=DateTime.UtcNow,Reason=reason};
        var payouts=new Dictionary<int,LessonEarningPayout>();
        LessonEarningPayout Pay(int teacher){if(!payouts.TryGetValue(teacher,out var pay)){pay=new(){TeacherId=teacher,TeacherEarningAgreementId=agreements.GetValueOrDefault(teacher)?.Id};payouts[teacher]=pay;}return pay;}
        var performer=Pay(lesson.TeacherId);performer.BasisAmount=revenue;performer.FixedAmount=customFixed??rate?.Amount??0m;
        foreach(var group in debits.Where(m=>refs[m.MemberPackageId].HasValue).GroupBy(m=>refs[m.MemberPackageId]!.Value))
        {
            var agreement=agreements[group.Key];if(agreement?.ReferralPercentage==null)continue;
            var basis=group.Sum(m=>m.UnitAmount??0m);var pay=Pay(group.Key);pay.ReferralPercentage=agreement.ReferralPercentage;
            pay.ReferralAmount=decimal.Round(basis*agreement.ReferralPercentage.Value/100m,2,MidpointRounding.AwayFromZero);if(group.Key!=lesson.TeacherId)pay.BasisAmount=basis;
        }
        batch.Payouts=payouts.Values.ToList();batch.TeacherTotal=payouts.Values.Sum(p=>p.FixedAmount+p.ReferralAmount);batch.ClubAmount=revenue-batch.TeacherTotal;
        db.Set<LessonEarningBatch>().Add(batch);await db.SaveChangesAsync();return true;
    }
    private static LessonEarningBatch CloneReturn(LessonEarningBatch old,int revision,int actor,string reason)=>new(){LessonSessionId=old.LessonSessionId,LessonRevision=revision,PerformingTeacherId=old.PerformingTeacherId,LessonTime=old.LessonTime,CategoryId=old.CategoryId,ParticipantCount=old.ParticipantCount,CurrencyId=old.CurrencyId,CurrencyCode=old.CurrencyCode,FixedLessonRateId=old.FixedLessonRateId,Revenue=old.Revenue,TeacherTotal=old.TeacherTotal,ClubAmount=old.ClubAmount,IsReturn=true,ReversesBatchId=old.Id,SourceMovementIds=old.SourceMovementIds,ReferralSnapshotJson=old.ReferralSnapshotJson,MemberNames=old.MemberNames,PackageName=old.PackageName,ActorUserId=actor,RecordedAt=DateTime.UtcNow,Reason=reason,Payouts=old.Payouts.Select(p=>new LessonEarningPayout{TeacherId=p.TeacherId,TeacherEarningAgreementId=p.TeacherEarningAgreementId,FixedAmount=p.FixedAmount,ReferralAmount=p.ReferralAmount,BasisAmount=p.BasisAmount,ReferralPercentage=p.ReferralPercentage}).ToList()};
}

