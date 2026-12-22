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
    public partial class EfMemberRepository : GenericRepository<Member>, IMemberDal
    {
        public EfMemberRepository(AppDbContext context) : base(context)
        {
        }

        private async Task<IQueryable<Member>> BuildFilteredQuery(string? search,bool? active,DataAccessLayer.Models.MemberListFilter? filter=null)
        {
            var query = _context.Member.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var escaped = search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
                var pattern = "%" + escaped + "%";
                query = query.Where(m => EF.Functions.ILike(m.Name + " " + m.LastName, pattern, "\\"));
            }

            if (active.HasValue)
                query = query.Where(m => m.Active == active.Value);

            filter??=new();
            var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
            var packages=_context.MemberPackage.AsNoTracking().Where(p=>p.State==0&&p.UsedLessonCount<p.TotalLessonCount&&p.StartDate<=today&&(!p.EndDate.HasValue||p.EndDate>=today)&&p.MemberPackageGroup.Product.Active&&p.MemberPackageGroup.Product.Category.Active&&p.MemberPackageGroup.Branch.Active);
            if(filter.BranchId.HasValue)packages=packages.Where(p=>p.MemberPackageGroup.BranchId==filter.BranchId);
            if(filter.CategoryId.HasValue){var tree=await _context.Category.AsNoTracking().Select(c=>new{c.Id,c.ParentCategoryId}).ToListAsync();var ids=new HashSet<int>{filter.CategoryId.Value};bool changed;do{changed=false;foreach(var c in tree)if(c.ParentCategoryId.HasValue&&ids.Contains(c.ParentCategoryId.Value))changed|=ids.Add(c.Id);}while(changed);packages=packages.Where(p=>ids.Contains(p.MemberPackageGroup.Product.CategoryId));}
            if(filter.PackageState=="none")query=query.Where(m=>!packages.Any(p=>p.MemberId==m.Id));
            else if(filter.PackageState=="low")query=query.Where(m=>packages.Any(p=>p.MemberId==m.Id&&p.TotalLessonCount-p.UsedLessonCount<=2));
            else if(filter.PackageState=="active"||filter.BranchId.HasValue||filter.CategoryId.HasValue)query=query.Where(m=>packages.Any(p=>p.MemberId==m.Id));
            return query;
        }

        public async Task<(List<Member> items, int totalCount, int pageNumber)> GetPageAsync(string? search, bool? active, int pageNumber, int pageSize,DataAccessLayer.Models.MemberListFilter? filter=null)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = await BuildFilteredQuery(search, active,filter);
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            pageNumber = Math.Clamp(pageNumber, 1, totalPages);
            var items = await query
                .OrderBy(m => m.Name)
                .ThenBy(m => m.LastName)
                .ThenBy(m => m.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount, pageNumber);

        }

        public async Task<List<Member>> GetMembersForExportAsync(string? search,bool? active,DataAccessLayer.Models.MemberListFilter? filter=null)
        {
            return await (await BuildFilteredQuery(search, active,filter))
                .OrderBy(m => m.Name)
                .ThenBy(m => m.LastName)
                .ThenBy(m => m.Id)
                .ToListAsync();
        }

        public async Task<(List<DataAccessLayer.Models.MemberFilterOption> Categories,List<DataAccessLayer.Models.MemberFilterOption> Branches)> GetMemberFilterOptionsAsync()=> (
            await _context.Category.AsNoTracking().Where(c=>c.Active).Select(c=>new DataAccessLayer.Models.MemberFilterOption(c.Id,c.Category_L.Where(l=>l.Language.Code=="TR").Select(l=>l.Name).FirstOrDefault()??"Kategori")).ToListAsync(),
            await _context.Branch.AsNoTracking().Where(b=>b.Active).OrderBy(b=>b.Name).Select(b=>new DataAccessLayer.Models.MemberFilterOption(b.Id,b.Name)).ToListAsync());
        public async Task<List<MemberPackage>> GetPackageBalancesAsync(List<int> memberIds)
        {
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
            return await _context.MemberPackage.AsNoTracking()
                .Where(package => package.State==0 && memberIds.Contains(package.MemberId) && package.TotalLessonCount > package.UsedLessonCount &&
                    package.StartDate <= today && (!package.EndDate.HasValue || package.EndDate.Value >= today) &&
                    package.MemberPackageGroup.Product.Active && package.MemberPackageGroup.Product.Category.Active && package.MemberPackageGroup.Branch.Active)
                .Include(package => package.MemberPackageGroup).Include(p=>p.Movements.OrderByDescending(m=>m.Revision).Take(1))
                .OrderByDescending(package => package.StartDate).ThenByDescending(package => package.Id)
                .ToListAsync();
        }

        public async Task<List<Member>> GetSameNameMembersAsync(string name, string lastName)
        {
            static string Escape(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
       
            var namePattern = Escape(name.Trim());
            var lastNamePattern = Escape(lastName.Trim());
            
            return await _context.Member
                .AsNoTracking()
                .Where(member =>
                    EF.Functions.ILike(
                        member.Name.Trim(),
                        namePattern,
                        "\\") &&
                    EF.Functions.ILike(
                        member.LastName.Trim(),
                        lastNamePattern,
                        "\\"))
                .OrderByDescending(member => member.Active)
                .ThenBy(member => member.Id)
                .Take(10)
                .ToListAsync();
        }
    }
}

