using EntityLayer.Concrete;

namespace DataAccessLayer.Abstract;

public enum LessonGroupSaveResult { Saved, NotFound, Changed, InvalidSelection, AlreadyGrouped, HasLessonHistory }
public interface ILessonGroupDal
{
    Task<(List<LessonGroup> Items, List<MemberPackage> Unmatched, int TotalCount, int Page)> GetPageAsync(int branchId, string? search, int page, bool? active = null);
    Task<LessonGroup?> GetForEditAsync(int id);
    Task<List<MemberPackage>> SearchPackagesAsync(int branchId, int? anchorId, int groupId, string? term, int page);
    Task<LessonGroupSaveResult> SaveAsync(int id, int revision, int branchId, string? name, List<int> packageIds, int actorId);
    Task<LessonGroupSaveResult> DeactivateAsync(int id, int revision, int actorId);
}

