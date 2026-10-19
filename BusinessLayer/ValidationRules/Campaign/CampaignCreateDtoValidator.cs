using BusinessLayer.DTOs.Campaign.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.Campaign
{
    public class CampaignCreateDtoValidator : AbstractValidator<CampaignCreateDto>
    {
        public CampaignCreateDtoValidator()
        {
            RuleFor(x => x.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                    .WithMessage("Kampanya adını giriniz.")
                .MinimumLength(2)
                    .WithMessage("Kampanya adı en az 2 karakter olmalıdır.")
                .MaximumLength(100)
                    .WithMessage("Kampanya adı en fazla 100 karakter olabilir.");

            RuleFor(x => x.Details).MaximumLength(500).WithMessage("Açıklama en fazla 500 karakter olabilir.");
            RuleFor(x => x.CurrencyId).GreaterThan(0).WithMessage("Para birimi seçiniz.");
            RuleFor(x => x.DiscountType).Must(value => value is "percentage" or "amount").WithMessage("Geçerli bir indirim türü seçiniz.");
           
            RuleFor(x => x.DiscountValue)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                    .WithMessage("İndirim değerini giriniz.")
                .GreaterThan(0m)
                    .WithMessage("İndirim sıfırdan büyük olmalıdır.")
                .LessThanOrEqualTo(999999999999.99m)
                    .WithMessage("İndirim değeri izin verilen sınırı aşıyor.")
                .Must(value =>
                    !value.HasValue ||
                    decimal.Round(value.Value, 2) == value.Value)
                .WithMessage("En fazla iki ondalık basamak kullanabilirsiniz.");
            When(x => x.DiscountType == "percentage", () =>
            {
                RuleFor(x => x.DiscountValue).LessThan(100m).WithMessage("Yüzde indirim 100'den küçük olmalıdır.");
            });

            RuleFor(x => x.StartTime).Cascade(CascadeMode.Stop).NotNull().WithMessage("Başlangıç tarihini giriniz.").Must(value => value != DateTime.MinValue).WithMessage("Geçerli bir başlangıç tarihi giriniz.");

            RuleFor(x => x.EndTime).Must((model, endTime) => !endTime.HasValue || !model.StartTime.HasValue || endTime.Value > model.StartTime.Value).WithMessage("Bitiş tarihi başlangıçtan sonra olmalıdır.");
        }
    }
}
