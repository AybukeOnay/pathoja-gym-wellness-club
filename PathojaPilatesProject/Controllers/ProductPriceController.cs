using BusinessLayer.Abstract;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PathojaPilatesProject.Models.Admin.Common;
using PathojaPilatesProject.Models.Admin.ProductPrice;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductPriceController : Controller
    {
        private readonly IProductPriceService _productPriceService;

        public ProductPriceController(IProductPriceService productPriceService)
        {
            _productPriceService = productPriceService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int productId, int page = 1, int? branchId = null, int? featureId = null, bool showInactive = false, DateOnly? date = null)
        {
            if (!ModelState.IsValid || productId <= 0 || branchId is <= 0)
                return BadRequest("Geçersiz paket bilgisi.");

            var result = await _productPriceService.GetAdminPriceListAsync(productId, page, branchId, featureId,showInactive,date);

            if (result == null)
                return NotFound();

            var model = new ProductPriceListVM
            {
                BranchId = branchId,
                Prices = result,
                Pagination = new AdminPaginationVM
                {
                    Controller = "ProductPrice",
                    Action = nameof(Index),
                    ItemLabel = "fiyat kaydı",
                    PageNumber = result.PageNumber,
                    PageSize = result.PageSize,
                    TotalCount = result.TotalCount,
                    Filters = new Dictionary<string, string?>
                    {
                        ["productId"] = productId.ToString(),
                        ["branchId"] = branchId?.ToString()
                    }
                }
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> AddPrice(int productId, int? branchId = null)
        {
            if (!ModelState.IsValid || productId <= 0 || branchId is <= 0)
                return BadRequest("Geçersiz paket bilgisi.");

            var options = await _productPriceService.GetCreateOptionsAsync(productId);

            if (options == null)
                return NotFound();

            ViewData["BranchId"] = branchId;
            if (branchId.HasValue)
            {
                options.Branches = options.Branches.Where(branch => branch.Id == branchId.Value).ToList();
                if (options.Branches.Count == 0)
                    return BadRequest("Bu kategori seçilen şubede sunulmuyor.");
            }

            if (!options.CanDefinePrice)
                return BadRequest("Bu paket için fiyat tanımlanamıyor.");

            var model = new TeacherListVM
            {
                Price = new()
                {
                    ProductId = productId
                },
                Options = options
            };

            if (options.Features.Count == 1)
                model.Price.ProductFeatureId = options.Features[0].Id;

            if (options.Branches.Count == 1)
                model.Price.BranchId = options.Branches[0].Id;

            if (options.Currencies.Count == 1)
                model.Price.CurrencyId = options.Currencies[0].Id;

            return PartialView("_PartialCreatePrice", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPrice([FromBody] TeacherListVM? model, [FromQuery] int? branchId = null)
        {
            if (model?.Price == null || model.Price.ProductId <= 0)
                return BadRequest("Geçersiz paket bilgisi.");

            ViewData["BranchId"] = branchId;
            if (branchId is <= 0) return BadRequest("Geçersiz şube bilgisi.");
            if (branchId.HasValue && model.Price.BranchId != branchId.Value)
                ModelState.AddModelError("Price.BranchId", "Fiyat, seçilen şube için tanımlanmalıdır.");

            if (ModelState.IsValid)
            {
                try
                {
                    await _productPriceService.CreatePriceAsync(model.Price);
                    TempData["SuccessMessage"] = "Yeni fiyat kaydedildi.";

                    return Json(new
                    {
                        success = true,
                        redirectUrl = Url.Action(nameof(Index), new
                        {
                            productId = model.Price.ProductId,
                            branchId = model.Price.BranchId,
                            page = 1
                        })
                    });
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                    {
                        var key = string.IsNullOrEmpty(error.PropertyName)? string.Empty : $"Price.{error.PropertyName}";
                        ModelState.AddModelError(key, error.ErrorMessage);
                    }
                }
            }

            var options = await _productPriceService.GetCreateOptionsAsync(model.Price.ProductId);

            if (options == null)
                return NotFound();

            if (branchId.HasValue)
                options.Branches = options.Branches.Where(branch => branch.Id == branchId.Value).ToList();

            model.Options = options;
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_PartialCreatePrice", model);
        }
    }
}
