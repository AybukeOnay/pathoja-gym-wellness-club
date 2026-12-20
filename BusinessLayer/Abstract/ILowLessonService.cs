using BusinessLayer.DTOs.Member.Admin;
using EntityLayer.Concrete;

namespace BusinessLayer.Abstract;

public interface ILowLessonService
{
    Task<LowLessonPageDto> GetPageAsync(int? branchId, int threshold, string? search, int page);
    Task<LowLessonPreviewDto> PreviewAsync(LowLessonSendDto dto);
    Task<int> QueueAsync(LowLessonSendDto dto, int actor);
}
