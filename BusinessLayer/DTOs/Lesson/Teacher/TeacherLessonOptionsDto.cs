using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Lesson.Teacher
{
    public class TeacherLessonOptionsDto
    {
        public List<TeacherLessonPackageOptionDto> Packages { get; set; } = new();
        public List<TeacherLessonMemberPackageOptionDto> MemberPackages { get; set; } = new();
        public List<TeacherLessonOptionDto> Assignments { get; set; } = new();
        public List<TeacherLessonGroupOptionDto> Groups { get; set; } = new();
        public List<int> IndividualMemberIds { get; set; } = new();
        public List<TeacherLessonOptionDto> Members { get; set; } = new();
    }
}
