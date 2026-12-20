namespace BusinessLayer.DTOs.Reports;
public class MemberWalletDto
{
    public int MemberPackageId {get;set;} public string PackageName {get;set;}="";public string BranchName {get;set;}="";public string Currency {get;set;}="";
    public int RemainingLessons {get;set;} public decimal Balance {get;set;} public decimal UnitPrice=>RemainingLessons>0?Balance/RemainingLessons:0m;
    public DateOnly? EndDate {get;set;}
}
public record MemberWalletTotal(string Currency,decimal Amount);
