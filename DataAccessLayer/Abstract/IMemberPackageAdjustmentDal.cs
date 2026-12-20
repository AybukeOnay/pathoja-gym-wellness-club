using EntityLayer.Concrete;

namespace DataAccessLayer.Abstract;

public interface IMemberPackageAdjustmentDal
{
    Task<MemberPackage?> GetPackageAsync(int id);
    Task<(List<MemberPackageMovement> Items, int Count, int Page)> GetHistoryAsync(int id, int page);
    Task AdjustAsync(int id, int revision, Guid requestId, string hash, MemberPackageMovementType type,
        int? lessons, decimal? amount, int? remainingLessons, decimal? remainingAmount, string reason, int actorId);
}
