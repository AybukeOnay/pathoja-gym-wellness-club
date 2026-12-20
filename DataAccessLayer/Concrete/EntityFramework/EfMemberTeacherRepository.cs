using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using DataAccessLayer.Repositories;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Concrete.EntityFramework
{
    public class EfMemberTeacherRepository : GenericRepository<MemberTeacher>, IMemberTeacherDal
    {
        public EfMemberTeacherRepository(AppDbContext context) : base(context){}

        public async Task<Member?> GetMemberForAssignmentAsync(int memberId)
        {
            return await _context.Member.AsNoTracking().Include(member => member.MemberTeachers).FirstOrDefaultAsync(member => member.Id == memberId);
        }

        public async Task<List<Teacher>> GetTeacherOptionsAsync(List<int> currentIds)
        {
            return await _context.Teacher
                .AsNoTracking()
                .Where(teacher =>
                    (teacher.Active &&
                     teacher.User.Active &&
                     teacher.User.UserRoleId == 2) ||
                    currentIds.Contains(teacher.Id))
                .Include(teacher => teacher.User)
                .OrderBy(teacher => teacher.User.Name)
                .ThenBy(teacher => teacher.User.LastName)
                .ThenBy(teacher => teacher.Id)
                .ToListAsync();
        }

        public async Task<MemberTeacherSaveResult> UpdateAssignmentAsync(int memberId, List<int> teacherIds)
        {
            await using var transaction =await _context.Database.BeginTransactionAsync();
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Member\" WHERE \"Id\" = {memberId} FOR UPDATE");
            var member = await _context.Member.Include(item => item.MemberTeachers).FirstOrDefaultAsync(item => item.Id == memberId);

            if (member == null)
                return MemberTeacherSaveResult.NotFound;

            var wantedIds = teacherIds.Distinct().ToArray();
            var previousIds = member.MemberTeachers.Where(relation => relation.Active).Select(relation => relation.TeacherId).ToArray();
            var validCount = await _context.Teacher.CountAsync(teacher => wantedIds.Contains(teacher.Id) &&
                ((teacher.Active &&
                  teacher.User.Active &&
                  teacher.User.UserRoleId == 2) ||
                 previousIds.Contains(teacher.Id)));

            if (validCount != wantedIds.Length)
                return MemberTeacherSaveResult.InvalidTeacher;

            foreach (var relation in member.MemberTeachers)
                relation.Active = false;

            foreach (var teacherId in wantedIds)
            {
                var relation = member.MemberTeachers.OrderBy(item => item.Id).FirstOrDefault(item => item.TeacherId == teacherId);

                if (relation == null)
                {
                    member.MemberTeachers.Add(new MemberTeacher
                    {
                        MemberId = member.Id,
                        TeacherId = teacherId,
                        Active = true
                    });
                }
                else
                {
                    relation.Active = true;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return MemberTeacherSaveResult.Saved;
        }
    }
}

