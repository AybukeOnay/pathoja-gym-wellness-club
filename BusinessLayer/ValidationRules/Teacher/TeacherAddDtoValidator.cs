using BusinessLayer.DTOs.Teacher;
using FluentValidation;
using System.Text.RegularExpressions;

namespace BusinessLayer.ValidationRules.Teacher
{
    public class TeacherAddDtoValidator : AbstractValidator<TeacherAddDto>
    {
        private static readonly string[] AllowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public TeacherAddDtoValidator()
        {
            RuleFor(x => x.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Ad alanı zorunludur.")
                .Must(value => value.Trim().Length is >= 2 and <= 100)
                .WithMessage("Ad 2–100 karakter arasında olmalıdır.");

            RuleFor(x => x.LastName)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Soyad alanı zorunludur.")
                .Must(value => value.Trim().Length is >= 3 and <= 100)
                .WithMessage("Soyad 3–100 karakter arasında olmalıdır.");

            RuleFor(x => x.Mail)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("E-posta alanı zorunludur.")
                .MaximumLength(150)
                    .WithMessage("E-posta en fazla 150 karakter olabilir.")
                .EmailAddress()
                    .WithMessage("Geçerli bir e-posta adresi giriniz.")
                .Matches(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")
                    .WithMessage("E-posta adresini tam olarak giriniz.");

            RuleFor(x => x.Password)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Şifre alanı zorunludur.")
                .Length(8, 50)
                    .WithMessage("Şifre 8–50 karakter arasında olmalıdır.")
                .Must(value => !value.Any(char.IsWhiteSpace))
                    .WithMessage("Şifre boşluk içermemelidir.")
                .Matches("[A-ZÇĞİÖŞÜ]")
                    .WithMessage("Şifre en az bir büyük harf içermelidir.")
                .Matches("[a-zçğıöşü]")
                    .WithMessage("Şifre en az bir küçük harf içermelidir.")
                .Matches("[0-9]")
                    .WithMessage("Şifre en az bir rakam içermelidir.")
                .Matches(@"[^\p{L}\p{N}\s]")
                    .WithMessage("Şifre en az bir simge içermelidir.");

            When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber), () =>
            {
                RuleFor(x => x.PhoneNumber)
                    .Must(value =>
                    {
                        var normalized = Regex.Replace(value!, @"[\s().-]", "");
                        return Regex.IsMatch(normalized, @"^\+?[0-9]{10,15}$");
                    })
                    .WithMessage("Geçerli bir telefon numarası giriniz.");
            });

            RuleFor(x => x.CategoryIds).NotEmpty().WithMessage("En az bir branş seçiniz.");
            RuleForEach(x => x.CategoryIds).GreaterThan(0).WithMessage("Geçersiz branş seçimi.");
            RuleFor(x => x.BranchIds).NotEmpty().WithMessage("En az bir şube seçiniz.");
            RuleForEach(x => x.BranchIds).GreaterThan(0).WithMessage("Geçersiz şube seçimi.");
            RuleFor(x => x.ImageFile)
                .Cascade(CascadeMode.Stop)
                .Must(file => file == null || file.Length > 0)
                    .WithMessage("Seçilen fotoğraf boş.")
                .Must(file => file == null || file.Length <= 2 * 1024 * 1024)
                    .WithMessage("Fotoğraf en fazla 2 MB olabilir.")
                .Must(file => file == null ||
                    AllowedExtensions.Contains(
                        Path.GetExtension(file.FileName).ToLowerInvariant()))
                .WithMessage("JPG, PNG veya WEBP fotoğraf seçiniz.");
        }
    }
}