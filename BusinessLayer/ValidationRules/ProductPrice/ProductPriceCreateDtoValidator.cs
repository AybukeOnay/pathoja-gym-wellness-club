using BusinessLayer.DTOs.ProductPrice.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.ProductPrice
{
    public class ProductPriceCreateDtoValidator : AbstractValidator<ProductPriceCreateDto>
    {
        public ProductPriceCreateDtoValidator()
        {
            RuleFor(x => x.ProductId).GreaterThan(0).WithMessage("Paket bilgisi geçersiz.");
            RuleFor(x => x.ProductFeatureId).GreaterThan(0).WithMessage("Ders seçeneğini seçiniz.");
            RuleFor(x => x.BranchId).GreaterThan(0).WithMessage("Şube seçiniz.");
            RuleFor(x => x.CurrencyId).GreaterThan(0).WithMessage("Para birimi seçiniz.");
            RuleFor(x => x.Price).Cascade(CascadeMode.Stop).NotNull().WithMessage("Normal fiyatı giriniz.")
                .GreaterThan(0m)
                    .WithMessage("Normal fiyat sıfırdan büyük olmalıdır.")
                .LessThanOrEqualTo(999999999999.99m)
                    .WithMessage("Normal fiyat izin verilen sınırı aşıyor.")
                .Must(HasAtMostTwoDecimalPlaces)
                    .WithMessage("Fiyat en fazla iki ondalık basamak içerebilir.");

            RuleFor(x => x.CampaignId).GreaterThan(0).WithMessage("Geçerli bir kampanya seçiniz.").When(x => x.CampaignId.HasValue);
        }

        private static bool HasAtMostTwoDecimalPlaces(decimal? value)
        {
            return !value.HasValue || decimal.Round(value.Value, 2) == value.Value;
        }
    }
}

