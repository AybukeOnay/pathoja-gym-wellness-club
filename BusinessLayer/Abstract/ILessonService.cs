using BusinessLayer.DTOs.Lesson.Admin;
using BusinessLayer.DTOs.Lesson.Teacher;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Abstract
{
    public interface ILessonService
    {
        Task<TeacherLessonListPageDto> GetTeacherLessonsAsync(int teacherId, int page = 1, bool includeCancelled=false,DataAccessLayer.Models.TeacherLessonQuery? filter=null);
        Task<int> GetPendingApprovalCountAsync(int? teacherId=null);
        Task<TeacherLessonOptionsDto> GetTeacherOptionsAsync(int teacherId, int? creditedLessonId = null);
        Task CreateTeacherLessonAsync(int teacherId, TeacherLessonCreateDto dto);
        Task<TeacherLessonEditDto?> GetTeacherLessonForEditAsync(int teacherId, int lessonId);
        Task UpdateTeacherLessonAsync(int teacherId, TeacherLessonUpdateDto dto);
        Task<LessonApprovalPageDto> GetAdminLessonsAsync(int? teacherId, LessonStatus? status, int page = 1);
        Task<LessonApprovalResult> ApproveLessonsAsync(LessonApproveDto dto, int reviewerUserId);
        Task RejectLessonAsync(LessonRejectDto dto, int reviewerUserId);
        Task CancelTeacherLessonAsync(TeacherLessonCancelDto dto, int teacherId);
        Task<AdminLessonCorrectionPageDto?> GetAdminLessonForCorrectionAsync(int id);
        Task CorrectApprovedLessonAsync(AdminLessonCorrectionDto dto, int reviewerUserId);
        Task<LessonHistoryPageDto?> GetLessonHistoryAsync(int id, int? teacherId, int page = 1);
    }
}
