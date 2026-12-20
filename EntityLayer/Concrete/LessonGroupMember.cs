namespace EntityLayer.Concrete;

public class LessonGroupMember
{
    public int Id { get; set; }
    public int LessonGroupId { get; set; }
    public LessonGroup LessonGroup { get; set; } = null!;
    public int MemberPackageId { get; set; }
    public MemberPackage MemberPackage { get; set; } = null!;
    public bool Active { get; set; } = true;
    public DateTime JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
}
