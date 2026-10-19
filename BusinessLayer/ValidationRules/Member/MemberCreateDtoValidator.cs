using BusinessLayer.DTOs.Member.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.Member
{
    public class MemberCreateDtoValidator : AbstractValidator<MemberCreateDto>
    {
        public MemberCreateDtoValidator()
        {
            RuleFor(x => x.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Ad alanı zorunludur.")
                .Must(x => x.Trim().Length >= 2)
                    .WithMessage("Ad en az 2 karakter olmalıdır.")
                .MaximumLength(100)
                    .WithMessage("Ad en fazla 100 karakter olabilir.");

            RuleFor(x => x.LastName)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Soyad alanı zorunludur.")
                .Must(x => x.Trim().Length >= 2)
                    .WithMessage("Soyad en az 2 karakter olmalıdır.")
                .MaximumLength(100)
                    .WithMessage("Soyad en fazla 100 karakter olabilir.");

            RuleFor(x => x.PhoneNumber)
                .Cascade(CascadeMode.Stop)
                .MaximumLength(20)
                    .WithMessage("Telefon en fazla 20 karakter olabilir.")
                .Matches(@"^\+?[0-9 ()-]+$")
                    .WithMessage("Geçerli bir telefon numarası giriniz.")
                .Must(x =>
                    x.Count(c => c >= '0' && c <= '9') >= 10 &&
                    x.Count(c => c >= '0' && c <= '9') <= 15)
                    .WithMessage("Telefon numarası 10–15 rakam içermelidir.")
                .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

            RuleFor(x => x.Mail)
                .Cascade(CascadeMode.Stop)
                .MaximumLength(120)
                    .WithMessage("E-posta en fazla 120 karakter olabilir.")
                .EmailAddress()
                    .WithMessage("Geçerli bir e-posta adresi giriniz.")
                .Matches(@"^[^@\s]+@(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]*[a-zA-Z0-9])?\.)+[a-zA-Z]{2,}$")
                    .WithMessage(
                        "Tam bir e-posta adresi giriniz. Örnek: isim@gmail.com")
                .When(x => !string.IsNullOrWhiteSpace(x.Mail));
        }

    }
}

