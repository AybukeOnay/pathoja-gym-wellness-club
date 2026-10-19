using BusinessLayer.DTOs.Member.Admin;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.ValidationRules.Member
{
    public class MemberUpdateDtoValidator : AbstractValidator<MemberUpdateDto>
    {
        public MemberUpdateDtoValidator(
            IValidator<MemberCreateDto> createValidator)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage("Geçersiz üye bilgisi.");

            RuleFor(x => new MemberCreateDto
            {
                Name = x.Name,
                LastName = x.LastName,
                PhoneNumber = x.PhoneNumber,
                Mail = x.Mail
            })
                .SetValidator(createValidator)
                .OverridePropertyName(string.Empty);
        }
    }
}
