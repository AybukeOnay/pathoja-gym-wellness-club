using EntityLayer.Concrete;

namespace EntityLayer.Rules;

public static class MemberPackageLessonUsage
{
    public static MemberPackageMovement Consume(MemberPackage package, MemberPackageMovement latest, int lessonId, int lessonRevision, int actorId, string actor, string reason)
    {
        var before = MemberPackageLedger.Project(package, latest);
        if (before.RemainingLessons < 1) throw new InvalidOperationException("Paketin kalan ders hakkı bu işlem için yeterli değil.");
        var beforeJson = MemberPackageLedger.Serialize(before);
        var source = before.Lots[0].Source;
        package.UsedLessonCount++;
        var after = MemberPackageLedger.Project(package, latest);
        var amount = after.UsedAmount - before.UsedAmount;
        package.Revision++;
        return new()
        {
            RequestId = Guid.NewGuid(), Type = MemberPackageMovementType.LessonDebit, MemberPackageId = package.Id,
            LessonSessionId = lessonId, LessonRevision = lessonRevision, UnitAmount = amount, UsageSource = source,
            Revision = package.Revision, BeforeTotalLessons = package.TotalLessonCount, AfterTotalLessons = package.TotalLessonCount,
            BeforeAmount = package.CurrentPrice, AfterAmount = package.CurrentPrice,
            UsedLessonsAtChange = package.UsedLessonCount, UsedAmountAtChange = after.UsedAmount,
            BeforeLotsJson = beforeJson, AfterLotsJson = MemberPackageLedger.Serialize(after),
            Reason = reason, ActorUserId = actorId, ActorName = actor, CreatedAt = DateTime.UtcNow
        };
    }
    public static MemberPackageMovement Return(MemberPackage package, MemberPackageMovement latest, MemberPackageMovement debit,
        int lessonId, int lessonRevision, int actorId, string actor, string reason)
    {
        if (debit.Type != MemberPackageMovementType.LessonDebit || debit.UnitAmount == null || debit.MemberPackageId != package.Id || package.UsedLessonCount < 1)
            throw new InvalidOperationException("Ders iadesi için kullanım hareketi geçersiz.");
        var state = MemberPackageLedger.Project(package, latest);
        var beforeJson = MemberPackageLedger.Serialize(state);
        if (state.UsedAmount < debit.UnitAmount) throw new InvalidOperationException("İade tutarı kullanılan ders değeriyle uyuşmuyor.");
        state.UsedAmount -= debit.UnitAmount.Value;
        state.Lots.Insert(0, new() { LessonCount = 1, Amount = debit.UnitAmount.Value, Source = debit.UsageSource ?? MemberPackageMovementType.Purchase });
        package.UsedLessonCount--; package.Revision++;
        return new()
        {
            RequestId = Guid.NewGuid(), Type = MemberPackageMovementType.LessonReturn, MemberPackageId = package.Id,
            LessonSessionId = lessonId, LessonRevision = lessonRevision, UnitAmount = debit.UnitAmount, UsageSource = debit.UsageSource, ReversesMovementId = debit.Id,
            Revision = package.Revision, BeforeTotalLessons = package.TotalLessonCount, AfterTotalLessons = package.TotalLessonCount,
            BeforeAmount = package.CurrentPrice, AfterAmount = package.CurrentPrice,
            UsedLessonsAtChange = package.UsedLessonCount, UsedAmountAtChange = state.UsedAmount,
            BeforeLotsJson = beforeJson, AfterLotsJson = MemberPackageLedger.Serialize(state),
            Reason = reason, ActorUserId = actorId, ActorName = actor, CreatedAt = DateTime.UtcNow
        };
    }
}
