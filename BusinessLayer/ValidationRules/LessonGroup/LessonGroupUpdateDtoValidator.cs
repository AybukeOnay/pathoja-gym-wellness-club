using BusinessLayer.DTOs.LessonGroup.Admin;
using FluentValidation;

namespace BusinessLayer.ValidationRules.LessonGroup;

public class LessonGroupUpdateDtoValidator : AbstractValidator<LessonGroupUpdateDto>
{
    public LessonGroupUpdateDtoValidator()
    {
        RuleFor(x => x.Id).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Revision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.BranchId).GreaterThan(0).WithMessage("Şube seçiniz.");
        RuleFor(x => x.Name).MaximumLength(100).WithMessage("Grup adı en fazla 100 karakter olabilir.");
        RuleFor(x => x.MemberPackageIds).Cascade(CascadeMode.Stop).NotNull()
            .Must(ids => ids is { Count: > 0 and <= 100 } && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count)
            .WithMessage("En az bir paket sahibi seçiniz; aynı paket tekrar seçilemez.");
    }
}
