using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Teacher
{
    public class TeacherLessonListPageDto
    {
        public DataAccessLayer.Models.TeacherLessonQuery Filter{get;set;}=new();public List<TeacherLessonOptionDto> Categories{get;set;}=new();public List<TeacherLessonOptionDto> Branches{get;set;}=new();
        public List<TeacherLessonListDto> Items { get; set; } = new();
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }
}
