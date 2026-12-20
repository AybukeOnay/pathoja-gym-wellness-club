using BusinessLayer.DTOs.MemberPackage.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.MemberPackage
{
    public class MemberPackageSaleCreateDtoValidator : AbstractValidator<MemberPackageSaleCreateDto>
    {
        public MemberPackageSaleCreateDtoValidator()
        {
            RuleFor(x => x.RequestId).NotEmpty();
            RuleFor(x => x.ProductId).GreaterThan(0);
            RuleFor(x => x.ProductPriceId).GreaterThan(0).WithMessage("Fiyat seçeneğini seçiniz.");
            RuleFor(x => x.FeatureRevision).GreaterThanOrEqualTo(0);
            RuleFor(x => x.StartDate).NotEmpty().WithMessage("Paket başlangıç tarihini giriniz.");
            RuleFor(x => x.EndDate).Must((dto, endDate) => !endDate.HasValue || endDate.Value >= dto.StartDate).WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
            RuleFor(x => x.Members).Cascade(CascadeMode.Stop).NotEmpty().WithMessage("Üye seçiniz.")
                .Must(items =>
                    items.Count <= 100 &&
                    items.All(item => item != null))
                .WithMessage("Geçersiz üye listesi.")
                .Must(items =>
                    items.Select(item => item.MemberId)
                        .Distinct().Count() == items.Count)
                .WithMessage("Aynı üye aynı satışa iki kez eklenemez.");

            RuleForEach(x => x.Members).SetValidator(new MemberPackageSaleMemberDtoValidator());
        }
    }
}
