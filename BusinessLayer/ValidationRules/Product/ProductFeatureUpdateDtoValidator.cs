using BusinessLayer.DTOs.Product.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.Product
{
    public class ProductFeatureUpdateDtoValidator : AbstractValidator<ProductFeatureUpdateDto>
    {
        public ProductFeatureUpdateDtoValidator()
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0).WithMessage("Geçersiz seçenek bilgisi.");
            RuleFor(x => x.TotalLessonCount).Cascade(CascadeMode.Stop).NotNull().WithMessage("Ders sayısını giriniz.").GreaterThan(0).WithMessage("Ders sayısı sıfırdan büyük olmalıdır.");
            RuleFor(x => x.LessonDurationMinutes).GreaterThan(0).When(x => x.LessonDurationMinutes.HasValue).WithMessage("Ders süresi sıfırdan büyük olmalıdır.");
            
            RuleFor(x => x.IsCancellable).NotNull().WithMessage("İptal hakkını seçiniz.");
            RuleFor(x => x.ParticipantCount).InclusiveBetween(1, 100).WithMessage("Kişi sayısı 1–100 arasında olmalıdır.");
        }
    }
}
