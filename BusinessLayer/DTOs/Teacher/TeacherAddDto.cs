using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Teacher
{
    public class TeacherAddDto
    {
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Mail { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public IFormFile? ImageFile { get; set; }
        public string? Image { get; set; }
        public List<int> CategoryIds { get; set; } = new();
        public List<int> BranchIds { get; set; } = new();
    }
}
