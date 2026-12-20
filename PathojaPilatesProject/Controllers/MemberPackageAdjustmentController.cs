using BusinessLayer.Abstract;
using BusinessLayer.DTOs.MemberPackage.Admin;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace PathojaPilatesProject.Controllers;

[Authorize(Roles = "Admin")]
public class MemberPackageAdjustmentController : Controller
{
    private readonly IMemberPackageAdjustmentService _service;
    private readonly ILogger<MemberPackageAdjustmentController> _logger;
    public MemberPackageAdjustmentController(IMemberPackageAdjustmentService service, ILogger<MemberPackageAdjustmentController> logger) { _service = service; _logger = logger; }
    [HttpGet]
    public async Task<IActionResult> Edit(int id, int historyPage = 1)
    {
        if (!ModelState.IsValid || id <= 0) return BadRequest();
        var model = await _service.GetAsync(id, historyPage);
        return model == null ? NotFound() : PartialView("_PartialPackageAdjustment", model);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(MemberPackageAdjustmentDto model)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Forbid();
        if (!ModelState.IsValid) return UnprocessableEntity(new { message = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()) });
        try { await _service.AdjustAsync(model, actor); TempData["SuccessMessage"] = "Üyenin paket hareketi kaydedildi."; return Json(new { success = true }); }
        catch (ValidationException e) { return UnprocessableEntity(new { message = string.Join(" ", e.Errors.Select(x => x.ErrorMessage).Distinct()) }); }
        catch (Exception e)
        {
            _logger.LogError(e, "Paket hareketi kaydedilemedi. İşlem: {RequestId}", model.RequestId);
            return StatusCode(500, new { message = "İşlem tamamlanamadı. Yeniden işlem açmadan önce hareket geçmişini kontrol ediniz." });
        }
    }
}
