using BusinessLayer.DTOs.MemberPackage.Admin;

namespace BusinessLayer.Abstract;

public interface IMemberPackageAdjustmentService
{
    Task<MemberPackageAdjustmentPageDto?> GetAsync(int packageId, int historyPage = 1);
    Task AdjustAsync(MemberPackageAdjustmentDto dto, int actorId);
}
