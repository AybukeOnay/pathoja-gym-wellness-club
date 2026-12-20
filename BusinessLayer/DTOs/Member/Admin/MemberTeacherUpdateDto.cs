using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Member.Admin
{
    public class MemberTeacherUpdateDto
    {
        public int MemberId { get; set; }
        public List<int> TeacherIds { get; set; } = new();
    }
}
