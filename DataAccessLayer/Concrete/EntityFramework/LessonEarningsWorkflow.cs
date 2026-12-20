using DataAccessLayer.Concrete.Context;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
namespace DataAccessLayer.Concrete.EntityFramework;
public static class LessonEarningsWorkflow
{
    public static async Task CaptureAsync(AppDbContext db,MemberPackageMovement movement,LessonSession lesson,int memberId,bool preserveLegacyPercentage = false)
    {
        movement.PerformingTeacherIdAtUse=lesson.TeacherId;movement.LessonStartTimeAtUse=lesson.StartTime;
        var member=await db.Member.AsNoTracking().Where(m=>m.Id==memberId).Select(m=>new{m.ReferredByTeacherId,m.ReferralRecordedAt}).SingleAsync();
        movement.ReferredByTeacherIdAtUse=member.ReferredByTeacherId;
        if(!preserveLegacyPercentage){movement.EarningRuleCode="fixed-lesson-ledger";return;}
        if(!member.ReferralRecordedAt.HasValue){movement.EarningRuleCode="origin-unknown";return;}
        if(member.ReferredByTeacherId!=lesson.TeacherId){movement.EarningRuleCode="agreement-not-defined";return;}
        var zone=TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");var day=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(lesson.StartTime,DateTimeKind.Utc),zone));
        var rule=await db.Set<TeacherCommissionRule>().AsNoTracking().SingleOrDefaultAsync(r=>r.TeacherId==lesson.TeacherId && r.StartDate<=day && (!r.EndDate.HasValue || day<r.EndDate.Value));
        if(rule==null){movement.EarningRuleCode="rule-missing";return;}
        movement.TeacherCommissionRuleId=rule.Id;movement.TeacherShareRate=rule.Percentage;
        movement.TeacherShareAmount=Math.Round(movement.UnitAmount!.Value*rule.Percentage/100m,2,MidpointRounding.AwayFromZero);
        movement.ClubShareAmount=movement.UnitAmount-movement.TeacherShareAmount;movement.EarningRuleCode="referral-percentage-v1";
    }
    public static void CopyForReturn(MemberPackageMovement debit,MemberPackageMovement refund){
        refund.PerformingTeacherIdAtUse=debit.PerformingTeacherIdAtUse;refund.ReferredByTeacherIdAtUse=debit.ReferredByTeacherIdAtUse;
        refund.LessonStartTimeAtUse=debit.LessonStartTimeAtUse;refund.TeacherCommissionRuleId=debit.TeacherCommissionRuleId;
        refund.TeacherShareRate=debit.TeacherShareRate;refund.TeacherShareAmount=debit.TeacherShareAmount;refund.ClubShareAmount=debit.ClubShareAmount;refund.EarningRuleCode=debit.EarningRuleCode;
    }
}
