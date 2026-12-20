using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Reports;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace PathojaPilatesProject.Controllers;
[Authorize(Roles="Admin")]
public class TeacherEarningsController:Controller
{
    private readonly IReportService _reports;private readonly ILogger<TeacherEarningsController> _logger;
    public TeacherEarningsController(IReportService reports,ILogger<TeacherEarningsController> logger){_reports=reports;_logger=logger;}
    [HttpGet]public async Task<IActionResult> Index(int teacherId,string? month,string? currency,int page=1,[FromQuery] EarningsQuery? filter=null){
        if(!ModelState.IsValid || teacherId<=0 || currency?.Length>20)return BadRequest();
        try{var report=await _reports.GetTeacherEarningsAsync(teacherId,month,currency,page,filter);return report==null?NotFound():View(report);}catch(ArgumentException){return BadRequest("Geçerli bir ay seçiniz.");}
    }
    [HttpGet]public async Task<IActionResult> Activity(int teacherId,string? month,int? categoryId,string? search,int page=1,DateOnly? date=null,bool daily=false){if(!ModelState.IsValid||teacherId<=0||search?.Length>100)return BadRequest();try{return View("~/Views/TeacherAccount/History.cshtml",await _reports.GetTeacherActivityAsync(teacherId,month,categoryId,search,page,date,daily));}catch(ArgumentException){return BadRequest();}}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAgreement([Bind(Prefix="Agreement")]TeacherAgreementEditDto agreement,string? month,string? currency){
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor))return Forbid();
        if(agreement.TeacherId<=0)return BadRequest();
        if(ModelState.IsValid){try{await _reports.AddTeacherAgreementAsync(agreement,actor);TempData["SuccessMessage"]="Yeni dönem çalışma anlaşması kaydedildi.";return RedirectToAction(nameof(Index),new{teacherId=agreement.TeacherId,month,currency});}catch(ValidationException e){foreach(var error in e.Errors)ModelState.AddModelError("",error.ErrorMessage);}}
        var report=await _reports.GetTeacherEarningsAsync(agreement.TeacherId,month,currency);if(report==null)return NotFound();report.Agreement=agreement;Response.StatusCode=422;return View("Index",report);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> CalculateMissing(int teacherId,string? month,string? currency){
        if(!ModelState.IsValid || teacherId<=0)return BadRequest();
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor))return Forbid();
        try{var count=await _reports.CalculateMissingFixedEarningsAsync(teacherId,month,actor);TempData["SuccessMessage"]=count+" dersin sabit hakedişi hesaplandı. Ders hakları ve satışlar değiştirilmedi.";}
        catch(ArgumentException){return BadRequest();}
        return RedirectToAction(nameof(Index),new{teacherId,month,currency});
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRule([Bind(Prefix="Rule")]TeacherCommissionCreateDto model,string? month,string? currency){
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor))return Forbid();
        if(model.TeacherId<=0)return BadRequest();
        if(ModelState.IsValid){try{await _reports.AddCommissionRuleAsync(model,actor);TempData["SuccessMessage"]="Yeni dönem oranı tanımlandı. Kaydedilmiş hakediş tutarları korunur.";return RedirectToAction(nameof(Index),new{teacherId=model.TeacherId,month,currency});}
            catch(ValidationException e){foreach(var error in e.Errors)ModelState.AddModelError("",error.ErrorMessage);}
            catch(Exception e){_logger.LogError(e,"Eğitmen oran tanımı kaydedilemedi. {TeacherId}",model.TeacherId);ModelState.AddModelError("","Oran kaydedilemedi. Lütfen sayfayı yenileyip tekrar deneyiniz.");}}
        TeacherEarningsDto? current;try{current=await _reports.GetTeacherEarningsAsync(model.TeacherId,month,currency);}catch(ArgumentException){return BadRequest();}
        if(current==null)return NotFound();current.Rule=model;Response.StatusCode=422;return View("Index",current);
    }
}
