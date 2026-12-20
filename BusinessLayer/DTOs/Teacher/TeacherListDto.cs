using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Teacher
{
    public class TeacherListDto
    {
        public int Id { get; set; }      
        public string FullName { get; set; } 
        public string Mail { get; set; }      
        public string? PhoneNumber { get; set; } 
        public string? Image { get; set; }
        public bool Active { get; set; }
        public List<string> Categories { get; set; }
        public List<string> Branches { get; set; }
    }
}
