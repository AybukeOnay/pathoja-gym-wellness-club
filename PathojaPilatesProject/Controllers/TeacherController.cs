using AutoMapper;
using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Teacher;
using BusinessLayer.ValidationRules.Teacher;
using EntityLayer.Concrete;
using PathojaPilatesProject.Models.Admin.Common;
using PathojaPilatesProject.Models.Admin.Teacher;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Teacher;
using System.Globalization;
using FluentValidation;


namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TeacherController : Controller
    {
        private readonly ITeacherService _teacherService;
        private readonly ICategoryService _categoryService;
        private readonly IBranchService _branchService;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<TeacherController> _logger;

        public TeacherController(ITeacherService teacherService, ICategoryService categoryService, IBranchService branchService,IMapper mapper, IWebHostEnvironment environment,ILogger<TeacherController> logger)
        {
            _teacherService = teacherService;
            _categoryService = categoryService;
            _branchService = branchService;
            _mapper = mapper;
            _environment = environment;
            _logger = logger;
        }

        //ADMIN
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string status = "active",int page = 1)
        {
            search = search?.Trim();
            status = (status ?? "active").Trim().ToLowerInvariant();

            if (!ModelState.IsValid ||
                search?.Length > 100 ||
                status is not ("active" or "inactive" or "all"))
            {
                return BadRequest("Geçersiz filtre bilgisi.");
            }

            bool? active = status switch
            {
                "active" => true,
                "inactive" => false,
                _ => null
            };

            const int pageSize = 10;

            var result = await _teacherService.GetAdminTeacherListAsync(
                search,
                active,
                page,
                pageSize);

            var model = new TeacherListVM
            {
                Search = search,
                Status = status,
                Items = result.Items,

                Pagination = new AdminPaginationVM
                {
                    Controller = "Teacher",
                    Action = nameof(Index),
                    ItemLabel = "eğitmen",
                    PageNumber = result.PageNumber,
                    PageSize = pageSize,
                    TotalCount = result.TotalCount,

                    Filters = new Dictionary<string, string?>
                    {
                        ["search"] = search,
                        ["status"] = status
                    }
                }
            };

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                Response.Headers["X-Teacher-List"] = "1";
                return PartialView("_PartialTeacherList", model);
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> AddTeacher()
        {
            var vm = new TeacherAddVM();
            await FillTeacherAddOptionsAsync(vm);

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(4 * 1024 * 1024)]
        public async Task<IActionResult> AddTeacher(TeacherAddVM vm)
        {
            vm.Teacher ??= new TeacherAddDto();
            vm.Teacher.Image = null;

            string? savedImage = null;
            var saved = false;

            if (ModelState.IsValid)
            {
                try
                {
                    if (vm.Teacher.ImageFile != null)
                    {
                        savedImage = await SaveTeacherImageAsync(vm.Teacher.ImageFile);
                        vm.Teacher.Image = savedImage;
                    }

                    await _teacherService.AddTeacherAsync(vm.Teacher);
                    saved = true;
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                    {
                        var key = string.IsNullOrEmpty(error.PropertyName)
                            ? string.Empty
                            : $"Teacher.{error.PropertyName}";

                        ModelState.AddModelError(key, error.ErrorMessage);
                    }
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Eğitmen kaydı oluşturulamadı.");

                    ModelState.AddModelError(
                        string.Empty,
                        "Kayıt oluşturulamadı. Bilgileri kontrol edip tekrar deneyiniz.");
                }
            }

            if (saved)
            {
                TempData["SuccessMessage"] = "Eğitmen oluşturuldu.";
                return RedirectToAction(nameof(Index));
            }

            DeleteTeacherImage(savedImage);

            vm.Teacher.Image = null;
            vm.Teacher.ImageFile = null;

            vm.Teacher.Password = string.Empty;
            ModelState.SetModelValue("Teacher.Password", string.Empty, string.Empty);

            await FillTeacherAddOptionsAsync(vm);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> EditTeacher(int id)
        {
            var teacher = await _teacherService.GetTeacherForUpdateAsync(id);
            if (teacher == null)
                return NotFound();

            var vm = _mapper.Map<TeacherEditVM>(teacher);
            return await RenderTeacherEditAsync(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTeacher(TeacherEditVM vm)
        {
            if (vm.Id <= 0)
                return BadRequest();

            if (ModelState.IsValid)
            {
                try
                {
                    var dto = _mapper.Map<TeacherUpdateDto>(vm);
                    await _teacherService.UpdateTeacherAsync(dto);

                    TempData["SuccessMessage"] = "Eğitmen bilgileri güncellendi.";
                    return Json(new { success = true });
                }
                catch (KeyNotFoundException)
                {
                    return NotFound();
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                        ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
            }

            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return await RenderTeacherEditAsync(vm);
        }

        // EKLENEN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetTeacherActive(
            int id,
            bool? active,
            string? search,
            string status = "active",
            int page = 1)
        {
            status = (status ?? "active").Trim().ToLowerInvariant();

            if (!ModelState.IsValid ||
                id <= 0 ||
                !active.HasValue ||
                search?.Length > 100 ||
                status is not ("active" or "inactive" or "all"))
            {
                return BadRequest("Geçersiz işlem bilgisi.");
            }

            try
            {
                await _teacherService.SetTeacherActiveAsync(id, active.Value);

                TempData["SuccessMessage"] = active.Value
                    ? "Eğitmen aktif hale getirildi."
                    : "Eğitmen pasife alındı.";

                return RedirectToAction(nameof(Index), new
                {
                    search,
                    status,
                    page
                });
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        private async Task<IActionResult> RenderTeacherEditAsync(TeacherEditVM vm)
        {
            var categories = await _categoryService.GetCategoriesWithLanguagesAsync();
            var branches = await _branchService.GetAllAsync();

            ViewBag.Categories = categories.Where(c=>c.Active&&!categories.Any(child=>child.ParentCategoryId==c.Id)).Select(category => new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = (category.Category_L
                    .FirstOrDefault(localized => localized.Language?.Code == "TR")
                    ?.Name ?? $"Kategori #{category.Id}") + (category.Active ? "" : " (Pasif)")
            }).OrderBy(option => option.Text).ToList();

            ViewBag.Branches = branches.Select(branch => new SelectListItem
            {
                Value = branch.Id.ToString(),
                Text = branch.Name + (branch.Active ? "" : " (Pasif)")
            }).OrderBy(option => option.Text).ToList();

            return PartialView("_PartialEditTeacher", vm);
        }

        private async Task FillTeacherAddOptionsAsync(TeacherAddVM vm)
        {
            var categories = await _categoryService.GetCategoriesWithLanguagesAsync();
            var branches = await _branchService.GetAllAsync();

            var names = categories.ToDictionary(category => category.Id,category => category.Category_L.FirstOrDefault(localized => localized.Language?.Code == "TR") ?.Name);

            vm.CategoryList = categories
                .Where(category =>
                    category.Active && !categories.Any(child=>child.ParentCategoryId==category.Id) &&
                    !string.IsNullOrWhiteSpace(names[category.Id]))
                .Select(category =>
                {
                    var name = names[category.Id]!;
                    if (category.ParentCategoryId.HasValue && names.TryGetValue(category.ParentCategoryId.Value, out var parentName) && !string.IsNullOrWhiteSpace(parentName))
                    {
                        name = $"{parentName} / {name}";
                    }

                    return new SelectListItem
                    {
                        Value = category.Id.ToString(),
                        Text = name
                    };
                })
                .OrderBy(option => option.Text)
                .ToList();

            vm.BranchList = branches
                .Where(branch => branch.Active)
                .OrderBy(branch => branch.Name)
                .Select(branch => new SelectListItem
                {
                    Value = branch.Id.ToString(),
                    Text = branch.Name
                })
                .ToList();
        }

        private async Task<string> SaveTeacherImageAsync(IFormFile file)
        {
            if (file.Length < 12 || file.Length > 2 * 1024 * 1024)
                throw TeacherImageValidation("Fotoğraf boyutu geçersiz. En fazla 2 MB seçiniz.");

            var header = new byte[12];

            await using (var input = file.OpenReadStream())
            {
                await input.ReadExactlyAsync(header);
            }

            string? extension = null;

            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                extension = ".jpg";
            }
            else if (header.Take(8).SequenceEqual(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            {
                extension = ".png";
            }
            else if (
                System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" &&
                System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP")
            {
                extension = ".webp";
            }

            if (extension == null)
                throw TeacherImageValidation("Dosya JPG, PNG veya WEBP fotoğrafı olmalıdır.");

            var fileName = Guid.NewGuid().ToString("N") + extension;
            var relativePath = "/images/teachers/" + fileName;
            var directory = Path.Combine(_environment.WebRootPath, "images", "teachers");

            Directory.CreateDirectory(directory);

            var fullPath = Path.Combine(directory, fileName);
            var created = false;

            try
            {
                await using var output = new FileStream(fullPath, FileMode.CreateNew);
                created = true;

                await file.CopyToAsync(output);
                return relativePath;
            }
            catch
            {
                if (created)
                    DeleteTeacherImage(relativePath);

                throw;
            }
        }

        private void DeleteTeacherImage(string? relativePath)
        {
            const string prefix = "/images/teachers/";
            if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.StartsWith(prefix, StringComparison.Ordinal))
                return;

            var fileName = relativePath[prefix.Length..];

            if (fileName != Path.GetFileName(fileName) || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _))
                return;

            var fullPath = Path.Combine(_environment.WebRootPath, "images", "teachers", fileName);

            try
            {
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "Yeni eğitmen fotoğrafı temizlenemedi.");
            }
        }

        private static ValidationException TeacherImageValidation(string message)
        {
            return new ValidationException(new[]
            {
            new FluentValidation.Results.ValidationFailure("ImageFile", message)
                });
        }

        //WEBSITE
        [AllowAnonymous]
        [HttpGet("/ekibimiz", Name = "Ekibimiz")]
        public async Task<IActionResult> ListTeacher()
        {
            var teacherDtos = await _teacherService.GetTeacherListForWebsiteAsync();
            var model = _mapper.Map<List<TeacherCardVM>>(teacherDtos);

            var tr = StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: true);

            var priorityNames = new HashSet<string>(new[] { "Furkan KURT", "Özge Nur ÖZKAYA" }, tr);

            var pinned = model
                .Where(x => priorityNames.Contains(x.FullName))
                .OrderBy(x => x.FullName, tr) // kendi aralarında sıralansın
                .ToList();

            var others = model
                .Where(x => !priorityNames.Contains(x.FullName))
                .OrderBy(x => x.FullName, tr)
                .ToList();

            model = pinned.Concat(others).ToList();

            return View(model);
        }

        [AllowAnonymous]
        [HttpGet("/Teacher/ListTeacher")]
        public IActionResult LegacyTeacherListUrl()
        {
            return RedirectPermanent("/ekibimiz");
        }
    }
}
