using BusinessLayer.DTOs.CategoryBranch.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.CategoryBranch
{
    public class CategoryBranchUpdateDtoValidator : AbstractValidator<CategoryBranchUpdateDto>
    {
        public CategoryBranchUpdateDtoValidator()
        {
            RuleFor(x => x.BranchId).GreaterThan(0).WithMessage("Şube seçiniz.");
            RuleFor(x => x.CategoryIds).NotNull().WithMessage("Kategori seçimleri okunamadı.");
            RuleForEach(x => x.CategoryIds).GreaterThan(0).WithMessage("Geçersiz kategori seçimi.");
        }
    }
}
