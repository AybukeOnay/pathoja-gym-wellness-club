namespace BusinessLayer.DTOs.Member.Admin;

public class MemberPackageBalanceDto
{
    public decimal Balance {get;set;} public string Currency {get;set;}="";
    public int MemberPackageId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public int ParticipantCount { get; set; }
    public int Total { get; set; }
    public int Used { get; set; }
    public int Remaining => Math.Max(0, Total - Used);
    public bool Expired { get; set; }
    public bool NotStarted { get; set; }
    public bool IsLow => !Expired && !NotStarted && Remaining <= 2;
}
