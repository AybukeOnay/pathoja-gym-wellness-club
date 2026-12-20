using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public enum MemberTeacherSaveResult
    {
        Saved,
        NotFound,
        InvalidTeacher
    }

    public interface IMemberTeacherDal : IGenericDal<MemberTeacher>
    {
        Task<Member?> GetMemberForAssignmentAsync(int memberId);
        Task<List<Teacher>> GetTeacherOptionsAsync(List<int> currentIds);
        Task<MemberTeacherSaveResult> UpdateAssignmentAsync(int memberId, List<int> teacherIds);
    }
}
