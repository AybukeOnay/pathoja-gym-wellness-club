using BusinessLayer.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PathojaPilatesProject.Controllers;
[Authorize(Roles = "Admin")]
public class InstitutionController : Controller
{
    private readonly IReportService _reports;
    public InstitutionController(IReportService reports) => _reports = reports;

    [HttpGet]
    public async Task<IActionResult> Index(string? month, int? branchId, int? categoryId, int? teacherId, string? tab, int page = 1,DateOnly? date=null,bool daily=false)
    {
        if (!ModelState.IsValid || branchId is <= 0 || categoryId is <= 0 || teacherId is <= 0) return BadRequest("Geçersiz filtre.");
        try { return View(await _reports.GetInstitutionReportAsync(month, branchId, categoryId, teacherId, tab, page,date,daily)); }
        catch (ArgumentException e) { return BadRequest(e.Message); }
    }
}
