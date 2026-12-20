using BusinessLayer.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Product;
using PathojaPilatesProject.Models.Admin.Common;
using BusinessLayer.DTOs.Product.Admin;
using FluentValidation;
using System.Globalization;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly IBranchService _branchService;
        private readonly ICategoryAdminService _categoryAdminService;

        public ProductController(IProductService productService, ICategoryService categoryService, IBranchService branchService, ICategoryAdminService categoryAdminService)
        {
            _productService = productService;
            _categoryService = categoryService;
            _branchService = branchService;
            _categoryAdminService = categoryAdminService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? categoryId, string status = "all",int page = 1,int? branchId = null)
        {
            if (!ModelState.IsValid ||
                categoryId is <= 0 ||
                branchId is <= 0)
            {
                return BadRequest("Geçersiz filtre bilgisi.");
            }

            status = (status ?? "all").Trim().ToLowerInvariant();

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

            var branches = await _branchService.GetActiveBranchesAsync();

            if (branchId.HasValue && !branches.Any(branch => branch.Id == branchId.Value))
            {
                return BadRequest("Seçilen şube bulunamadı veya pasif.");
            }

            if (!branchId.HasValue)
            {
                var compare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
                branchId = branches.FirstOrDefault(branch => compare.IndexOf(branch.Name,"İncek", CompareOptions.IgnoreCase) >= 0 &&
                        compare.IndexOf(
                            branch.Name,
                            "Pilates",
                            CompareOptions.IgnoreCase) >= 0)
                    ?.Id;
            }

            var categories = (await _categoryService.GetCategoriesWithLanguagesAsync()).Where(category => category.Active).ToList();

            if (categoryId.HasValue &&
                !categories.Any(category => category.Id == categoryId.Value))
            {
                return RedirectToAction(nameof(Index), new
                {
                    branchId,
                    status
                });
            }
            var result = branchId.HasValue ? await _productService.GetAdminProductListAsync( categoryId, active, page, branchId)
                : new ProductListPageDto
                {
                    PageNumber = 1,
                    PageSize = 5,
                    TotalCount = 0,
                    Items = new()
                };

            var model = new ProductListVM
            {
                BranchId = branchId,
                CategoryId = categoryId,
                Status = status,
                Items = result.Items,
                Branches = branches.OrderBy(branch => branch.Name)
                    .Select(branch => new SelectListItem
                    {
                        Value = branch.Id.ToString(),
                        Text = branch.Name
                    })
                    .ToList(),

                Categories = categories.Select(category => new SelectListItem
                    {
                        Value = category.Id.ToString(),
                        Text = category.Category_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? $"Kategori #{category.Id}"
                    })
                    .OrderBy(category => category.Text)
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
                        ["branchId"] = branchId?.ToString(),
                        ["categoryId"] = categoryId?.ToString(),
                        ["status"] = status
                    }
                }
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateProduct(int id, int? categoryId, string status = "all", int page = 1, int? branchId = null)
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
                    page,
                    branchId
                });
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpGet]
        public async Task<IActionResult> AddProduct()
        {
            var model=new ProductCreateVM();
            await PopulateCreateOptions(model);
            model.Product.Features.Add(new ProductFeatureCreateDto());
            return PartialView("_PartialCreateProduct",model);
        }
        [HttpGet]
        public async Task<IActionResult> CategoriesForBranch(int branchId)
        {
            if(!ModelState.IsValid || branchId<=0)return BadRequest();
            var branches=await _branchService.GetActiveBranchesAsync();
            if(!branches.Any(b=>b.Id==branchId))return BadRequest();
            return Json(await _categoryAdminService.GetPackageCategoryOptionsAsync(branchId));
        }
        [HttpPost,ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProduct(ProductCreateVM model)
        {
            if(ModelState.IsValid){
                try{
                    await _productService.CreateProductAsync(model.Product);
                    TempData["SuccessMessage"]="Paket oluşturuldu.";
                    return Json(new{success=true,redirectUrl=Url.Action(nameof(Index),new{branchId=model.Product.BranchId,categoryId=model.Product.CategoryId,status="all",page=1})});
                }catch(ValidationException e){foreach(var error in e.Errors)ModelState.AddModelError(string.IsNullOrEmpty(error.PropertyName)?"":"Product."+error.PropertyName,error.ErrorMessage);}
            }
            await PopulateCreateOptions(model);
            Response.StatusCode=422;return PartialView("_PartialCreateProduct",model);
        }
        private async Task PopulateCreateOptions(ProductCreateVM model)
        {
            model.Branches=(await _branchService.GetActiveBranchesAsync()).OrderBy(b=>b.Name).Select(b=>new SelectListItem(b.Name,b.Id.ToString())).ToList();
            model.Categories=model.Branches.Any(b=>b.Value==model.Product.BranchId.ToString())
                ?(await _categoryAdminService.GetPackageCategoryOptionsAsync(model.Product.BranchId)).Select(c=>new SelectListItem(c.Text,c.Id.ToString())).ToList():new();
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

    }
}
