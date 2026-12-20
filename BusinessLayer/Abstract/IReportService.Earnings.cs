using BusinessLayer.DTOs.Reports;
namespace BusinessLayer.Abstract;
public partial interface IReportService
{
    Task<TeacherEarningsDto?> GetTeacherEarningsAsync(int teacherId,string? month,string? currency,int page=1,EarningsQuery? filter=null);
    Task AddTeacherAgreementAsync(TeacherAgreementEditDto dto,int actor);
    Task<FixedRatesPageDto> GetFixedRatesAsync();
    Task AddFixedRateAsync(FixedRateCreateDto dto,int actor);
    Task<int> CalculateMissingFixedEarningsAsync(int teacherId,string? month,int actor);
    Task AddCommissionRuleAsync(TeacherCommissionCreateDto dto,int actorId);
}
