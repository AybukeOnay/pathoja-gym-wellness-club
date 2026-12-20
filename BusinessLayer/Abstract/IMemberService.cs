using BusinessLayer.DTOs.Member.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Abstract
{
    public interface IMemberService
    {
        Task<List<MemberListDto>> GetMemberListAsync();
        Task<MemberListPageDto> GetMemberListAsync(string? search = null, bool? active = null, int page = 1);
        Task<int> CreateMemberAsync(MemberCreateDto memberCreateDto);
        Task DeactivateMemberAsync(int id);
        Task UpdateMemberAsync(MemberUpdateDto memberUpdateDto);
        Task<MemberUpdateDto?> GetMemberForUpdateAsync(int id);
        Task<List<MemberExportDto>> GetMembersForExportAsync(string? search,bool? active);
        Task<List<MemberListDto>> GetSameNameMembersAsync(MemberCreateDto dto);
        Task<List<MemberReferralOptionDto>> GetReferralTeachersAsync(int? retainedTeacherId=null);
    }
}
