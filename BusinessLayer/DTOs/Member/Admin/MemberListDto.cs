using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Member.Admin
{
    public class MemberListDto
    {
        public List<MemberPackageBalanceDto> Packages { get; set; } = new();
        public int Id { get; set; }
        public string Name { get; set; }
        public string LastName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Mail { get; set; }
        public bool Active { get; set; }
    }
}
