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

        public async Task<int> CreateMemberAsync(MemberCreateDto memberCreateDto)
        {
            var normalizedDto = await PrepareCreateDtoAsync(memberCreateDto);

            var member = new Member
            {
                ReferredByTeacherId = await ValidateSource(normalizedDto.RegistrationSource, null, false),
                ReferralRecordedAt = DateTime.UtcNow,
                Name = normalizedDto.Name,
                LastName = normalizedDto.LastName,
                PhoneNumber = normalizedDto.PhoneNumber,
                Mail = normalizedDto.Mail,
                CreateDate = DateTime.UtcNow,
                Active = true,
                UserId = null
            };

            await _memberDal.InsertAsync(member);
         
            return member.Id;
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
                RegistrationSource = !member.ReferralRecordedAt.HasValue ? "unknown" : member.ReferredByTeacherId?.ToString() ?? "club",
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

        public async Task<MemberListPageDto> GetMemberListAsync(string? search = null, bool? active = null, int page = 1,int pageSize=5,DataAccessLayer.Models.MemberListFilter? filter=null)
        {
            pageSize=pageSize is 30 or 50?pageSize:5;filter??=new();
            var options=await _memberDal.GetMemberFilterOptionsAsync();
            search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
            var result = await _memberDal.GetPageAsync(search, active, page, pageSize,filter);
            var items = _mapper.Map<List<MemberListDto>>(result.items);
            var packages = await _memberDal.GetPackageBalancesAsync(items.Select(x => x.Id).ToList());
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
            var byMember = packages.ToLookup(x => x.MemberId);
            foreach (var item in items)
            {
                item.Packages = byMember[item.Id].Select(p => new MemberPackageBalanceDto
                {
                    MemberPackageId = p.Id, PackageName = p.MemberPackageGroup.ProductName,
                    Balance=EntityLayer.Rules.MemberPackageLedger.Project(p,p.Movements.OrderByDescending(m=>m.Revision).FirstOrDefault()).RemainingAmount,Currency=p.MemberPackageGroup.CurrencyCode,BranchName = p.MemberPackageGroup.BranchName, ParticipantCount = p.MemberPackageGroup.ParticipantCount,
                    Total = p.TotalLessonCount, Used = p.UsedLessonCount,
                    Expired = p.EndDate.HasValue && p.EndDate.Value < today, NotStarted = p.StartDate > today
                }).OrderBy(x => x.Expired).ThenBy(x => x.NotStarted).ThenByDescending(x => x.Remaining > 0)
                  .ThenBy(x => x.Remaining).ToList();
            }

            return new MemberListPageDto
            {
                Items = items,Filter=filter,Categories=options.Categories.OrderBy(c=>c.Text).ToList(),Branches=options.Branches,
                Search = search,
                Active = active,
                PageNumber = result.pageNumber,
                PageSize = pageSize,
                TotalCount = result.totalCount
            };
        }

        public async Task<List<MemberExportDto>> GetMembersForExportAsync(string? search, bool? active,DataAccessLayer.Models.MemberListFilter? filter=null)
        {
            search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
            var members = await _memberDal.GetMembersForExportAsync(search, active,filter);
            return _mapper.Map<List<MemberExportDto>>(members);
        }

        public async Task UpdateMemberAsync(MemberUpdateDto memberUpdateDto)
        {
            var normalizedDto = new MemberUpdateDto
            {
                RegistrationSource = memberUpdateDto.RegistrationSource,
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

            var referral = await ValidateSource(normalizedDto.RegistrationSource,member.ReferredByTeacherId,!member.ReferralRecordedAt.HasValue);
            if(normalizedDto.RegistrationSource != "unknown"){
                if(!member.ReferralRecordedAt.HasValue || referral != member.ReferredByTeacherId)member.ReferralRecordedAt=DateTime.UtcNow;
                member.ReferredByTeacherId=referral;
            }
            member.Name = normalizedDto.Name;
            member.LastName = normalizedDto.LastName;
            member.PhoneNumber = normalizedDto.PhoneNumber;
            member.Mail = normalizedDto.Mail;
            member.Active = normalizedDto.Active;

            await _memberDal.UpdateAsync(member);
        }

        public async Task<List<MemberListDto>> GetSameNameMembersAsync(
            MemberCreateDto dto)
        {
            var normalized = await PrepareCreateDtoAsync(dto);
            var members = await _memberDal.GetSameNameMembersAsync(normalized.Name, normalized.LastName);

            return _mapper.Map<List<MemberListDto>>(members);
        }

        private async Task<MemberCreateDto> PrepareCreateDtoAsync(MemberCreateDto dto)
        {
            var normalized = new MemberCreateDto
            {
                RegistrationSource = dto.RegistrationSource,
                Name = dto.Name?.Trim() ?? string.Empty,
                LastName = dto.LastName?.Trim() ?? string.Empty,
                PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim(),
                Mail = string.IsNullOrWhiteSpace(dto.Mail) ? null : dto.Mail.Trim()
            };

            var validation = await _createValidator.ValidateAsync(normalized);

            if (!validation.IsValid)
                throw new ValidationException(validation.Errors);

            await ValidateSource(normalized.RegistrationSource,null,false);
            return normalized;
        }
        public async Task<List<MemberReferralOptionDto>> GetReferralTeachersAsync(int? retainedTeacherId=null)=>
            (await _memberDal.GetReferralTeachersAsync(retainedTeacherId)).Select(t=>new MemberReferralOptionDto{Id=t.Id,Name=t.User.Name+" "+t.User.LastName,Active=t.Active && t.User.Active && t.User.UserRoleId==2}).ToList();
        private async Task<int?> ValidateSource(string? source,int? retainedTeacherId,bool allowUnknown){
            if(source=="club" || allowUnknown && source=="unknown")return null;
            if(int.TryParse(source,out var id) && id>0 && await _memberDal.IsValidReferralTeacherAsync(id,retainedTeacherId))return id;
            throw new ValidationException(new[]{new FluentValidation.Results.ValidationFailure("RegistrationSource","Üyeyi yönlendiren aktif eğitmeni veya kurum kaydını seçiniz.")});
        }
    }
}


