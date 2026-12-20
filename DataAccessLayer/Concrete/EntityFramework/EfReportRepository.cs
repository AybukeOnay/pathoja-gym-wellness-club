using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using DataAccessLayer.Models.Reports;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
namespace DataAccessLayer.Concrete.EntityFramework;
public partial class EfReportRepository:IReportDal
{
    private readonly AppDbContext _db;
    public EfReportRepository(AppDbContext db){_db=db;}
    public async Task<MemberActivitySource?> GetMemberActivityAsync(int memberId,DateTime fromUtc,DateTime toUtc)
    {
        var member=await _db.Member.AsNoTracking().Where(m=>m.Id==memberId).Select(m=>m.Name+" "+m.LastName).SingleOrDefaultAsync();if(member==null)return null;
        var rows=await _db.LessonParticipant.AsNoTracking().Where(p=>p.MemberId==memberId && p.LessonSession.StartTime>=fromUtc && p.LessonSession.StartTime<toUtc)
            .OrderByDescending(p=>p.LessonSession.StartTime).ThenByDescending(p=>p.LessonSessionId)
            .Select(p=>new MemberActivityRecord{
                LessonId=p.LessonSessionId,TeacherId=p.LessonSession.TeacherId,TeacherName=p.LessonSession.Teacher.User.Name+" "+p.LessonSession.Teacher.User.LastName,
                CategoryName=p.MemberPackage!=null?p.MemberPackage.MemberPackageGroup.CategoryName:p.LessonSession.CategoryBranch.Category.Category_L.Where(l=>l.Language.Code=="TR").Select(l=>l.Name).FirstOrDefault()??"Branş",
                BranchName=p.MemberPackage!=null?p.MemberPackage.MemberPackageGroup.BranchName:p.LessonSession.CategoryBranch.Branch.Name,
                PackageName=p.MemberPackage!=null?p.MemberPackage.MemberPackageGroup.ProductName:p.LessonSession.PackageSnapshot!=null?p.LessonSession.PackageSnapshot.ProductName:null,
                StartTime=p.LessonSession.StartTime,EndTime=p.LessonSession.EndTime,Status=p.LessonSession.Status,Attended=p.Attended,IsException=p.LessonSession.IsException,
                Charged=_db.MemberPackageMovement.Any(m=>m.LessonSessionId==p.LessonSessionId && m.MemberPackageId==p.MemberPackageId && m.Type==MemberPackageMovementType.LessonDebit && !_db.MemberPackageMovement.Any(r=>r.ReversesMovementId==m.Id))
            }).ToListAsync();return new(){MemberName=member,Lessons=rows};
    }
}
