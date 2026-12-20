using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public enum LessonSaveResult
    {
        Saved,
        InvalidTeacher,
        InvalidAssignment,
        InvalidMember,
        TeacherOverlap,
        MemberOverlap,
        NotFound,
        Locked,
        Changed,
        NoChanges,
        InvalidReviewer,
        InvalidGroup,
        InsufficientRights,
        MissingPackage
    }

    public enum LessonApprovalResult
    {
        Saved,
        Changed,
        InvalidReviewer,
        InvalidGroup,
        InsufficientRights,
        MissingPackage
    }

    public interface ILessonDal : IGenericDal<LessonSession>
    {
        Task<int> GetPendingApprovalCountAsync(int? teacherId=null);
        Task<List<CategoryBranch>> GetTeacherLessonFilterAssignmentsAsync(int teacherId);
        Task<List<CategoryBranch>> GetTeacherAssignmentsAsync(int teacherId);
        Task<List<Member>> GetTeacherMembersAsync(int teacherId, bool individualOnly = false);
        Task<List<LessonGroup>> GetTeacherGroupsAsync(int teacherId, int? creditedLessonId = null);
        Task<List<MemberPackage>> GetTeacherPackagePoolAsync(int teacherId, int? creditedLessonId = null);
        Task<List<LessonParticipant>> ResolveLessonPackagesAsync(LessonSession lesson, List<int> attendedPackageIds, int? creditedLessonId = null, List<int>? absentPackageIds = null);
        Task<(List<LessonSession> Items, int TotalCount, int PageNumber)> GetTeacherPageAsync(int teacherId, int page, int pageSize, bool includeCancelled=false,DataAccessLayer.Models.TeacherLessonQuery? filter=null);
        Task<LessonSaveResult> CreateTeacherLessonAsync(LessonSession lesson, List<int> memberIds);
        Task<LessonSession?> GetTeacherLessonForEditAsync(int teacherId, int lessonId);
        Task<LessonSaveResult> UpdateTeacherLessonAsync(LessonSession lesson, List<int> memberIds, int revision, string reason);
        Task<LessonSaveResult> CorrectApprovedLessonAsync(LessonSession lesson, List<int> memberIds, int revision, string reason, int reviewerUserId);
        Task<LessonSaveResult> RejectLessonAsync(int id, int revision, string reason, int reviewerUserId);
        Task<LessonSaveResult> CancelTeacherLessonAsync(int id, int revision, string reason, int teacherId);
        Task<LessonSession?> GetAdminLessonForEditAsync(int id);
        Task<(List<LessonHistory> Items, int TotalCount, int PageNumber)?> GetLessonHistoryAsync(int id, int? teacherId, int page);
        Task<(List<LessonSession> Items, int TotalCount, int PageNumber)> GetAdminLessonsAsync(int? teacherId, LessonStatus? status, int page, int pageSize);
        Task<List<Teacher>> GetAdminLessonTeachersAsync(LessonStatus? status);
        Task<LessonApprovalResult> ApproveLessonsAsync(List<(int Id, int Revision)> lessons, int reviewerUserId);
    }
}
