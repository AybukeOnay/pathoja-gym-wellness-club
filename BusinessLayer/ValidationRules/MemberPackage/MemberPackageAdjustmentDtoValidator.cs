using BusinessLayer.DTOs.MemberPackage.Admin;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using FluentValidation;

namespace BusinessLayer.ValidationRules.MemberPackage;

public class MemberPackageAdjustmentDtoValidator : AbstractValidator<MemberPackageAdjustmentDto>
{
    public MemberPackageAdjustmentDtoValidator()
    {
        RuleFor(x => x.MemberPackageId).GreaterThan(0);
        RuleFor(x => x.Revision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.Type).Must(x => x is MemberPackageMovementType.Gift or MemberPackageMovementType.PaidAddition or MemberPackageMovementType.Correction).WithMessage("İşlem türünü seçiniz.");
        RuleFor(x => x.Reason).MaximumLength(500);
        When(x => x.Type == MemberPackageMovementType.Correction, () =>
        {
            RuleFor(x => x.Reason).NotEmpty().MinimumLength(5).WithMessage("Düzeltme için en az 5 karakter açıklama giriniz.");
            RuleFor(x => x.RemainingLessons).NotNull().InclusiveBetween(0, MemberPackageLedger.MaximumLessons).WithMessage("Yeni kalan ders adedini giriniz.");
            RuleFor(x => x.RemainingAmount).NotNull().Must(Money).WithMessage("Kalan hakların tutarını geçerli biçimde giriniz.");
        });
        When(x => x.Type is MemberPackageMovementType.Gift or MemberPackageMovementType.PaidAddition, () =>
            RuleFor(x => x.LessonCount).NotNull().InclusiveBetween(1, 1000).WithMessage("Eklenecek ders adedi 1–1000 olmalıdır."));
        When(x => x.Type == MemberPackageMovementType.PaidAddition, () =>
            RuleFor(x => x.Amount).NotNull().GreaterThan(0).Must(Money).WithMessage("Ek ücret sıfırdan büyük ve en fazla iki ondalıklı olmalıdır."));
    }
    private static bool Money(decimal? value) => !value.HasValue || value >= 0 && value <= MemberPackageLedger.MaximumAmount && decimal.Round(value.Value, 2) == value;
}
