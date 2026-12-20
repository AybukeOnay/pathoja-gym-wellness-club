namespace DataAccessLayer.Models.Reports;
public class TeacherEarningSource
{
    public string TeacherName {get;set;}=string.Empty;
    public List<TeacherActivityLesson> Activity {get;set;}=new();
    public List<(int Id,string Name)> Categories {get;set;}=new();
    public int LegacyLessonCount {get;set;}
    public List<TeacherEarningRecord> Items {get;set;}=new();
}
public class TeacherEarningRecord
{
    public int CategoryId {get;set;}public string Category {get;set;}="";public int Capacity {get;set;}
    public int Id {get;set;}public int LessonId {get;set;}public int MemberId {get;set;}public string MemberName {get;set;}=string.Empty;
    public string PackageName {get;set;}=string.Empty;public string Currency {get;set;}=string.Empty;
    public DateTime LessonTime {get;set;}public DateTime RecordedAt {get;set;}public bool IsReturn {get;set;}public bool Reversed {get;set;}
    public decimal FixedAmount {get;set;} public decimal ReferralAmount {get;set;} public string? PerformingTeacherName {get;set;} public bool IsReferralIncome {get;set;}
    public bool ReferralPending {get;set;} public bool IsFixedLesson {get;set;}
    public decimal UnitAmount {get;set;}public decimal? Percentage {get;set;}public decimal? TeacherAmount {get;set;}public decimal? ClubAmount {get;set;}public string? RuleCode {get;set;}
}
