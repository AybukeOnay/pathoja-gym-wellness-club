using System.ComponentModel.DataAnnotations;

namespace EntityLayer.Concrete;

// A teaching group, independent of the receipt on which packages were sold.
public class LessonGroup
{
    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int ParticipantCount { get; set; }
    public int? LessonDurationMinutes { get; set; }
    public bool IsCancellable { get; set; }
    public bool HasLessonHistory { get; set; }
    public bool Active { get; set; } = true;
    [ConcurrencyCheck] public int Revision { get; set; }
    public int CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ICollection<LessonGroupMember> Members { get; set; } = new List<LessonGroupMember>();
}
