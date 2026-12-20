using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Concrete.EntityFramework;

public class EfMemberPackageAdjustmentRepository : IMemberPackageAdjustmentDal
{
    private readonly AppDbContext _context;
    public EfMemberPackageAdjustmentRepository(AppDbContext context) => _context = context;
    public Task<MemberPackage?> GetPackageAsync(int id) => _context.MemberPackage.AsNoTracking()
        .Include(x => x.Member).Include(x => x.MemberPackageGroup)
        .Include(x => x.Movements.OrderByDescending(m => m.Revision).Take(1))
        .FirstOrDefaultAsync(x => x.Id == id);
    public async Task<(List<MemberPackageMovement> Items, int Count, int Page)> GetHistoryAsync(int id, int page)
    {
        var query = _context.MemberPackageMovement.AsNoTracking().Where(x => x.MemberPackageId == id);
        var count = await query.CountAsync(); page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(count / 10d)));
        return (await query.OrderByDescending(x => x.Revision).Skip((page - 1) * 10).Take(10).ToListAsync(), count, page);
    }
    public async Task AdjustAsync(int id, int revision, Guid requestId, string hash, MemberPackageMovementType type,
        int? lessons, decimal? amount, int? remainingLessons, decimal? remainingAmount, string reason, int actorId)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        var requestLock = BitConverter.ToInt64(requestId.ToByteArray(), 0);
        await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({requestLock})");
        var actor = await _context.User.AsNoTracking().FirstOrDefaultAsync(x => x.Id == actorId && x.Active && x.UserRoleId == 1);
        if (actor == null) throw new InvalidOperationException("Yönetici yetkiniz geçerli değil.");
        var existing = await _context.MemberPackageMovement.AsNoTracking().FirstOrDefaultAsync(x => x.RequestId == requestId);
        if (existing != null)
        {
            if (existing.MemberPackageId != id || existing.ActorUserId != actorId || existing.RequestHash != hash)
                throw new InvalidOperationException("Bu işlem kimliği başka bir kayıt için kullanılmış. Paneli yeniden açınız.");
            return; // Retrying a successful request cannot grant duplicate rights or charges.
        }
        await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"MemberPackage\" WHERE \"Id\" = {id} FOR UPDATE");
        var package = await _context.MemberPackage.SingleOrDefaultAsync(x => x.Id == id);
        if (package == null) throw new InvalidOperationException("Üye paketi bulunamadı.");
        if(package.State!=0)throw new InvalidOperationException("Pasif veya devredilmiş pakette bu işlem yapılamaz.");
        if (package.Revision != revision) throw new InvalidOperationException("Paket başka bir işlemde değişti. Paneli kapatıp yeniden açınız.");
        var latest = await _context.MemberPackageMovement.AsNoTracking().Where(x => x.MemberPackageId == id).OrderByDescending(x => x.Revision).FirstOrDefaultAsync();
        var movement = MemberPackageLedger.Adjust(package, latest, type, lessons, amount, remainingLessons, remainingAmount,
            requestId, hash, reason, actorId, $"{actor.Name} {actor.LastName}".Trim());
        _context.MemberPackageMovement.Add(movement);
        await _context.SaveChangesAsync(); await tx.CommitAsync();
    }
}

