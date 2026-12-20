using BusinessLayer.DTOs.Product.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.Product
{
    public class ProductCreateDtoValidator : AbstractValidator<ProductCreateDto>
    {
        public ProductCreateDtoValidator(IValidator<ProductFeatureCreateDto> featureValidator)
        {
            RuleFor(x => x.BranchId).GreaterThan(0).WithMessage("Şube seçiniz.");
            RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Kategori seçiniz.");
            RuleFor(x => x.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                    .WithMessage("Paket adı zorunludur.")
                .Must(x => x.Trim().Length >= 2)
                    .WithMessage("Paket adı en az 2 karakter olmalıdır.")
                .MaximumLength(100)
                    .WithMessage("Paket adı en fazla 100 karakter olabilir.");

            RuleFor(x => x.Description).MaximumLength(500).WithMessage("Açıklama en fazla 500 karakter olabilir.");

            RuleFor(x => x.Features).Cascade(CascadeMode.Stop).NotNull()
                    .WithMessage("En az bir ders seçeneği ekleyiniz.")
                .NotEmpty()
                    .WithMessage("En az bir ders seçeneği ekleyiniz.")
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
                .WithMessage(
                    "Aynı ders sayısı, süre ve iptal koşulu tekrar eklenemez.");

            RuleForEach(x => x.Features).NotNull().SetValidator(featureValidator);
        }
    }
}
