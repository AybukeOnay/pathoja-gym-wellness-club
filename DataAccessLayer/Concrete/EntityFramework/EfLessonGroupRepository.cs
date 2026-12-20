using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Concrete.EntityFramework;

public class EfLessonGroupRepository : ILessonGroupDal
{
    private readonly AppDbContext _context;
    public EfLessonGroupRepository(AppDbContext context) => _context = context;
    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));

    private IQueryable<LessonGroup> Groups() => _context.LessonGroup.AsNoTracking()
        .Include(x => x.Branch)
        .Include(x => x.Product).ThenInclude(x => x.Product_L).ThenInclude(x => x.Language)
        .Include(x => x.Category).ThenInclude(x => x.Category_L).ThenInclude(x => x.Language)
        .Include(x => x.Members).ThenInclude(x => x.MemberPackage).ThenInclude(x => x.Member)
        .Include(x => x.Members).ThenInclude(x => x.MemberPackage).ThenInclude(x => x.MemberPackageGroup)
        .AsSplitQuery();

    public async Task<(List<LessonGroup> Items, List<MemberPackage> Unmatched, int TotalCount, int Page)> GetPageAsync(int branchId, string? search, int page, bool? active = null)
    {
        await using var tx=await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        // Closed groups remain available in the history filter. The working list shows current matches and unmatched purchases.
        var groups = Groups().Where(g=>g.BranchId==branchId && (active==false ? !g.Active && g.HasLessonHistory : g.Active));
        var unmatched = Available(branchId,0).Where(p=>!_context.LessonGroupMember.Any(m=>m.MemberPackageId==p.Id && m.Active && m.LessonGroup.Active));
        if(active.HasValue)unmatched=unmatched.Where(p=>false);
        if(active==true)groups=groups.Where(g=>g.Members.Count(m=>m.Active)==g.ParticipantCount);
        if(!string.IsNullOrWhiteSpace(search)){
            var pattern="%"+Escape(search)+"%";
            groups=groups.Where(g=>EF.Functions.ILike(g.Name,pattern,"\\") || g.Members.Any(m=>EF.Functions.ILike(m.MemberPackage.Member.Name+" "+m.MemberPackage.Member.LastName,pattern,"\\")));
            unmatched=unmatched.Where(p=>EF.Functions.ILike(p.Member.Name+" "+p.Member.LastName,pattern,"\\") || EF.Functions.ILike(p.MemberPackageGroup.ProductName,pattern,"\\"));
        }
        var keys=groups.Select(g=>new {Id=g.Id,IsPackage=false,Name=g.Name}).Concat(unmatched.Select(p=>new {Id=p.Id,IsPackage=true,Name=p.MemberPackageGroup.ProductName}));
        var count=await keys.CountAsync();page=Math.Clamp(page,1,Math.Max(1,(int)Math.Ceiling(count/10d)));
        var selected=await keys.OrderBy(k=>k.Name).ThenBy(k=>k.IsPackage).ThenBy(k=>k.Id).Skip((page-1)*10).Take(10).ToListAsync();
        var groupIds=selected.Where(k=>!k.IsPackage).Select(k=>k.Id).ToList();var packageIds=selected.Where(k=>k.IsPackage).Select(k=>k.Id).ToList();
        var items=await Groups().Where(g=>groupIds.Contains(g.Id)).ToListAsync();
        var packages=await _context.MemberPackage.AsNoTracking().Where(p=>packageIds.Contains(p.Id)).Include(p=>p.Member).Include(p=>p.MemberPackageGroup).ToListAsync();
        await tx.CommitAsync();return(items,packages,count,page);
    }
    public Task<LessonGroup?> GetForEditAsync(int id) => Groups().FirstOrDefaultAsync(x => x.Id == id && x.Active);

    private IQueryable<MemberPackage> Available(int branchId, int groupId)
    {
        var today = Today;
        return _context.MemberPackage.AsNoTracking().Where(p =>
            p.Member.Active && p.MemberPackageGroup.BranchId == branchId && p.MemberPackageGroup.Branch.Active &&
            p.MemberPackageGroup.ParticipantCount > 1 && p.TotalLessonCount > p.UsedLessonCount &&
            (!p.EndDate.HasValue || p.EndDate.Value >= today) &&
            p.MemberPackageGroup.Product.Category.Active &&
            _context.CategoryBranch.Any(cb => cb.Active && cb.BranchId == branchId && cb.CategoryId == p.MemberPackageGroup.Product.CategoryId) &&
            !_context.LessonGroupMember.Any(m => m.MemberPackageId == p.Id && m.Active && m.LessonGroup.Active && m.LessonGroupId != groupId && (m.LessonGroup.HasLessonHistory || m.LessonGroup.Members.Count(other => other.Active) >= m.LessonGroup.ParticipantCount)));
    }
    public async Task<List<MemberPackage>> SearchPackagesAsync(int branchId, int? anchorId, int groupId, string? term, int page)
    {
        if(groupId>0 && !await _context.LessonGroup.AnyAsync(g=>g.Id==groupId && g.BranchId==branchId && g.Active && !g.HasLessonHistory))return new();
        var query = Available(branchId, groupId);
        if (anchorId.HasValue)
        {
            var anchor = await query.Include(p => p.MemberPackageGroup).FirstOrDefaultAsync(p => p.Id == anchorId.Value);
            if (anchor == null) return new();
            var sale = anchor.MemberPackageGroup;
            query = query.Where(p => p.MemberPackageGroup.ProductId == sale.ProductId &&
                p.MemberPackageGroup.ParticipantCount == sale.ParticipantCount &&
                p.MemberPackageGroup.LessonDurationMinutes == sale.LessonDurationMinutes &&
                p.MemberPackageGroup.IsCancellable == sale.IsCancellable &&
                p.MemberId != anchor.MemberId);
        }
        if (!string.IsNullOrWhiteSpace(term))
        {
            var pattern = "%" + Escape(term.Trim()) + "%";
            query = query.Where(p => EF.Functions.ILike(p.Member.Name + " " + p.Member.LastName, pattern, "\\") ||
                EF.Functions.ILike(p.MemberPackageGroup.ProductName, pattern, "\\"));
        }
        return await query.Include(p => p.Member).Include(p => p.MemberPackageGroup)
            .OrderBy(p => p.Member.Name).ThenBy(p => p.Member.LastName).ThenBy(p => p.Id)
            .Skip((Math.Clamp(page, 1, 10000) - 1) * 20).Take(21).ToListAsync();
    }
    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    public async Task<LessonGroupSaveResult> SaveAsync(int id, int revision, int branchId, string? name, List<int> packageIds, int actorId)
    {
        if (packageIds.Count == 0 || packageIds.Count > 100 || packageIds.Distinct().Count() != packageIds.Count)
            return LessonGroupSaveResult.InvalidSelection;
        await using var tx = await _context.Database.BeginTransactionAsync();
        // Serialize group assignment changes in this branch; the unique index also protects each purchased package.
        await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Branch\" WHERE \"Id\" = {branchId} FOR UPDATE");
        if (!await _context.User.AnyAsync(u => u.Id == actorId && u.Active && u.UserRoleId == 1))
            return LessonGroupSaveResult.InvalidSelection;
        var lockedGroups=await _context.LessonGroup.Where(g=>g.BranchId==branchId && (g.Id==id || g.Members.Any(m=>m.Active && packageIds.Contains(m.MemberPackageId)))).Select(g=>g.Id).ToArrayAsync();
        if(await _context.LessonGroup.AnyAsync(g=>lockedGroups.Contains(g.Id)&&g.HasLessonHistory))return LessonGroupSaveResult.HasLessonHistory;
        if(lockedGroups.Length>0)await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"LessonGroup\" WHERE \"Id\"=ANY({lockedGroups}) ORDER BY \"Id\" FOR UPDATE");
        var usedGroups=await _context.LessonGroup.Where(g=>lockedGroups.Contains(g.Id) && g.HasLessonHistory).Select(g=>g.Id).ToListAsync();
        if(usedGroups.Count>0)return LessonGroupSaveResult.HasLessonHistory;
        var group = id == 0 ? null : await _context.LessonGroup.Include(x => x.Members).FirstOrDefaultAsync(x => x.Id == id && x.Active);
        if (id != 0 && group == null) return LessonGroupSaveResult.NotFound;
        if (group != null && (group.Revision != revision || group.BranchId != branchId)) return LessonGroupSaveResult.Changed;
        if (await _context.LessonGroupMember.AnyAsync(x => packageIds.Contains(x.MemberPackageId) && x.Active && x.LessonGroup.Active && x.LessonGroupId != id && (x.LessonGroup.HasLessonHistory || x.LessonGroup.Members.Count(other => other.Active) >= x.LessonGroup.ParticipantCount)))
            return LessonGroupSaveResult.AlreadyGrouped;
        var packages = await Available(branchId, id).Where(p => packageIds.Contains(p.Id))
            .Include(p => p.MemberPackageGroup).Include(p => p.Member).ToListAsync();
        if (packages.Count != packageIds.Count || packages.Select(p => p.MemberId).Distinct().Count() != packages.Count)
            return LessonGroupSaveResult.InvalidSelection;
        var first = packages.First(p => p.Id == packageIds[0]);
        var sale = first.MemberPackageGroup;
        if (packages.Count > sale.ParticipantCount || packages.Any(p =>
            p.MemberPackageGroup.ProductId != sale.ProductId ||
            p.MemberPackageGroup.ParticipantCount != sale.ParticipantCount ||
            p.MemberPackageGroup.LessonDurationMinutes != sale.LessonDurationMinutes ||
            p.MemberPackageGroup.IsCancellable != sale.IsCancellable)) return LessonGroupSaveResult.InvalidSelection;
        if (group != null && (group.ProductId != sale.ProductId || group.ParticipantCount != sale.ParticipantCount ||
            group.LessonDurationMinutes != sale.LessonDurationMinutes || group.IsCancellable != sale.IsCancellable))
            return LessonGroupSaveResult.InvalidSelection;
        var categoryId = await _context.Product.Where(x => x.Id == sale.ProductId).Select(x => x.CategoryId).SingleAsync();
        var now = DateTime.UtcNow;
        // Incomplete groups can be combined. Full groups cannot be used as a source.
        var sourceGroups = await _context.LessonGroup.Include(x => x.Members)
            .Where(x => x.Active && x.Id != id && x.Members.Any(m => m.Active && packageIds.Contains(m.MemberPackageId))).ToListAsync();
        foreach (var source in sourceGroups)
        {
            if (source.Members.Count(m => m.Active) >= source.ParticipantCount) return LessonGroupSaveResult.AlreadyGrouped;
            foreach (var member in source.Members.Where(m => m.Active && packageIds.Contains(m.MemberPackageId)))
            { member.Active = false; member.LeftAt = now; }
            if (!source.Members.Any(m => m.Active)) source.Active = false;
            source.Revision++; source.UpdatedAt = now;
        }
        // Release unique active membership keys before adding destination memberships.
        if (sourceGroups.Count > 0) await _context.SaveChangesAsync();
        if (group == null)
        {
            group = new LessonGroup { BranchId = branchId, ProductId = sale.ProductId, CategoryId = categoryId,
                ParticipantCount = sale.ParticipantCount, LessonDurationMinutes = sale.LessonDurationMinutes,
                IsCancellable = sale.IsCancellable, CreatedAt = now, CreatedByUserId = actorId };
            _context.LessonGroup.Add(group);
        }
        group.Name = string.IsNullOrWhiteSpace(name) ? $"{sale.ProductName} · {first.Member.Name}" : name;
        if (group.Name.Length > 100) group.Name = group.Name[..100];
        group.Revision++; group.UpdatedAt = now;
        foreach (var old in group.Members.Where(x => x.Active && !packageIds.Contains(x.MemberPackageId)))
        { old.Active = false; old.LeftAt = now; }
        foreach (var packageId in packageIds.Where(pid => !group.Members.Any(x => x.Active && x.MemberPackageId == pid)))
            group.Members.Add(new LessonGroupMember { MemberPackageId = packageId, JoinedAt = now });
        await _context.SaveChangesAsync(); await tx.CommitAsync();
        return LessonGroupSaveResult.Saved;
    }
    public async Task<LessonGroupSaveResult> DeactivateAsync(int id, int revision, int actorId)
    {
        var branchId = await _context.LessonGroup.Where(x => x.Id == id).Select(x => (int?)x.BranchId).FirstOrDefaultAsync();
        if (!branchId.HasValue) return LessonGroupSaveResult.NotFound;
        await using var tx = await _context.Database.BeginTransactionAsync();
        await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Branch\" WHERE \"Id\" = {branchId.Value} FOR UPDATE");
        if (!await _context.User.AnyAsync(u => u.Id == actorId && u.Active && u.UserRoleId == 1)) return LessonGroupSaveResult.InvalidSelection;
        await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"LessonGroup\" WHERE \"Id\"={id} FOR UPDATE");
        var group = await _context.LessonGroup.Include(x => x.Members).SingleAsync(x => x.Id == id);
        if (!group.Active) return LessonGroupSaveResult.NotFound;
        if (group.Revision != revision) return LessonGroupSaveResult.Changed;
        group.Active = false; group.Revision++; group.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        foreach (var member in group.Members.Where(x => x.Active)) { member.Active = false; member.LeftAt = group.UpdatedAt; }
        await _context.SaveChangesAsync(); await tx.CommitAsync();
        return LessonGroupSaveResult.Saved;
    }
}

