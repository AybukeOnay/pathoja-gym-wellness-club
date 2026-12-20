using DataAccessLayer.Models.Reports;
namespace DataAccessLayer.Abstract;
public partial interface IReportDal
{
    Task<MemberActivitySource?> GetMemberActivityAsync(int memberId,DateTime fromUtc,DateTime toUtc);
}
