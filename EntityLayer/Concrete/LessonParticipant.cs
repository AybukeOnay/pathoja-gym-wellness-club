using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EntityLayer.Concrete
{
    public class LessonParticipant
    {
        public int Id { get; set; }

        public int LessonSessionId { get; set; }
        public LessonSession LessonSession { get; set; } = null!;

        public int? MemberPackageId { get; set; }
        public MemberPackage? MemberPackage { get; set; }
        public bool Attended { get; set; } = true;

        public int MemberId { get; set; }
        public Member Member { get; set; } = null!;
    }
}
