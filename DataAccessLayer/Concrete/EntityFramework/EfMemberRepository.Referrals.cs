using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
namespace DataAccessLayer.Concrete.EntityFramework;
public partial class EfMemberRepository
{
    public Task<List<Teacher>> GetReferralTeachersAsync(int? retainedTeacherId)=>_context.Teacher.AsNoTracking().Where(t=>t.Id==retainedTeacherId || t.Active && t.User.Active && t.User.UserRoleId==2).Include(t=>t.User).OrderBy(t=>t.User.Name).ThenBy(t=>t.Id).ToListAsync();
    public Task<bool> IsValidReferralTeacherAsync(int teacherId,int? retainedTeacherId)=>_context.Teacher.AnyAsync(t=>t.Id==teacherId && (t.Id==retainedTeacherId || t.Active && t.User.Active && t.User.UserRoleId==2));
}
