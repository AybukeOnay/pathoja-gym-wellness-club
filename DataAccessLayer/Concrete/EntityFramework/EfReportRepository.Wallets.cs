using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
namespace DataAccessLayer.Concrete.EntityFramework;
public partial class EfReportRepository
{
    public Task<List<MemberPackage>> GetMemberWalletsAsync(int memberId)=>_db.MemberPackage.AsNoTracking().Where(p=>p.MemberId==memberId && p.State==0 && p.TotalLessonCount>p.UsedLessonCount)
        .Include(p=>p.MemberPackageGroup).Include(p=>p.Movements.OrderByDescending(m=>m.Revision).Take(1)).OrderBy(p=>p.MemberPackageGroup.ProductName).ThenBy(p=>p.Id).AsSplitQuery().ToListAsync();
}
