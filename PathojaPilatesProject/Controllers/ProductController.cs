using BusinessLayer.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Product;
using PathojaPilatesProject.Models.Admin.Common;
using BusinessLayer.DTOs.Product.Admin;
using FluentValidation;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;

        public ProductController(IProductService productService, ICategoryService categoryService)
        {
            _productService = productService;
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? categoryId, string status = "all", int page = 1)
        {
            if (!ModelState.IsValid || (categoryId.HasValue && categoryId.Value <= 0))
            {
                return BadRequest("Geçersiz kategori bilgisi.");
            }

            status = status.Trim().ToLowerInvariant();

            if (status != "active" && status != "inactive" && status != "all")
            {
                return BadRequest("Geçersiz durum filtresi.");
            }

            bool? active = status switch
            {
                "active" => true,
                "inactive" => false,
                _ => null
            };

            var categories =await _categoryService.GetCategoriesWithLanguagesAsync();
            var result = await _productService.GetAdminProductListAsync(categoryId, active, page);
            var model = new ProductListVM
            {
                CategoryId = categoryId,
                Status = status,
                Items = result.Items,
                Categories = categories.Select(category =>
                    new SelectListItem
                    {
                        Value = category.Id.ToString(),
                        Text = category.Category_L.FirstOrDefault(l => l.Language?.Code == "TR")?.Name ?? $"Kategori #{category.Id}"
                    })
                    .OrderBy(c => c.Text)
                    .ToList(),

                Pagination = new AdminPaginationVM
                {
                    Controller = "Product",
                    ItemLabel = "paket",
                    PageNumber = result.PageNumber,
                    PageSize = result.PageSize,
                    TotalCount = result.TotalCount,
                    Filters = new Dictionary<string, string?>
                    {
                        ["categoryId"] = categoryId?.ToString(),
                        ["status"] = status
                    }
                }
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateProduct(int id, int? categoryId, string status = "all", int page = 1)
        {
            if (!ModelState.IsValid || id <= 0)
                return BadRequest("Geçersiz paket bilgisi.");

            if (status != "active" && status != "inactive" && status != "all")
            {
                return BadRequest("Geçersiz durum filtresi.");
            }

            try
            {
                await _productService.DeactivateProductAsync(id);
                TempData["SuccessMessage"] = "Paket pasife alındı.";
                return RedirectToAction(nameof(Index), new
                {
                    categoryId,
                    status,
                    page
                });
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpGet]
        public async Task<IActionResult> AddProduct(int? categoryId)
        {
            if (!ModelState.IsValid)
                return BadRequest("Geçersiz kategori bilgisi.");

            var model = new ProductCreateVM
            {
                Categories = await GetProductCategoryOptionsAsync()
            };

            if (categoryId.HasValue && model.Categories.Any(c => c.Value == categoryId.Value.ToString() && !c.Disabled))
            {
                model.Product.CategoryId = categoryId.Value;
            }

            model.Product.Features.Add(new ProductFeatureCreateDto());
            return PartialView("_PartialCreateProduct", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProduct(ProductCreateVM model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _productService.CreateProductAsync(model.Product);
                    TempData["SuccessMessage"] = "Paket oluşturuldu.";

                    return Json(new
                    {
                        success = true,
                        redirectUrl = Url.Action(nameof(Index), new
                        {
                            categoryId = model.Product.CategoryId,
                            status = "all",
                            page = 1
                        })
                    });
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                    {
                        var key = string.IsNullOrEmpty(error.PropertyName) ? string.Empty : $"Product.{error.PropertyName}";
                        ModelState.AddModelError(key, error.ErrorMessage);
                    }
                }
            }

            model.Categories = await GetProductCategoryOptionsAsync();
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_PartialCreateProduct", model);
        }

        [HttpGet]
        public async Task<IActionResult> EditProduct(int id)
        {
            if (id <= 0)
                return BadRequest();

            try
            {
                var product = await _productService.GetProductForUpdateAsync(id);
                if (product == null)
                    return NotFound();

                var model = new ProductUpdateVM
                {
                    Product = product,
                    Categories = await GetProductCategoryOptionsAsync(product.CategoryId)
                };

                return PartialView("_PartialUpdateProduct", model);
            }
            catch (ValidationException)
            {
                return BadRequest("Paket bilgileri hazırlanamadı.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(ProductUpdateVM model)
        {
            if (model.Product.Id <= 0)
                return BadRequest();

            if (ModelState.IsValid)
            {
                try
                {
                    await _productService.UpdateProductAsync(model.Product);
                    TempData["SuccessMessage"] = "Paket bilgileri güncellendi.";
                    return Json(new { success = true });
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                    {
                        var key = string.IsNullOrEmpty(error.PropertyName) ? string.Empty : $"Product.{error.PropertyName}";
                        ModelState.AddModelError(key, error.ErrorMessage);
                    }
                }
                catch (KeyNotFoundException)
                {
                    return NotFound();
                }
            }

            var current = await _productService.GetProductForUpdateAsync(model.Product.Id);

            if (current == null)
                return NotFound();

            model.Categories = await GetProductCategoryOptionsAsync(current.CategoryId);
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_PartialUpdateProduct", model);
        }

        private async Task<List<SelectListItem>> GetProductCategoryOptionsAsync(int? currentCategoryId = null)
        {
            var categories =await _categoryService.GetCategoriesWithLanguagesAsync();

            var parentIds = categories.Where(c => c.ParentCategoryId.HasValue).Select(c => c.ParentCategoryId!.Value).ToHashSet();

            return categories.Where(c => c.Active || c.Id == currentCategoryId).Select(category =>
                {
                    var name = category.Category_L
                        .FirstOrDefault(l => l.Language?.Code == "TR")?.Name
                        ?? $"Kategori #{category.Id}";

                    var isParent = parentIds.Contains(category.Id);

                    return new SelectListItem
                    {
                        Value = category.Id.ToString(),

                        Text = name
                            + (isParent ? " — Alt kategori seçiniz" : "")
                            + (!category.Active ? " (Pasif)" : ""),
                        Disabled = isParent
                    };
                })
                .OrderBy(c => c.Text)
                .ToList();
        }

        //private async Task<List<SelectListItem>> GetUpdateCategoryOptionsAsync(int currentCategoryId)
        //{
        //    var categories =await _categoryService.GetCategoriesWithLanguagesAsync();

        //    return categories
        //        .Where(c => c.Active || c.Id == currentCategoryId)
        //        .Select(c => new SelectListItem
        //        {
        //            Value = c.Id.ToString(),
        //            Text = (c.Category_L.FirstOrDefault(l => l.Language?.Code == "TR")?.Name ?? $"Kategori #{c.Id}") + (c.Active ? "" : " (Pasif)")
        //        })
        //        .OrderBy(c => c.Text)
        //        .ToList();
        //}

        //private async Task<List<SelectListItem>> GetCreateCategoryOptionsAsync()
        //{
        //    var categories = await _categoryService.GetCategoriesWithLanguagesAsync();
        //    return categories
        //        .Where(c => c.Active)
        //        .Select(c => new SelectListItem
        //        {
        //            Value = c.Id.ToString(),
        //            Text = c.Category_L.FirstOrDefault(l => l.Language?.Code == "TR")?.Name?? $"Kategori #{c.Id}"
        //        })
        //        .OrderBy(c => c.Text)
        //        .ToList();
        //}
    }
}

