using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Member.Admin;
using DataAccessLayer.Abstract;
using FluentValidation;
using FluentValidation.Results;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Concrete
{
    public class MemberTeacherManager : IMemberTeacherService
    {
        private readonly IMemberTeacherDal _memberTeacherDal;
        private readonly IValidator<MemberTeacherUpdateDto> _validator;

        public MemberTeacherManager(IMemberTeacherDal memberTeacherDal,IValidator<MemberTeacherUpdateDto> validator)
        {
            _memberTeacherDal = memberTeacherDal;
            _validator = validator;
        }

        public async Task<MemberTeacherAssignmentDto?> GetAssignmentAsync(int memberId)
        {
            var member = await _memberTeacherDal.GetMemberForAssignmentAsync(memberId);

            if (member == null)
                return null;

            var selectedIds = member.MemberTeachers.Where(relation => relation.Active).Select(relation => relation.TeacherId).Distinct().ToList();

            var teachers = await _memberTeacherDal.GetTeacherOptionsAsync(selectedIds);

            return new MemberTeacherAssignmentDto
            {
                MemberId = member.Id,
                MemberName = $"{member.Name} {member.LastName}".Trim(),
                MemberActive = member.Active,
                TeacherIds = selectedIds,

                Options = teachers.Select(teacher =>
                    new MemberTeacherOptionDto
                    {
                        Id = teacher.Id,
                        Name = $"{teacher.User.Name} {teacher.User.LastName}".Trim(),

                        CanUse = teacher.Active &&
                                 teacher.User.Active &&
                                 teacher.User.UserRoleId == 2
                    }).ToList()
            };
        }

        public async Task UpdateAssignmentAsync(MemberTeacherUpdateDto dto)
        {
            var validation = await _validator.ValidateAsync(dto);
            if (!validation.IsValid)
                throw new ValidationException(validation.Errors);

            var result = await _memberTeacherDal.UpdateAssignmentAsync(dto.MemberId, dto.TeacherIds.Distinct().ToList());
            if (result == MemberTeacherSaveResult.Saved)
                return;
            if (result == MemberTeacherSaveResult.NotFound)
                throw new KeyNotFoundException("Üye bulunamadı.");

            throw new ValidationException(new[]
            {
                new ValidationFailure(nameof(dto.TeacherIds),"Seçilen eğitmenlerden biri bulunamadı veya atamaya uygun değil.")
            });
        }
    }
}

