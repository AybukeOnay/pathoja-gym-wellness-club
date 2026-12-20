using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Concrete.EntityFramework;

public class EfLowLessonRepository : ILowLessonDal
{
    private readonly AppDbContext _db;
    public EfLowLessonRepository(AppDbContext db) => _db = db;
    private IQueryable<MemberPackage> Packages(int? branchId, int threshold)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
        return _db.MemberPackage.AsNoTracking().Where(p => p.Member.Active && p.MemberPackageGroup.Product.Active && p.MemberPackageGroup.Product.Category.Active && p.MemberPackageGroup.Branch.Active &&
            (!branchId.HasValue || p.MemberPackageGroup.BranchId == branchId.Value) && p.StartDate <= today && (!p.EndDate.HasValue || p.EndDate.Value >= today) &&
            p.TotalLessonCount - p.UsedLessonCount >= 0 && p.TotalLessonCount - p.UsedLessonCount <= threshold);
    }
    private IQueryable<Member> Members(int? branchId, int threshold, string? search)
    {
        var packages = Packages(branchId, threshold);
        var members = _db.Member.AsNoTracking().Where(m => packages.Any(p => p.MemberId == m.Id));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = "%" + search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            members = members.Where(m => EF.Functions.ILike(m.Name + " " + m.LastName, pattern, "\\"));
        }
        return members.OrderBy(m => m.Name).ThenBy(m => m.Id);
    }
    public async Task<(List<Member> Members, List<MemberPackage> Packages, List<LowLessonNotification> Recent, int Count, int Page)> GetPageAsync(int? branchId, int threshold, string? search, int page)
    {
        var query = Members(branchId, threshold, search); var count = await query.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(count / 10d)));
        var members = await query.Skip((page - 1) * 10).Take(10).ToListAsync(); var ids = members.Select(m => m.Id).ToArray();
        var packages = await Packages(branchId, threshold).Where(p => ids.Contains(p.MemberId)).Include(p => p.MemberPackageGroup).ToListAsync();
        var recentIds = _db.LowLessonNotification.Where(n => ids.Contains(n.MemberId)).GroupBy(n => n.MemberId).Select(g => g.Max(n => n.Id));
        var recent = await _db.LowLessonNotification.AsNoTracking().Where(n => recentIds.Contains(n.Id)).ToListAsync();
        return (members, packages, recent, count, page);
    }
    public async Task<(List<Member> Members, List<MemberPackage> Packages)> GetRecipientsAsync(int? branchId, int threshold, string? search, List<int> ids, bool all)
    {
        var query = Members(branchId, threshold, search); if (!all) query = query.Where(m => ids.Contains(m.Id));
        var members = await query.Take(201).ToListAsync();
        if (members.Count > 200) throw new InvalidOperationException("Bir gönderimde en fazla 200 üye seçilebilir. Şube veya isim filtresini daraltınız.");
        var selected = members.Select(m => m.Id).ToArray();
        return (members, await Packages(branchId, threshold).Where(p => selected.Contains(p.MemberId)).Include(p => p.MemberPackageGroup).ToListAsync());
    }
    public async Task<int> QueueAsync(Guid batchId, string hash, List<LowLessonNotification> messages, int actor)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(); var key = BitConverter.ToInt64(batchId.ToByteArray(), 0);
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})");
        if (!await _db.User.AnyAsync(u => u.Id == actor && u.Active && u.UserRoleId == 1)) throw new InvalidOperationException("Yönetici yetkiniz geçerli değil.");
        var previous = await _db.LowLessonNotification.Where(n => n.BatchId == batchId).ToListAsync();
        if (previous.Count > 0)
        {
            if (previous.Any(n => n.BatchHash != hash || n.CreatedByUserId != actor)) throw new InvalidOperationException("Bu gönderim kimliği farklı bir istek için kullanılmış.");
            return previous.Count;
        }
        _db.LowLessonNotification.AddRange(messages); await _db.SaveChangesAsync(); await tx.CommitAsync(); return messages.Count;
    }
    public async Task<LowLessonNotification?> ClaimAsync(CancellationToken cancellationToken)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-10);
        await _db.LowLessonNotification.Where(n => n.Status == LessonNotificationStatus.Processing && n.StartedAt < cutoff)
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.Status, LessonNotificationStatus.Unknown).SetProperty(n => n.Result, "Gönderim sonucu kesinleştirilemedi; otomatik tekrar yapılmadı."), cancellationToken);
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        var message = await _db.LowLessonNotification.FromSqlRaw("SELECT * FROM \"LowLessonNotification\" WHERE \"Status\" = 0 ORDER BY \"Id\" FOR UPDATE SKIP LOCKED LIMIT 1").SingleOrDefaultAsync(cancellationToken);
        if (message == null) return null;
        message.Status = LessonNotificationStatus.Processing; message.StartedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken); await tx.CommitAsync(cancellationToken); return message;
    }
    public async Task FinishAsync(int id, LessonNotificationStatus status, string result, CancellationToken cancellationToken)
    {
        var sent = status == LessonNotificationStatus.Sent ? DateTime.UtcNow : (DateTime?)null;
        await _db.LowLessonNotification.Where(n => n.Id == id && n.Status == LessonNotificationStatus.Processing).ExecuteUpdateAsync(set => set
            .SetProperty(n => n.Status, status).SetProperty(n => n.SentAt, sent).SetProperty(n => n.Result, result), cancellationToken);
    }
    public async Task<string> CurrentStateHashAsync(int memberId, int? branchId, int threshold) => LowLessonState.Hash(await Packages(branchId, threshold).Where(p => p.MemberId == memberId).ToListAsync());
}
