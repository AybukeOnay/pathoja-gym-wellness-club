using Microsoft.AspNetCore.Mvc;

namespace PathojaPilatesProject.Controllers
{
    [Route("hakkimizda")]
    public class AboutController : Controller
    {
        [HttpGet(Name = "Hakkimizda")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("/About")]
        [HttpGet("/About/Index")]
        public IActionResult LegacyUrl()
        {
            return RedirectPermanent("/hakkimizda");
        }
    }
}
