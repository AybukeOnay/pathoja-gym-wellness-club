using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Member.Admin
{
    public class MemberTeacherAssignmentDto
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public bool MemberActive { get; set; }

        public List<int> TeacherIds { get; set; } = new();
        public List<MemberTeacherOptionDto> Options { get; set; } = new();
    }
}
