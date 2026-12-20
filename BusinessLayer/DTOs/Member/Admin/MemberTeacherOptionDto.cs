using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Member.Admin
{
    public class MemberTeacherOptionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool CanUse { get; set; }
    }
}
