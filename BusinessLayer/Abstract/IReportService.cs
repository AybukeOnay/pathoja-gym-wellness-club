using BusinessLayer.DTOs.Reports;
namespace BusinessLayer.Abstract;
public partial interface IReportService
{
    Task<MemberActivityReportDto?> GetMemberActivityAsync(int memberId,string? month,int page=1,DateOnly? date=null,bool daily=false);
}
