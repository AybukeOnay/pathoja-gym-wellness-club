using AutoMapper;
using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Member.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Concrete
{
    public class MemberManager : GenericManager<Member>, IMemberService
    {
        private readonly IMemberDal _memberDal;
        private readonly IMapper _mapper;
        private readonly IValidator<MemberCreateDto> _createValidator;
        private readonly IValidator<MemberUpdateDto> _updateValidator;

        public MemberManager(IMemberDal memberDal, 
            IMapper mapper,
            IValidator<MemberCreateDto> createValidator,
            IValidator<MemberUpdateDto> updateValidator) : base(memberDal)
        {
            _memberDal = memberDal;
            _mapper = mapper;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
        }

        public async Task CreateMemberAsync(MemberCreateDto memberCreateDto)
        {
            var normalizedDto = new MemberCreateDto
            {
                Name = memberCreateDto.Name?.Trim() ?? string.Empty,
                LastName = memberCreateDto.LastName?.Trim() ?? string.Empty,
                PhoneNumber = memberCreateDto.PhoneNumber?.Trim() ?? string.Empty,
                Mail = string.IsNullOrWhiteSpace(memberCreateDto.Mail)
           ? null
           : memberCreateDto.Mail.Trim()
            };

            var validationResult =await _createValidator.ValidateAsync(normalizedDto);

            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            var member = new Member
            {
                Name = normalizedDto.Name,
                LastName = normalizedDto.LastName,
                PhoneNumber = normalizedDto.PhoneNumber,
                Mail = normalizedDto.Mail,
                CreateDate = DateTime.UtcNow,
                Active = true,
                UserId = null
            };

            await _memberDal.InsertAsync(member);
        }

        public async Task DeactivateMemberAsync(int id)
        {
            var member = await _memberDal.GetByIdAsync(id);
            if (member == null) throw new KeyNotFoundException("Üye bulunamadı.");
            if (!member.Active) return;
            member.Active = false;
            await _memberDal.UpdateAsync(member);
        }

        public async Task<MemberUpdateDto?> GetMemberForUpdateAsync(int id)
        {
            var member = await _memberDal.GetByIdAsync(id);

            if (member == null) return null;

            return new MemberUpdateDto
            {
                Id = member.Id,
                Name = member.Name,
                LastName = member.LastName,
                PhoneNumber = member.PhoneNumber,
                Mail = member.Mail,
                Active = member.Active
            };
        }

        public async Task<List<MemberListDto>> GetMemberListAsync()
        {
            var members = await _memberDal.GetAllAsync();
            var orderedMembers = members.OrderBy(m => m.Name).ThenBy(m => m.Name).ThenBy(m => m.Id).ToList();
            return _mapper.Map<List<MemberListDto>>(orderedMembers);
        }

        public async Task<MemberListPageDto> GetMemberListAsync(string? search = null, bool? active = null, int page = 1)
        {
            const int pageSize = 10;
            search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
            var result = await _memberDal.GetPageAsync(search, active, page, pageSize);

            return new MemberListPageDto
            {
                Items = _mapper.Map<List<MemberListDto>>(result.items),
                Search = search,
                Active = active,
                PageNumber = result.pageNumber,
                PageSize = pageSize,
                TotalCount = result.totalCount
            };
        }

        public async Task<List<MemberExportDto>> GetMembersForExportAsync(string? search, bool? active)
        {
            search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
            var members = await _memberDal.GetMembersForExportAsync(search, active);
            return _mapper.Map<List<MemberExportDto>>(members);
        }

        public async Task UpdateMemberAsync(MemberUpdateDto memberUpdateDto)
        {
            var normalizedDto = new MemberUpdateDto
            {
                Id = memberUpdateDto.Id,
                Name = memberUpdateDto.Name?.Trim() ?? string.Empty,
                LastName = memberUpdateDto.LastName?.Trim() ?? string.Empty,
                PhoneNumber = string.IsNullOrWhiteSpace(memberUpdateDto.PhoneNumber) ? null : memberUpdateDto.PhoneNumber.Trim(),
                Mail = string.IsNullOrWhiteSpace(memberUpdateDto.Mail) ? null : memberUpdateDto.Mail.Trim(),
                Active = memberUpdateDto.Active
            };
            var result = await _updateValidator.ValidateAsync(normalizedDto);

            if (!result.IsValid)
                throw new ValidationException(result.Errors);

            var member = await _memberDal.GetByIdAsync(normalizedDto.Id);

            if (member == null)
                throw new KeyNotFoundException("Üye bulunamadı.");

            member.Name = normalizedDto.Name;
            member.LastName = normalizedDto.LastName;
            member.PhoneNumber = normalizedDto.PhoneNumber;
            member.Mail = normalizedDto.Mail;
            member.Active = normalizedDto.Active;

            await _memberDal.UpdateAsync(member);
        }
    }
}
