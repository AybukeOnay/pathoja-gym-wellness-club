using BusinessLayer.DTOs.Category.Admin;
using FluentValidation;
namespace BusinessLayer.ValidationRules.Category;
public class CategoryEditDtoValidator:AbstractValidator<CategoryEditDto>
{
    public CategoryEditDtoValidator(){
        RuleFor(c=>c.Id).GreaterThanOrEqualTo(0);
        RuleFor(c=>c.Name).NotEmpty().WithMessage("Kategori adı zorunludur.").MinimumLength(2).WithMessage("Kategori adı en az 2 karakter olmalıdır.").MaximumLength(100).WithMessage("Kategori adı en fazla 100 karakter olabilir.");
        RuleFor(c=>c.Header).MaximumLength(150).WithMessage("Başlık en fazla 150 karakter olabilir.");
        RuleFor(c=>c.Description).MaximumLength(500).WithMessage("Açıklama en fazla 500 karakter olabilir.");
        RuleFor(c=>c.ParentCategoryId).GreaterThan(0).When(c=>c.ParentCategoryId.HasValue);
        RuleFor(c=>c.BranchIds).NotNull().Must(ids=>ids!=null && ids.Count<=200 && ids.All(id=>id>0)).WithMessage("Geçerli şubeler seçiniz.");
        RuleFor(c=>c.Version).NotEmpty().When(c=>c.Id>0).WithMessage("Formu kapatıp yeniden açınız.");
    }
}
