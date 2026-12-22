using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public interface IMemberDal : IGenericDal<Member>
    {
        Task<(List<Member> items, int totalCount, int pageNumber)> GetPageAsync(string? search, bool? active, int pageNumber, int pageSize,DataAccessLayer.Models.MemberListFilter? filter=null);
        Task<List<Member>> GetMembersForExportAsync(string? search,bool? active,DataAccessLayer.Models.MemberListFilter? filter=null);
        Task<(List<DataAccessLayer.Models.MemberFilterOption> Categories,List<DataAccessLayer.Models.MemberFilterOption> Branches)> GetMemberFilterOptionsAsync();
        Task<List<MemberPackage>> GetPackageBalancesAsync(List<int> memberIds);
        Task<List<Member>> GetSameNameMembersAsync(string name, string lastName);
        Task<List<Teacher>> GetReferralTeachersAsync(int? retainedTeacherId);
        Task<bool> IsValidReferralTeacherAsync(int teacherId,int? retainedTeacherId);
    }
}
