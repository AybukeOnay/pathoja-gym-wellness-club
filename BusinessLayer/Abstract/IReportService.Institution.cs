using BusinessLayer.DTOs.Reports;
namespace BusinessLayer.Abstract;
public partial interface IReportService
{
    Task<InstitutionReportDto> GetInstitutionReportAsync(string? month, int? branchId, int? categoryId, int? teacherId, string? tab, int page = 1, DateOnly? date=null,bool daily=false);
}
