using EntityLayer.Concrete;
using System.Text.Json;

namespace EntityLayer.Rules;

public class MemberPackageLessonLot
{
    public int LessonCount { get; set; }
    public decimal Amount { get; set; }
    public MemberPackageMovementType Source { get; set; }
}

public class MemberPackageLedgerState
{
    public decimal UsedAmount { get; set; }
    public List<MemberPackageLessonLot> Lots { get; set; } = new();
    public int RemainingLessons => Lots.Sum(x => x.LessonCount);
    public decimal RemainingAmount => Lots.Sum(x => x.Amount);
    public decimal CurrentAmount => UsedAmount + RemainingAmount;
}

public static class MemberPackageLedger
{
    public const decimal MaximumAmount = 999999999999.99m;
    public const int MaximumLessons = 100000;
    public static string Serialize(MemberPackageLedgerState state) => JsonSerializer.Serialize(state.Lots);
    public static MemberPackageLedgerState Project(MemberPackage package, MemberPackageMovement? latest)
    {
        if (package.UsedLessonCount < 0 || package.UsedLessonCount > package.TotalLessonCount)
            throw new InvalidOperationException("Paketin kullanılan ders sayısı geçersiz.");
        var state = new MemberPackageLedgerState();
        var previouslyUsed = 0;
        if (latest == null)
        {
            if (package.TotalLessonCount != package.OriginalLessonCount || package.CurrentPrice != package.SalePrice)
                throw new InvalidOperationException("Paket hareket geçmişi eksik. Önce kayıt kontrol edilmelidir.");
            state.Lots.Add(new() { LessonCount = package.OriginalLessonCount, Amount = package.SalePrice, Source = MemberPackageMovementType.Purchase });
        }
        else
        {
            if (latest.AfterTotalLessons != package.TotalLessonCount || latest.AfterAmount != package.CurrentPrice)
                throw new InvalidOperationException("Paket değerleri hareket geçmişiyle uyuşmuyor.");
            state.Lots = JsonSerializer.Deserialize<List<MemberPackageLessonLot>>(latest.AfterLotsJson) ?? new();
            state.UsedAmount = latest.UsedAmountAtChange;
            previouslyUsed = latest.UsedLessonsAtChange;
        }
        var toConsume = package.UsedLessonCount - previouslyUsed;
        if (toConsume < 0) throw new InvalidOperationException("Kullanım sayacı geçmiş hareketten geriye alınmış. Kayıt kontrol edilmelidir.");
        // Future usage shares the remaining balance across remaining rights. Prior consumed values stay frozen in movement history.
        if(toConsume>0 && state.Lots.Count>1)state.Lots=new(){new(){LessonCount=state.RemainingLessons,Amount=state.RemainingAmount,Source=MemberPackageMovementType.Correction}};
        foreach (var lot in state.Lots)
        {
            if (lot.LessonCount <= 0 || lot.Amount < 0) throw new InvalidOperationException("Paket hak dağılımı geçersiz.");
            if (toConsume == 0) break;
            var count = Math.Min(toConsume, lot.LessonCount);
            var amount = count == lot.LessonCount ? lot.Amount : decimal.Round(lot.Amount * count / lot.LessonCount, 2, MidpointRounding.AwayFromZero);
            lot.LessonCount -= count; lot.Amount -= amount; state.UsedAmount += amount; toConsume -= count;
        }
        state.Lots.RemoveAll(x => x.LessonCount == 0);
        if (toConsume != 0 || state.RemainingLessons != package.TotalLessonCount - package.UsedLessonCount || state.CurrentAmount != package.CurrentPrice)
            throw new InvalidOperationException("Paket hakları hareket geçmişiyle uyuşmuyor.");
        return state;
    }
    public static MemberPackageMovement Initial(MemberPackage package, int actor, string actorName, DateTime createdAt)
    {
        var state = Project(package, null);
        return new()
        {
            RequestId = Guid.NewGuid(), MemberPackageId = package.Id, Type = MemberPackageMovementType.Purchase,
            Revision = 0, AfterTotalLessons = package.TotalLessonCount, AfterAmount = package.SalePrice,
            UsedLessonsAtChange = package.UsedLessonCount, UsedAmountAtChange = state.UsedAmount,
            AfterLotsJson = Serialize(state), Reason = "İlk paket satışı", ActorUserId = actor, ActorName = actorName, CreatedAt = createdAt
        };
    }
    public static MemberPackageMovement Adjust(MemberPackage package, MemberPackageMovement? latest,
        MemberPackageMovementType type, int? lessons, decimal? amount, int? remainingLessons, decimal? remainingAmount,
        Guid requestId, string hash, string reason, int actor, string actorName)
    {
        var state = Project(package, latest);
        var movement = new MemberPackageMovement
        {
            RequestId = requestId, RequestHash = hash, MemberPackageId = package.Id, Type = type,
            BeforeTotalLessons = package.TotalLessonCount, BeforeAmount = package.CurrentPrice,
            UsedLessonsAtChange = package.UsedLessonCount, UsedAmountAtChange = state.UsedAmount,
            BeforeLotsJson = Serialize(state), Reason = reason, ActorUserId = actor, ActorName = actorName,
            CreatedAt = DateTime.UtcNow, Revision = package.Revision + 1
        };
        if (type is MemberPackageMovementType.Gift or MemberPackageMovementType.PaidAddition)
        {
            if (lessons is null or <= 0 || lessons > 1000) throw new InvalidOperationException("Eklenecek ders sayısı 1–1000 arasında olmalıdır.");
            if (type == MemberPackageMovementType.Gift && amount.GetValueOrDefault() != 0)
                throw new InvalidOperationException("Hediye ders için ücret girilemez.");
            if (type == MemberPackageMovementType.PaidAddition && (amount is null or <= 0 || !ValidMoney(amount.Value)))
                throw new InvalidOperationException("Ek ücret sıfırdan büyük, en fazla iki ondalıklı olmalıdır.");
            state.Lots = new(){new(){LessonCount=checked(state.RemainingLessons+lessons.Value),Amount=state.RemainingAmount+(type==MemberPackageMovementType.Gift?0m:amount!.Value),Source=type}};
        }
        else if (type == MemberPackageMovementType.Correction)
        {
            if (remainingLessons is null or < 0 || remainingLessons > MaximumLessons || remainingAmount == null || !ValidMoney(remainingAmount.Value))
                throw new InvalidOperationException("Kalan ders adedi ve kalan hakların tutarını kontrol ediniz.");
            if (remainingLessons == 0 && remainingAmount != 0)
                throw new InvalidOperationException("Kalan ders sıfırken kalan hakların tutarı da sıfır olmalıdır.");
            // A correction reprices only unused rights. Previously consumed lesson value is preserved.
            state.Lots = remainingLessons > 0 ? new() { new() { LessonCount = remainingLessons.Value, Amount = remainingAmount.Value, Source = type } } : new();
        }
        else throw new InvalidOperationException("Geçersiz paket işlemi.");
        var total = checked(package.UsedLessonCount + state.RemainingLessons);
        if (total > MaximumLessons || !ValidMoney(state.CurrentAmount)) throw new InvalidOperationException("Paketin ders veya tutar sınırı aşılıyor.");
        if (total == package.TotalLessonCount && state.CurrentAmount == package.CurrentPrice)
            throw new InvalidOperationException("Ders adedinde veya tutarda değişiklik yapmadınız.");
        movement.AfterTotalLessons = total; movement.AfterAmount = state.CurrentAmount; movement.AfterLotsJson = Serialize(state);
        package.TotalLessonCount = total; package.CurrentPrice = state.CurrentAmount; package.Revision++;
        return movement;
    }
    private static bool ValidMoney(decimal value) => value >= 0 && value <= MaximumAmount && decimal.Round(value, 2) == value;
}

