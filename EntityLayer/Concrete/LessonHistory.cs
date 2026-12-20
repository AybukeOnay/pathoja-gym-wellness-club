using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EntityLayer.Concrete
{
    public enum LessonHistoryAction
    {
        Created = 0, TeacherUpdated = 1, TeacherCancelled = 2,
        Approved = 3, Rejected = 4, AdminCorrected = 5
    }

    public class LessonHistory
    {
        public int Id { get; set; }
        public int LessonSessionId { get; set; }
        public LessonSession LessonSession { get; set; } = null!;
        public int ActorUserId { get; set; }
        public User ActorUser { get; set; } = null!;

        [MaxLength(201)] public string ActorName { get; set; } = string.Empty;
        public LessonHistoryAction Action { get; set; }

        [MaxLength(500)] public string? Reason { get; set; }
        public DateTime PerformedAt { get; set; }

        public int Revision { get; set; }
        public string? BeforeJson { get; set; }
        public string AfterJson { get; set; } = string.Empty;
    }
}
