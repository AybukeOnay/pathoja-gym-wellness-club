using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using DataAccessLayer.Repositories;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Concrete.EntityFramework
{
    public class EfTeacherRepository : GenericRepository<Teacher>, ITeacherDal
    {
        public EfTeacherRepository(AppDbContext context) : base(context) { }

        public async Task AddTeacherWithRelationsAsync(User user, Teacher teacher, List<int> categoryIds, List<int> branchIds)
        {
            if(await _context.Category.AnyAsync(c=>categoryIds.Contains(c.Id)&&c.SubCategories.Any()))throw new InvalidOperationException("Ana kategoriye eğitmen atanamaz.");
            var categoryBranches = await _context.CategoryBranch.AsNoTracking()
                .Where(relation =>
                    relation.Active &&
                    categoryIds.Contains(relation.CategoryId) &&
                    branchIds.Contains(relation.BranchId))
                .ToListAsync();

            teacher.User = user;

            teacher.CategoryTeachers = categoryIds
                .Distinct()
                .Select(id => new CategoryTeacher
                {
                    CategoryId = id,
                    Active = true
                })
                .ToList();

            teacher.TeacherBranches = branchIds
                .Distinct()
                .Select(id => new TeacherBranch
                {
                    BranchId = id,
                    Active = true
                })
                .ToList();

            teacher.TeacherCategoryBranches = categoryBranches
                .Select(relation => new TeacherCategoryBranch
                {
                    CategoryBranchId = relation.Id,
                    Active = true
                })
                .ToList();

            await _context.Teacher.AddAsync(teacher);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateTeacherRelationsAsync(Teacher teacher,List<int> categoryIds,List<int> branchIds){
            await using var tx=await _context.Database.BeginTransactionAsync();await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Teacher\" WHERE \"Id\"={teacher.Id} FOR UPDATE");
            if(categoryIds.Count==0||await _context.Category.CountAsync(c=>categoryIds.Contains(c.Id)&&c.Active&&!c.SubCategories.Any())!=categoryIds.Distinct().Count())throw new InvalidOperationException("Aktif alt branş seçiniz.");
            foreach(var row in teacher.CategoryTeachers)row.Active=categoryIds.Contains(row.CategoryId);foreach(var id in categoryIds.Where(id=>!teacher.CategoryTeachers.Any(r=>r.CategoryId==id)))teacher.CategoryTeachers.Add(new(){TeacherId=teacher.Id,CategoryId=id,Active=true});
            foreach(var row in teacher.TeacherBranches)row.Active=branchIds.Contains(row.BranchId);foreach(var id in branchIds.Where(id=>!teacher.TeacherBranches.Any(r=>r.BranchId==id)))teacher.TeacherBranches.Add(new(){TeacherId=teacher.Id,BranchId=id,Active=true});
            var desired=await _context.CategoryBranch.Where(a=>a.Active&&a.Branch.Active&&a.Category.Active&&!a.Category.SubCategories.Any()&&branchIds.Contains(a.BranchId)&&categoryIds.Contains(a.CategoryId)).Select(a=>a.Id).ToListAsync();var existing=await _context.TeacherCategoryBranch.Where(r=>r.TeacherId==teacher.Id).ToListAsync();foreach(var row in existing)row.Active=desired.Contains(row.CategoryBranchId);foreach(var id in desired.Where(id=>!existing.Any(r=>r.CategoryBranchId==id)))_context.TeacherCategoryBranch.Add(new(){TeacherId=teacher.Id,CategoryBranchId=id,Active=true});await _context.SaveChangesAsync();await tx.CommitAsync();}

        public async Task<Teacher> GetTeacherWithRelationsAsync(int id)
        {
            return await _context.Teacher
                .Include(t => t.User)
                .Include(t => t.CategoryTeachers)
                    .ThenInclude(ct => ct.Category)
                        .ThenInclude(cl => cl.Category_L)
                .Include(t => t.TeacherBranches)
                    .ThenInclude(tb => tb.Branch)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<List<Teacher>> GetTeachersWithUserBranchAndSkillsAsync(Expression<Func<Teacher, bool>> filter)
        {
            return await _context.Teacher
                .Include(t => t.User)
                .Include(t => t.TeacherBranches)
                    .ThenInclude(tb => tb.Branch)
                .Include(t => t.TeacherSkills)
                    .ThenInclude(ts => ts.Skill)
                        .ThenInclude(s => s.Skill_L)
                .Where(filter)
                .ToListAsync();
        }

        public async Task<(List<Teacher> Items, int TotalCount, int PageNumber)> GetAdminTeachersPageAsync(string? search, bool? active, int page, int pageSize)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _context.Teacher.AsNoTracking().AsQueryable();
            
            if (active.HasValue)
            {
                query = query.Where(teacher => teacher.Active == active.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var escaped = search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
                var pattern = $"%{escaped}%";
                query = query.Where(teacher => EF.Functions.ILike(teacher.User.Name + " " + teacher.User.LastName, pattern, "\\"));
            }

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var items = await query
                .OrderBy(teacher => teacher.User.Name)
                .ThenBy(teacher => teacher.User.LastName)
                .ThenBy(teacher => teacher.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(teacher => teacher.User)
                .Include(teacher => teacher.TeacherBranches)
                    .ThenInclude(relation => relation.Branch)
                .Include(teacher => teacher.CategoryTeachers)
                    .ThenInclude(relation => relation.Category)
                        .ThenInclude(category => category.Category_L)
                            .ThenInclude(localized => localized.Language)
                .AsSplitQuery()
                .ToListAsync();

            return (items, totalCount, page);
        }

        public async Task<bool> SetActiveAsync(int id, bool active)
        {
            var affectedRows = await _context.Teacher
                .Where(teacher => teacher.Id == id)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(teacher => teacher.Active, active));

            return affectedRows > 0;
        }

        public async Task<int?> GetActiveTeacherIdByUserIdAsync(int userId)
        {
            return await _context.Teacher
                .AsNoTracking()
                .Where(teacher =>
                    teacher.UserId == userId &&
                    teacher.Active &&
                    teacher.User.Active &&
                    teacher.User.UserRoleId == 2)
                .Select(teacher => (int?)teacher.Id)
                .FirstOrDefaultAsync();
        }
    }
}
