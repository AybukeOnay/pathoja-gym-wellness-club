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
    public class EfMemberRepository : GenericRepository<Member>, IMemberDal
    {
        public EfMemberRepository(AppDbContext context) : base(context)
        {
        }

        private IQueryable<Member> BuildFilteredQuery(string? search,bool? active)
        {
            var query = _context.Member.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var escaped = search.Trim()
                    .Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_");

                var pattern = "%" + escaped + "%";

                query = query.Where(m =>
                    EF.Functions.ILike(
                        m.Name + " " + m.LastName,
                        pattern,
                        "\\"));
            }

            if (active.HasValue)
                query = query.Where(m => m.Active == active.Value);

            return query;
        }

        public async Task<(List<Member> items, int totalCount, int pageNumber)> GetPageAsync(string? search, bool? active, int pageNumber, int pageSize)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = BuildFilteredQuery(search, active);

            var totalCount = await query.CountAsync();

            var totalPages = Math.Max(
                1,
                (int)Math.Ceiling(totalCount / (double)pageSize));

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

        public async Task<List<Member>> GetMembersForExportAsync(string? search,bool? active)
        {
            return await BuildFilteredQuery(search, active)
                .OrderBy(m => m.Name)
                .ThenBy(m => m.LastName)
                .ThenBy(m => m.Id)
                .ToListAsync();
        }
    }
}
