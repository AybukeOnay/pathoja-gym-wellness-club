using DataAccessLayer.Models.Reports;
using EntityLayer.Concrete;
namespace DataAccessLayer.Abstract;
public partial interface IReportDal
{
    Task<TeacherEarningSource?> GetTeacherEarningsAsync(int teacherId,DateTime fromUtc,DateTime toUtc);
    Task<List<TeacherEarningAgreement>> GetTeacherAgreementsAsync(int teacher);
    Task<string?> AddTeacherAgreementAsync(TeacherEarningAgreement agreement);
    Task<List<MemberPackage>> GetMemberWalletsAsync(int memberId);
    Task<List<FixedLessonRate>> GetFixedRatesAsync();
    Task<(List<Category> Categories,List<Currency> Currencies)> GetFixedRateOptionsAsync();
    Task<string?> AddFixedRateAsync(FixedLessonRate rate);
    Task<int> CalculateMissingFixedEarningsAsync(int teacherId,DateTime fromUtc,DateTime toUtc,int actor);
    Task<List<TeacherCommissionRule>> GetCommissionRulesAsync(int teacherId);
    Task<string?> AddCommissionRuleAsync(TeacherCommissionRule rule);
}
