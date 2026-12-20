using BusinessLayer.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace PathojaPilatesProject.Controllers;
[Authorize(Roles="Admin")]
public class MemberReportController:Controller
{
    private readonly IReportService _reports;public MemberReportController(IReportService reports){_reports=reports;}
    [HttpGet]public async Task<IActionResult> Index(int memberId,string? month,int page=1,DateOnly? date=null,bool daily=false){
        if(!ModelState.IsValid || memberId<=0)return BadRequest();
        try{var report=await _reports.GetMemberActivityAsync(memberId,month,page,date,daily);return report==null?NotFound():View(report);}catch(ArgumentException){return BadRequest("Geçerli bir ay seçiniz.");}
    }
}
