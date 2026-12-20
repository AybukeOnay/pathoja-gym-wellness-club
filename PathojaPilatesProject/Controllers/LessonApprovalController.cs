using BusinessLayer.Abstract;
using BusinessLayer.Exceptions;
using BusinessLayer.DTOs.Lesson.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PathojaPilatesProject.Models.Admin.Common;
using PathojaPilatesProject.Models.Admin.Lesson;
using System.Security.Claims;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class LessonApprovalController : Controller
    {
        private readonly ILessonService _lessonService;
        private readonly ILogger<LessonApprovalController> _logger;

        public LessonApprovalController(ILessonService lessonService, ILogger<LessonApprovalController> logger)
        {
            _lessonService = lessonService;
            _logger = logger;
        }

        [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]public async Task<IActionResult> PendingCount(int? teacherId=null)=>Json(new{count=await _lessonService.GetPendingApprovalCountAsync(teacherId)});
        [HttpGet]
        public async Task<IActionResult> Index(int? teacherId, string status = "pending", int page = 1)
        {
            if (!ModelState.IsValid || teacherId is <= 0)
                return BadRequest();

            var validStatuses = new[] { "pending", "approved", "rejected", "cancelled", "all" };
            if (!validStatuses.Contains(status)) return BadRequest();
            LessonStatus? filter = status switch
            {
                "pending" => LessonStatus.Pending,
                "approved" => LessonStatus.Approved,
                "rejected" => LessonStatus.Rejected,
                "cancelled" => LessonStatus.Cancelled,
                _ => null
            };
            var result = await _lessonService.GetAdminLessonsAsync(teacherId, filter, page);

            return View(new LessonApprovalListVM
            {
                TeacherId = teacherId,
                Status = status,
                Items = result.Items,
                Teachers = result.Teachers.Select(teacher =>
                    new SelectListItem
                    {
                        Value = teacher.Id.ToString(),
                        Text = teacher.Name
                    }).ToList(),

                Pagination = new AdminPaginationVM
                {
                    Controller = "LessonApproval",
                    Action = nameof(Index),
                    ItemLabel = "ders",
                    PageNumber = result.PageNumber,
                    PageSize = result.PageSize,
                    TotalCount = result.TotalCount,
                    Filters = new Dictionary<string, string?>
                    {
                        ["teacherId"] = teacherId?.ToString(),
                        ["status"] = status
                    }
                }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve([FromBody] LessonApproveDto? model)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var reviewerUserId))
            {
                return Forbid();
            }

            if (model == null || !ModelState.IsValid)
            {
                return BadRequest(new
                {
                    message = "Geçersiz onay isteği."
                });
            }

            try
            {
                var result = await _lessonService.ApproveLessonsAsync(model, reviewerUserId);

                if (result == LessonApprovalResult.InvalidReviewer)
                    return Forbid();

                if (result == LessonApprovalResult.MissingPackage) return Conflict(new { message = "Eski ders kaydının paket bağlantısı yok. Paket seçilerek düzenlenmesi gerekiyor; otomatik hak düşülmedi." });
                if (result == LessonApprovalResult.InsufficientRights) return Conflict(new { message = "Seçilen dersler için yeterli paket hakkı yok. Hiçbir ders onaylanmadı; hakları kontrol ediniz." });
                if (result == LessonApprovalResult.InvalidGroup)
                    return Conflict(new { message = "Dersin grubu artık aktif veya tam değil. Grubu kontrol ediniz." });

                if (result == LessonApprovalResult.Changed)
                {
                    return Conflict(new
                    {
                        message =
                            "Seçilen derslerden biri değişmiş veya " +
                            "daha önce işleme alınmış. Listeyi yenileyip " +
                            "kayıtları tekrar kontrol ediniz."
                    });
                }

                TempData["SuccessMessage"] = $"{model.Lessons.Count} ders onaylandı.";

                return Json(new { success = true });
            }
            catch (ValidationException exception)
            {
                return BadRequest(new
                {
                    message = exception.Errors.First().ErrorMessage
                });
            }
            catch (LessonConflictException exception)
            { return Conflict(new { message = exception.Message }); }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    message = "Ders bilgileri değişti. Listeyi yenileyip " + "tekrar kontrol ediniz."
                });
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Ders onay işlemi tamamlanamadı.");
                return StatusCode(500, new
                {
                    message = "Onay işlemi tamamlanamadı. Lütfen tekrar deneyiniz."
                });
            }
        }
        // EKLENEN: ret açıklaması manager'da zorunlu tutulur.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject([FromBody] LessonRejectDto? model)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return Forbid();
            if (model == null || !ModelState.IsValid) return BadRequest(new { message = "Geçersiz istek." });
            try
            {
                await _lessonService.RejectLessonAsync(model, actorId);
                TempData["SuccessMessage"] = "Ders reddedildi. Açıklama eğitmene iletildi.";
                return Json(new { success = true });
            }
            catch (ValidationException exception)
            { return BadRequest(new { message = exception.Errors.First().ErrorMessage }); }
            catch (LessonConflictException exception)
            { return Conflict(new { message = exception.Message }); }
            catch (DbUpdateConcurrencyException)
            { return Conflict(new { message = "Kayıt değişti. Sayfayı yenileyiniz." }); }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Ders reddedilemedi. Ders: {Id}", model.Id);
                return StatusCode(500, new { message = "İşlem tamamlanamadı." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Correct(int id)
        {
            if (!ModelState.IsValid || id <= 0) return BadRequest();
            var source = await _lessonService.GetAdminLessonForCorrectionAsync(id);
            if (source == null) return NotFound();
            return View(new LessonCorrectionVM
            {
                Lesson = source.Lesson,
                Options = source.Options,
                TeacherName = source.TeacherName,
                CanEdit = source.CanEdit
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Correct(LessonCorrectionVM model)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return Forbid();
            if (ModelState.IsValid)
            {
                try
                {
                    await _lessonService.CorrectApprovedLessonAsync(model.Lesson, actorId);
                    TempData["SuccessMessage"] = "Onaylı ders düzeltildi. Önceki bilgiler ve gerekçe geçmişe kaydedildi.";
                    return RedirectToAction(nameof(Index), new { status = "approved" });
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                        ModelState.AddModelError(string.IsNullOrEmpty(error.PropertyName) ? "" :
                            $"Lesson.{error.PropertyName}", error.ErrorMessage);
                }
                catch (LessonConflictException exception)
                { ModelState.AddModelError("", exception.Message); }
                catch (DbUpdateConcurrencyException)
                { ModelState.AddModelError("", "Kayıt değişti. Sayfayı yenileyiniz."); }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Onaylı ders düzeltilemedi. Ders: {Id}", model.Lesson.Id);
                    ModelState.AddModelError("", "Düzeltme kaydedilemedi.");
                }
            }
            var current = await _lessonService.GetAdminLessonForCorrectionAsync(model.Lesson.Id);
            if (current == null) return NotFound();
            model.Options = current.Options;
            model.CanEdit = current.CanEdit;
            model.TeacherName = current.TeacherName;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> History(int id, int page = 1)
        {
            if (!ModelState.IsValid || id <= 0) return BadRequest();
            var result = await _lessonService.GetLessonHistoryAsync(id, null, page);
            if (result == null) return NotFound();
            return View("~/Views/Shared/LessonHistory.cshtml", new LessonHistoryVM
            {
                LessonId = id,
                BackController = "LessonApproval",
                Items = result.Items,
                Pagination = new AdminPaginationVM
                {
                    Controller = "LessonApproval",
                    Action = nameof(History),
                    ItemLabel = "işlem",
                    PageNumber = result.PageNumber,
                    PageSize = 10,
                    TotalCount = result.TotalCount,
                    Filters = new Dictionary<string, string?> { ["id"] = id.ToString() }
                }
            });
        }

    }
}
