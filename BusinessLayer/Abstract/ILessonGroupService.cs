using BusinessLayer.DTOs.LessonGroup.Admin;

namespace BusinessLayer.Abstract;

public interface ILessonGroupService
{
    Task<LessonGroupPageDto> GetPageAsync(int branchId, string? search, int page, bool? active = null);
    Task<LessonGroupUpdateDto?> GetForEditAsync(int id);
    Task<List<LessonGroupPackageDto>> GetSelectedPackagesAsync(int id);
    Task<List<LessonGroupPackageDto>> SearchPackagesAsync(int branchId, int? anchorId, int groupId, string? term, int page);
    Task SaveAsync(LessonGroupUpdateDto dto, int actorId);
    Task DeactivateAsync(int id, int revision, int actorId);
}
