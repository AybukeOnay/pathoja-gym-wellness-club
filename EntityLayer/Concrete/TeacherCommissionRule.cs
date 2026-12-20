using System.ComponentModel.DataAnnotations;
namespace EntityLayer.Concrete;
public class TeacherCommissionRule
{
    public int Id {get;set;}public int TeacherId {get;set;}public Teacher Teacher {get;set;}=null!;
    public Guid RequestId {get;set;}public decimal Percentage {get;set;}
    public DateOnly StartDate {get;set;}public DateOnly? EndDate {get;set;}
    public int CreatedByUserId {get;set;}public User CreatedByUser {get;set;}=null!;
    public DateTime CreatedAt {get;set;}
}
