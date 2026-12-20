using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PathojaPilatesProject.Filters;
namespace PathojaPilatesProject.Controllers;
[Authorize(Roles="Teacher")]
[ServiceFilter(typeof(ActiveTeacherFilter))]
public class TeacherAccountController:Controller
{
    private readonly IReportService _reports;
    public TeacherAccountController(IReportService reports){_reports=reports;}
    private int TeacherId=>(int)HttpContext.Items[ActiveTeacherFilter.TeacherIdKey]!;
    [HttpGet]public async Task<IActionResult> Earnings(string? month,string? currency,int page=1,[FromQuery] EarningsQuery? filter=null)
    {
        if(!ModelState.IsValid || currency?.Length>20)return BadRequest();
        try{var report=await _reports.GetTeacherEarningsAsync(TeacherId,month,currency,page,filter);if(report==null)return NotFound();report.ClubTotal=0;report.BaseTotal=0;foreach(var row in report.Items)row.ClubAmount=null;return View("~/Views/TeacherEarnings/Index.cshtml",report);}catch(ArgumentException){return BadRequest("Geçerli dönem seçiniz.");}
    }
    [HttpGet]public async Task<IActionResult> History(string? month,int? categoryId,string? search,int page=1,DateOnly? date=null,bool daily=false)
    {if(!ModelState.IsValid || search?.Length>100)return BadRequest();try{return View(await _reports.GetTeacherActivityAsync(TeacherId,month,categoryId,search,page,date,daily));}catch(ArgumentException){return BadRequest();}}

}
