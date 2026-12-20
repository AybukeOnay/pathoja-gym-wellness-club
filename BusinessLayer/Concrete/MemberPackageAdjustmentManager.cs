using BusinessLayer.Abstract;
using BusinessLayer.DTOs.MemberPackage.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using FluentValidation;
using FluentValidation.Results;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BusinessLayer.Concrete;

public class MemberPackageAdjustmentManager : IMemberPackageAdjustmentService
{
    private readonly IMemberPackageAdjustmentDal _dal;
    private readonly IValidator<MemberPackageAdjustmentDto> _validator;
    public MemberPackageAdjustmentManager(IMemberPackageAdjustmentDal dal, IValidator<MemberPackageAdjustmentDto> validator) { _dal = dal; _validator = validator; }
    public async Task<MemberPackageAdjustmentPageDto?> GetAsync(int packageId, int historyPage = 1)
    {
        var package = await _dal.GetPackageAsync(packageId); if (package == null) return null;
        var state = MemberPackageLedger.Project(package, package.Movements.FirstOrDefault());
        var history = await _dal.GetHistoryAsync(packageId, historyPage);
        return new()
        {
            Adjustment = new() { MemberPackageId = package.Id, Revision = package.Revision, RequestId = Guid.NewGuid(), RemainingLessons = state.RemainingLessons, RemainingAmount = state.RemainingAmount },
            MemberName = $"{package.Member.Name} {package.Member.LastName}", ProductName = package.MemberPackageGroup.ProductName,
            CurrencyCode = package.MemberPackageGroup.CurrencyCode, OriginalLessons = package.OriginalLessonCount,
            OriginalSalePrice = package.SalePrice, TotalLessons = package.TotalLessonCount, UsedLessons = package.UsedLessonCount,
            CurrentPrice = package.CurrentPrice, RemainingAmount = state.RemainingAmount, UsedAmount = state.UsedAmount,
            HistoryPage = history.Page, HistoryTotal = history.Count,
            History = history.Items.Select(x => new MemberPackageMovementDto
            {
                BeforeRemainingLessons = Lots(x.BeforeLotsJson).Sum(l=>l.LessonCount), AfterRemainingLessons = Lots(x.AfterLotsJson).Sum(l=>l.LessonCount),
                BeforeBalance = Lots(x.BeforeLotsJson).Sum(l=>l.Amount), AfterBalance = Lots(x.AfterLotsJson).Sum(l=>l.Amount),
                TypeText = x.Type switch { MemberPackageMovementType.Purchase => "İlk satış", MemberPackageMovementType.Gift => "Hediye ders", MemberPackageMovementType.PaidAddition => "Ücretli ek ders", MemberPackageMovementType.LessonDebit => "Ders kullanımı", MemberPackageMovementType.LessonReturn => "Ders iadesi", _ => "Düzeltme" },
                CreatedAt = x.CreatedAt, ActorName = x.ActorName, BeforeTotal = x.BeforeTotalLessons, AfterTotal = x.AfterTotalLessons,
                UsedAtChange = x.UsedLessonsAtChange, BeforeAmount = x.BeforeAmount, AfterAmount = x.AfterAmount, Reason = x.Reason
            }).ToList()
        };
    }
    private static List<MemberPackageLessonLot> Lots(string json) => JsonSerializer.Deserialize<List<MemberPackageLessonLot>>(json) ?? new();
    public async Task AdjustAsync(MemberPackageAdjustmentDto dto, int actorId)
    {
        dto.Reason = dto.Reason?.Trim();
        await _validator.ValidateAndThrowAsync(dto);
        var reason = string.IsNullOrWhiteSpace(dto.Reason) ? dto.Type == MemberPackageMovementType.Gift ? "Hediye ders eklendi" : "Ücretli ek ders eklendi" : dto.Reason;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        { dto.MemberPackageId, dto.Type, dto.LessonCount, dto.Amount, dto.RemainingLessons, dto.RemainingAmount, Reason = reason }))));
        try { await _dal.AdjustAsync(dto.MemberPackageId, dto.Revision, dto.RequestId, hash, dto.Type, dto.LessonCount, dto.Amount, dto.RemainingLessons, dto.RemainingAmount, reason, actorId); }
        catch (InvalidOperationException e) { throw new ValidationException(new[] { new ValidationFailure(string.Empty, e.Message) }); }
    }
}
