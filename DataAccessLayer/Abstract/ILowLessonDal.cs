using EntityLayer.Concrete;

namespace DataAccessLayer.Abstract;

public interface ILowLessonDal
{
    Task<(List<Member> Members, List<MemberPackage> Packages, List<LowLessonNotification> Recent, int Count, int Page)> GetPageAsync(int? branchId, int threshold, string? search, int page);
    Task<(List<Member> Members, List<MemberPackage> Packages)> GetRecipientsAsync(int? branchId, int threshold, string? search, List<int> ids, bool all);
    Task<int> QueueAsync(Guid batchId, string hash, List<LowLessonNotification> messages, int actor);
    Task<LowLessonNotification?> ClaimAsync(CancellationToken cancellationToken);
    Task FinishAsync(int id, LessonNotificationStatus status, string result, CancellationToken cancellationToken);
    Task<string> CurrentStateHashAsync(int memberId, int? branchId, int threshold);
}
