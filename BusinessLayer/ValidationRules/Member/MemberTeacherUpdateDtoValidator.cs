using BusinessLayer.DTOs.Member.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.Member
{
    public class MemberTeacherUpdateDtoValidator : AbstractValidator<MemberTeacherUpdateDto>
    {
        public MemberTeacherUpdateDtoValidator()
        {
            RuleFor(x => x.MemberId).GreaterThan(0).WithMessage("Geçersiz üye bilgisi.");
            RuleFor(x => x.TeacherIds)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                    .WithMessage("Eğitmen seçim bilgisi geçersiz.")
                .Must(ids => ids.All(id => id > 0))
                    .WithMessage("Geçersiz eğitmen seçimi.");
        }
    }
}
