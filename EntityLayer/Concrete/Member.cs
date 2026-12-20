using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EntityLayer.Concrete
{
    public class Member
    {
        public int Id { get; set; }

        public int? ReferredByTeacherId { get; set; }
        public Teacher? ReferredByTeacher { get; set; }
        public DateTime? ReferralRecordedAt { get; set; }

        public int? UserId { get; set; }
        public User? User { get; set; }

        [Required, MinLength(2), MaxLength(100)]
        public string Name { get; set; }

        [Required, MinLength(2), MaxLength(100)]
        public string LastName { get; set; }

        [Phone, MaxLength(20)]
        public string? PhoneNumber { get; set; }

        [EmailAddress, MaxLength(120)]
        public string? Mail { get; set; }

        public DateTime CreateDate { get; set; }

        public string? Image { get; set; }
        public bool Active { get; set; } = true;

        public ICollection<MemberTeacher> MemberTeachers { get; set; } = new List<MemberTeacher>();
    }
}
