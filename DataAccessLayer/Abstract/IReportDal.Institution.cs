using DataAccessLayer.Models.Reports;
namespace DataAccessLayer.Abstract;
public partial interface IReportDal
{
    Task<InstitutionReportSource> GetInstitutionReportAsync(DateTime fromUtc, DateTime toUtc, int? branchId, int? categoryId, int? teacherId);
}
