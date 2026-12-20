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
        Task<(List<Member> items, int totalCount, int pageNumber)> GetPageAsync(string? search, bool? active, int pageNumber, int pageSize);
        Task<List<Member>> GetMembersForExportAsync(string? search,bool? active);
        Task<List<MemberPackage>> GetPackageBalancesAsync(List<int> memberIds);
        Task<List<Member>> GetSameNameMembersAsync(string name, string lastName);
        Task<List<Teacher>> GetReferralTeachersAsync(int? retainedTeacherId);
        Task<bool> IsValidReferralTeacherAsync(int teacherId,int? retainedTeacherId);
    }
}
