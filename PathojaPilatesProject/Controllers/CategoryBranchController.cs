using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace PathojaPilatesProject.Controllers;
[Authorize(Roles="Admin")]
public class CategoryBranchController:Controller
{
    [HttpGet]public IActionResult Index(int? branchId)=>RedirectToAction("Index","AdminCategory",new{branchId});
}
