namespace BusinessLayer.DTOs.Reports;
public class TeacherAgreementEditDto
{
    public int TeacherId {get;set;} public Guid RequestId {get;set;}=Guid.NewGuid();
    public bool UseFixedRate {get;set;}=true;
    public bool HasReferralPercentage {get;set;}
    public decimal? ReferralPercentage {get;set;}
    public DateOnly? StartDate {get;set;}
}
public record TeacherAgreementRow(bool UseFixedRate,decimal? Percentage,DateOnly Start,DateOnly? End);
