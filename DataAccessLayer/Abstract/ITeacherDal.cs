using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public interface ITeacherDal : IGenericDal<Teacher>
    {
        Task<(List<Teacher> Items, int TotalCount, int PageNumber)> GetAdminTeachersPageAsync( string? search, bool? active, int page, int pageSize);
        Task UpdateTeacherRelationsAsync(Teacher teacher,List<int> categoryIds,List<int> branchIds);
        Task AddTeacherWithRelationsAsync(User user,Teacher teacher,List<int> categoryIds,List<int> branchIds);
        Task<Teacher> GetTeacherWithRelationsAsync(int id);
        Task<List<Teacher>> GetTeachersWithUserBranchAndSkillsAsync(Expression<Func<Teacher, bool>> filter);
        Task<bool> SetActiveAsync(int id, bool active);
        Task<int?> GetActiveTeacherIdByUserIdAsync(int userId);
    }
}
