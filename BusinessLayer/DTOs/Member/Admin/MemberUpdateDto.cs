using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Member.Admin
{
    public class MemberUpdateDto
    {
        public int Id { get; set; }
        public string RegistrationSource { get; set; } = "unknown";
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Mail { get; set; }
        public bool Active { get; set; }
    }
}
