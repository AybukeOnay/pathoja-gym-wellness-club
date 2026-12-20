using BusinessLayer.Abstract;
using BusinessLayer.Exceptions;
using BusinessLayer.DTOs.Lesson.Teacher;
using Microsoft.EntityFrameworkCore;
using PathojaPilatesProject.Models.Admin.Lesson;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PathojaPilatesProject.Filters;
using PathojaPilatesProject.Models.Admin.Common;
using PathojaPilatesProject.Models.TeacherLesson;
using EntityLayer.Concrete;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Teacher")]
    [ServiceFilter(typeof(ActiveTeacherFilter))]
    public class TeacherLessonController : Controller
    {
        private readonly ILessonService _lessonService;
        private readonly ILogger<TeacherLessonController> _logger;

        public TeacherLessonController(ILessonService lessonService, ILogger<TeacherLessonController> logger)
        {
            _lessonService = lessonService;
            _logger = logger;
        }

        private int CurrentTeacherId => (int)HttpContext.Items[ActiveTeacherFilter.TeacherIdKey]!;

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1,[FromQuery] DataAccessLayer.Models.TeacherLessonQuery? filter=null)
        {
            if (!ModelState.IsValid)
                return BadRequest();

            filter??=new();if(filter.From>filter.To||filter.BranchId is <=0||filter.CategoryId is <=0)return BadRequest();
            var result = await _lessonService.GetTeacherLessonsAsync(CurrentTeacherId,page,false,filter);

            return View(new TeacherLessonListVM
            {
                Items = result.Items,Filter=result.Filter,Branches=result.Branches,Categories=result.Categories,
                Pagination = new AdminPaginationVM
                {
                    Controller = "TeacherLesson",
                    Action = nameof(Index),
                    ItemLabel = "ders",
                    PageNumber = result.PageNumber,
                    PageSize = result.PageSize,
                    TotalCount = result.TotalCount,Filters=new(){["branchId"]=filter.BranchId?.ToString(),["categoryId"]=filter.CategoryId?.ToString(),["from"]=filter.From?.ToString("yyyy-MM-dd"),["to"]=filter.To?.ToString("yyyy-MM-dd"),["status"]=filter.Status?.ToString()}
                }
            });
        }

        [HttpGet]
        public async Task<IActionResult> AddLesson()
        {
            return View(new TeacherLessonCreateVM
            {
                Options = await _lessonService.GetTeacherOptionsAsync(CurrentTeacherId)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddLesson(TeacherLessonCreateVM model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _lessonService.CreateTeacherLessonAsync(CurrentTeacherId, model.Lesson);
                    TempData["SuccessMessage"] = "Ders kaydedildi. Yönetici onayı bekleniyor.";
                    return RedirectToAction(nameof(Index));
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                    {
                        var key = string.IsNullOrEmpty(error.PropertyName) ? string.Empty : $"Lesson.{error.PropertyName}";
                        ModelState.AddModelError(key, error.ErrorMessage);
                    }
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Ders kaydı oluşturulamadı.");
                    ModelState.AddModelError(string.Empty, "Ders kaydı oluşturulamadı. Bilgileri kontrol ediniz.");
                }
            }

            model.Options = await _lessonService.GetTeacherOptionsAsync(CurrentTeacherId);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditLesson(int id)
        {
            if (!ModelState.IsValid || id <= 0)
                return BadRequest();

            var result = await _lessonService.GetTeacherLessonForEditAsync(CurrentTeacherId, id);

            if (result == null)
                return NotFound();

            return View(new TeacherLessonUpdateVM
            {
                Lesson = result.Lesson,
                Options = result.Options,
                CanEdit = result.CanEdit,
                AllowResubmit = result.AllowResubmit
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLesson(TeacherLessonUpdateVM model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _lessonService.UpdateTeacherLessonAsync(CurrentTeacherId, model.Lesson);
                    TempData["SuccessMessage"] = "Ders güncellendi. Yönetici onayı bekleniyor.";
                    return RedirectToAction(nameof(Index));
                }
                catch (LessonConflictException exception)
                { ModelState.AddModelError("", exception.Message); }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                    {
                        var key = string.IsNullOrEmpty(error.PropertyName) ? string.Empty : $"Lesson.{error.PropertyName}";
                        ModelState.AddModelError(key, error.ErrorMessage);
                    }
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Ders kaydı güncellenemedi. Ders: {LessonId}", model.Lesson.Id);
                    ModelState.AddModelError(string.Empty, "Ders kaydı güncellenemedi. Lütfen tekrar deneyiniz.");
                }
            }

            var current = await _lessonService.GetTeacherLessonForEditAsync(CurrentTeacherId, model.Lesson.Id);

            if (current == null)
                return NotFound();

            model.Options = current.Options;
            model.CanEdit = current.CanEdit;
            model.AllowResubmit = current.AllowResubmit;

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel([FromBody] TeacherLessonCancelDto? model)
        {
            if (model == null || !ModelState.IsValid) return BadRequest(new { message = "Geçersiz istek." });
            try
            {
                await _lessonService.CancelTeacherLessonAsync(model, CurrentTeacherId);
                TempData["SuccessMessage"] = "Ders iptal edildi. İşlem geçmişte korunuyor.";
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
                _logger.LogError(exception, "Ders iptal edilemedi. Ders: {Id}", model.Id);
                return StatusCode(500, new { message = "İşlem tamamlanamadı." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> History(int id, int page = 1)
        {
            if (!ModelState.IsValid || id <= 0) return BadRequest();
            // Başka eğitmenin geçmişine URL değiştirerek erişilemez.
            var result = await _lessonService.GetLessonHistoryAsync(id, CurrentTeacherId, page);
            if (result == null) return NotFound();
            return View("~/Views/Shared/LessonHistory.cshtml", new LessonHistoryVM
            {
                LessonId = id,
                BackController = "TeacherLesson",
                Items = result.Items,
                Pagination = new AdminPaginationVM
                {
                    Controller = "TeacherLesson",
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
