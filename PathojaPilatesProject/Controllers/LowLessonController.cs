using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Member.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Member;
using PathojaPilatesProject.Models.Admin.Common;
using PathojaPilatesProject.Services.Notifications;
using System.Security.Claims;

namespace PathojaPilatesProject.Controllers;

[Authorize(Roles = "Admin")]
public class LowLessonController : Controller
{
    private readonly ILowLessonService _service; private readonly IBranchService _branches; private readonly LessonNotificationDelivery _delivery;
    public LowLessonController(ILowLessonService service, IBranchService branches, LessonNotificationDelivery delivery) { _service = service; _branches = branches; _delivery = delivery; }
    [HttpGet]
    public async Task<IActionResult> Index(int? branchId, int threshold = 2, string? search = null, int page = 1)
    {
        if (!ModelState.IsValid || branchId is <= 0 || threshold is < 0 or > 10 || search?.Length > 100) return BadRequest();
        var data = await _service.GetPageAsync(branchId, threshold, search, page);
        return View(new LowLessonVM
        {
            BranchId = branchId, Threshold = threshold, Search = search, Items = data.Items, EmailAvailable = _delivery.EmailAvailable, SmsAvailable = _delivery.SmsAvailable,
            Branches = (await _branches.GetActiveBranchesAsync()).Select(b => new SelectListItem(b.Name, b.Id.ToString())).ToList(),
            Pagination = new AdminPaginationVM { Controller = "LowLesson", ItemLabel = "üye", PageNumber = data.Page, PageSize = 10, TotalCount = data.TotalCount,
                Filters = new() { ["branchId"] = branchId?.ToString(), ["threshold"] = threshold.ToString(), ["search"] = search } }
        });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Preview([FromBody] LowLessonSendDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(new { message = "Gönderim bilgilerini kontrol ediniz." });
        if (!_delivery.Available(dto.Channel)) return BadRequest(new { message = "Seçilen gönderim kanalı henüz yapılandırılmadı." });
        try { return Json(await _service.PreviewAsync(dto)); }
        catch (InvalidOperationException e) { return BadRequest(new { message = e.Message }); }
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Send([FromBody] LowLessonSendDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(new { message = "Gönderim bilgilerini kontrol ediniz." });
        if (!_delivery.Available(dto.Channel)) return BadRequest(new { message = "Seçilen gönderim kanalı henüz yapılandırılmadı." });
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Forbid();
        try { var count = await _service.QueueAsync(dto, actor); return Json(new { success = true, message = $"{count} üyeye gönderim sıraya alındı. Sonuçlar listede gösterilecek." }); }
        catch (InvalidOperationException e) { return Conflict(new { message = e.Message }); }
    }
}
