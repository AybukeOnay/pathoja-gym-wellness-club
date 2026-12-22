namespace EntityLayer.Concrete;
public class TeacherEarningAgreement
{
    public int Id {get;set;} public int TeacherId {get;set;} public Teacher Teacher {get;set;}=null!;
    public Guid RequestId {get;set;}
    public bool UseFixedRate {get;set;}=true;
    public decimal? FixedAmount {get;set;} public int? FixedCurrencyId {get;set;} public Currency? FixedCurrency {get;set;}
    public decimal? ReferralPercentage {get;set;}
    public DateOnly StartDate {get;set;} public DateOnly? EndDate {get;set;}
    public int? CreatedByUserId {get;set;} public User? CreatedByUser {get;set;}
    public DateTime CreatedAt {get;set;}
}
public class LessonEarningBatch
{
    public int Id {get;set;} public int LessonSessionId {get;set;} public LessonSession LessonSession {get;set;}=null!;
    public int LessonRevision {get;set;}
    public int PerformingTeacherId {get;set;} public Teacher PerformingTeacher {get;set;}=null!;
    public DateTime LessonTime {get;set;}
    public int CategoryId {get;set;} public int ParticipantCount {get;set;} public int CurrencyId {get;set;} public string CurrencyCode {get;set;}="";
    public int? FixedLessonRateId {get;set;} public FixedLessonRate? FixedLessonRate {get;set;}
    public decimal Revenue {get;set;} public decimal TeacherTotal {get;set;} public decimal ClubAmount {get;set;}
    public bool IsReturn {get;set;}
    public int? ReversesBatchId {get;set;} public LessonEarningBatch? ReversesBatch {get;set;}
    public string SourceMovementIds {get;set;}=""; public string ReferralSnapshotJson {get;set;}="{}";
    public string MemberNames {get;set;}=""; public string PackageName {get;set;}="";
    public int ActorUserId {get;set;} public User ActorUser {get;set;}=null!;
    public DateTime RecordedAt {get;set;} public string Reason {get;set;}="";
    public ICollection<LessonEarningPayout> Payouts {get;set;}=new List<LessonEarningPayout>();
}
public class LessonEarningPayout
{
    public int Id {get;set;} public int LessonEarningBatchId {get;set;} public LessonEarningBatch Batch {get;set;}=null!;
    public int TeacherId {get;set;} public Teacher Teacher {get;set;}=null!;
    public int? TeacherEarningAgreementId {get;set;} public TeacherEarningAgreement? Agreement {get;set;}
    public decimal FixedAmount {get;set;} public decimal ReferralAmount {get;set;} public decimal BasisAmount {get;set;}
    public decimal? ReferralPercentage {get;set;}
}
