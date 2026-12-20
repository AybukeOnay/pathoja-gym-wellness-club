namespace DataAccessLayer.Models.Reports;
public class TeacherActivitySource{public List<InstitutionOption> Categories{get;set;}=new();public List<TeacherActivityLesson> Lessons{get;set;}=new();public List<TeacherActivityVisit> Visits{get;set;}=new();}
public record TeacherActivityLesson(int Id,DateTime Time,int CategoryId,string Category,string Branch,int Capacity,EntityLayer.Concrete.LessonStatus Status);
public record TeacherActivityVisit(int LessonId,int MemberId,string Name);
