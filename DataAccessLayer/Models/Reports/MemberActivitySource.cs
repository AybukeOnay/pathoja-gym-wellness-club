using EntityLayer.Concrete;
namespace DataAccessLayer.Models.Reports;
public class MemberActivitySource
{
    public string MemberName {get;set;}=string.Empty;
    public List<MemberActivityRecord> Lessons {get;set;}=new();
}
public class MemberActivityRecord
{
    public int LessonId {get;set;}public int TeacherId {get;set;}
    public string TeacherName {get;set;}=string.Empty;public string CategoryName {get;set;}=string.Empty;
    public string BranchName {get;set;}=string.Empty;public string? PackageName {get;set;}
    public DateTime StartTime {get;set;}public DateTime EndTime {get;set;}
    public LessonStatus Status {get;set;}public bool Attended {get;set;}public bool Charged {get;set;}public bool IsException {get;set;}
}
