using Microsoft.AspNetCore.Mvc;
using PathojaPilatesProject.Models;
using System.Diagnostics;

namespace PathojaPilatesProject.Controllers
{
    public class ErrorController : Controller
    {
        [HttpGet("/404")]
        public IActionResult NotFound()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        //[HttpGet("/500")]
        //[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        //public IActionResult ServerError()
        //{
        //    Response.StatusCode = StatusCodes.Status500InternalServerError;

        //    return View("Error", new ErrorViewModel
        //    {
        //        RequestId = Activity.Current?.Id
        //                    ?? HttpContext.TraceIdentifier
        //    });
        //}
    }
}
