using BusinessLayer.DTOs.Product.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.Product
{
    public class ProductUpdateDtoValidator : AbstractValidator<ProductUpdateDto>
    {
        public ProductUpdateDtoValidator(
            IValidator<ProductFeatureUpdateDto> featureValidator)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage("Geçersiz paket bilgisi.");
            RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Kategori seçiniz.");

            RuleFor(x => x.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                    .WithMessage("Paket adı zorunludur.")
                .Must(x => x.Trim().Length >= 2)
                    .WithMessage("Paket adı en az 2 karakter olmalıdır.")
                .MaximumLength(100)
                    .WithMessage("Paket adı en fazla 100 karakter olabilir.");

            RuleFor(x => x.Description)
                .MaximumLength(500)
                .WithMessage("Açıklama en fazla 500 karakter olabilir.");

            RuleFor(x => x.Features)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                    .WithMessage("Ders seçenekleri alınamadı.")
                .Must(features =>
                    features.All(f => f != null) &&
                    features
                        .Select(f => new
                        {
                            f.TotalLessonCount,
                            f.LessonDurationMinutes,
                            f.IsCancellable,
                            f.ParticipantCount
                        })
                        .Distinct()
                        .Count() == features.Count)
                    .WithMessage("Aynı ders seçeneği tekrar eklenemez.")
                .Must(features =>
                    features.Where(f => f.Id > 0)
                        .Select(f => f.Id)
                        .Distinct()
                        .Count()
                    == features.Count(f => f.Id > 0))
                    .WithMessage("Aynı seçenek kaydı tekrar gönderilemez.");

            RuleForEach(x => x.Features).NotNull().SetValidator(featureValidator);
        }
    }
}
