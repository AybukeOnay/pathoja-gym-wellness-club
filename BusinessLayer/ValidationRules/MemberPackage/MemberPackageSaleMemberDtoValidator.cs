using BusinessLayer.DTOs.MemberPackage.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.MemberPackage
{
    public class MemberPackageSaleMemberDtoValidator : AbstractValidator<MemberPackageSaleMemberDto>
    {
        public MemberPackageSaleMemberDtoValidator()
        {
            RuleFor(x => x.MemberId).GreaterThan(0);

            RuleFor(x => x.SalePrice)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .WithMessage("Her üyenin satış tutarını giriniz.")
                .GreaterThanOrEqualTo(0)
                .WithMessage("Satış tutarı negatif olamaz.")
                .Must(value =>
                    !value.HasValue ||
                    decimal.Round(value.Value, 2) == value.Value)
                .WithMessage("Tutar en fazla iki ondalık basamak içerebilir.");

            RuleFor(x=>x.GiftLessonCount).InclusiveBetween(0,1000).WithMessage("Hediye ders sayısı 0–1000 arasında olmalıdır.");
            RuleFor(x=>x.VatPercentage).InclusiveBetween(0m,100m).When(x=>x.VatPercentage.HasValue).WithMessage("KDV oranı 0–100 arasında olmalıdır.");
            RuleFor(x => x.DiscountReason).MaximumLength(500).WithMessage("İndirim gerekçesi en fazla 500 karakter olabilir.");
        }
    }
}
