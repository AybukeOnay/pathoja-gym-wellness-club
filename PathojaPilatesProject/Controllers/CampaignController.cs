using BusinessLayer.Abstract;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Campaign;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CampaignController : Controller
    {
        private readonly ICampaignService _campaignService;

        public CampaignController(ICampaignService campaignService)
        {
            _campaignService = campaignService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string status = "all", int page = 1)
        {
            search = search?.Trim();
            status = (status ?? "all").Trim().ToLowerInvariant();

            if (!ModelState.IsValid || search?.Length > 100 || !IsValidStatus(status))
            {
                return BadRequest("Geçersiz filtre bilgisi.");
            }

            var result = await _campaignService.GetAdminCampaignListAsync(search, status, page);
            var model = new CampaignListVM
            {
                Search = search,
                Status = status,
                Items = result.Items,
                Pagination = new AdminPaginationVM
                {
                    Controller = "Campaign",
                    Action = nameof(Index),
                    ItemLabel = "kampanya",
                    PageNumber = result.PageNumber,
                    PageSize = result.PageSize,
                    TotalCount = result.TotalCount,
                    Filters = new Dictionary<string, string?>
                    {
                        ["search"] = search,
                        ["status"] = status
                    }
                }
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> AddCampaign()
        {
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));
            var model = new CampaignCreateVM
            {
                Currencies = await GetCurrencyOptionsAsync()
            };

            model.Campaign.StartTime = new DateTime(localNow.Year, localNow.Month, localNow.Day, localNow.Hour, localNow.Minute, 0, DateTimeKind.Unspecified);

            if (model.Currencies.Count == 1)
            {
                model.Campaign.CurrencyId =int.Parse(model.Currencies[0].Value);
            }

            return PartialView("_PartialCreateCampaign", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCampaign([FromBody] CampaignCreateVM? model)
        {
            if (model?.Campaign == null)
                return BadRequest("Geçersiz kampanya bilgisi.");

            if (ModelState.IsValid)
            {
                try
                {
                    await _campaignService.CreateCampaignAsync(model.Campaign);
                    TempData["SuccessMessage"] = "Kampanya oluşturuldu.";
                    return Json(new
                    {
                        success = true,
                        redirectUrl = Url.Action(nameof(Index))
                    });
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                    {
                        var key = string.IsNullOrEmpty(error.PropertyName) ? string.Empty : $"Campaign.{error.PropertyName}";
                        ModelState.AddModelError(key, error.ErrorMessage);
                    }
                }
            }

            model.Currencies = await GetCurrencyOptionsAsync();
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_PartialCreateCampaign", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateCampaign(int id, string? search, string status = "all", int page = 1)
        {
            if (!ModelState.IsValid || id <= 0)
                return BadRequest("Geçersiz kampanya bilgisi.");

            try
            {
                await _campaignService.DeactivateCampaignAsync(id);
                TempData["SuccessMessage"] ="Kampanya pasife alındı. Mevcut fiyat kayıtları korundu.";

                return RedirectToAction(nameof(Index), new
                {
                    search,
                    status = IsValidStatus(status) ? status : "all",
                    page
                });
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        private async Task<List<SelectListItem>> GetCurrencyOptionsAsync()
        {
            var currencies = await _campaignService.GetCurrenciesAsync();
            return currencies.Select(currency => new SelectListItem
            {
                Value = currency.Id.ToString(),
                Text = currency.Code
            }).ToList();
        }

        private static bool IsValidStatus(string status)
        {
            return status is
                "all" or
                "current" or
                "scheduled" or
                "expired" or
                "inactive";
        }
    }
}
