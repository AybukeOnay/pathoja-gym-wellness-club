using AutoMapper;
using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Member.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FluentValidation;
using PathojaPilatesProject.Services.Excel;
using PathojaPilatesProject.Models.Admin.Member;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin,Teacher")]
    [ServiceFilter(typeof(PathojaPilatesProject.Filters.MemberTeacherAccessFilter))]
    public class MemberController : Controller
    {
        private readonly IMemberService _memberService;
        private readonly IMemberExcelService _memberExcelService;
        private readonly ILogger<MemberController> _logger;

        public MemberController(IMemberService memberService, IMemberExcelService memberExcelService, ILogger<MemberController> logger)
        {
            _memberService = memberService;
            _memberExcelService = memberExcelService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, bool? active, int page = 1, bool showInactive=false,int pageSize=5,[FromQuery] DataAccessLayer.Models.MemberListFilter? filter=null)
        {
            if(!ModelState.IsValid) return BadRequest("Filtre veya sayfa değeri geçersiz");
            if(pageSize is not (5 or 30 or 50)||filter?.CategoryId is <=0||filter?.BranchId is <=0||filter?.PackageState is not (null or "" or "all" or "active" or "low" or "none"))return BadRequest("Geçersiz filtre.");
            active=showInactive||active==false?null:true;
            var model = await _memberService.GetMemberListAsync(search, active, page,pageSize,filter);
            if(!User.IsInRole("Admin"))foreach(var member in model.Items)member.Packages.Clear();
            return View(model);
        }

        [HttpGet]
        public IActionResult AddMember()
        {
            return View(new MemberCreateDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMember(MemberCreateDto model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                await _memberService.CreateMemberAsync(model);

                TempData["SuccessMessage"] = "Üye kaydı oluşturuldu.";

                return RedirectToAction(nameof(Index));
            }
            catch (ValidationException exception)
            {
                foreach (var error in exception.Errors)
                {
                    ModelState.AddModelError(
                        error.PropertyName,
                        error.ErrorMessage);
                }

                return View(model);
            }
        }

        [Authorize(Roles="Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateMember(int id, string? search, bool? active, int page = 1)
        {
            if (!ModelState.IsValid || id <= 0)
                return BadRequest("Geçersiz üye bilgisi.");

            try
            {
                await _memberService.DeactivateMemberAsync(id);

                TempData["SuccessMessage"] = "Üye pasife alındı.";

                return RedirectToAction(nameof(Index), new
                {
                    search,
                    active,
                    page
                });
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditMember(int id)
        {
            if (id <= 0)
                return BadRequest();

            var model = await _memberService.GetMemberForUpdateAsync(id);

            if (model == null)
                return NotFound();

            return PartialView("_PartialUpdateMember", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMember(MemberUpdateDto model)
        {
            if(!User.IsInRole("Admin")){var original=await _memberService.GetMemberForUpdateAsync(model.Id);if(original==null)return NotFound();model.Active=original.Active;model.RegistrationSource=original.RegistrationSource;ModelState.Remove(nameof(model.Active));ModelState.Remove(nameof(model.RegistrationSource));}
            if (model.Id <= 0)
                return BadRequest("Geçersiz üye bilgisi.");

            if (!ModelState.IsValid)
            {
                Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
                return PartialView("_PartialUpdateMember", model);
            }

            try
            {
                await _memberService.UpdateMemberAsync(model);
                TempData["SuccessMessage"] = "Üye bilgileri güncellendi.";
                return Json(new { success = true });
            }
            catch (ValidationException exception)
            {
                foreach (var error in exception.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }

                Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
                return PartialView("_PartialUpdateMember", model);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [Authorize(Roles="Admin")]
        [HttpGet]
        public async Task<IActionResult> ExportMembers(string? search, bool? active,[FromQuery] DataAccessLayer.Models.MemberListFilter? filter=null)
        {
            if (!ModelState.IsValid)
                return BadRequest("Geçersiz filtre bilgisi.");

            var members = await _memberService.GetMembersForExportAsync(search,active,filter);
            var file = _memberExcelService.CreateMemberList(members);
            var fileName =
                $"Pathoja-Uyeler-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx";
            return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        [Authorize(Roles="Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickCreate(MemberQuickCreateVM model)
        {
            if (!ModelState.IsValid)
            {
                return UnprocessableEntity(new
                {
                    errors = ModelState.Values
                        .SelectMany(value => value.Errors)
                        .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                            ? "Üye bilgilerini kontrol ediniz."
                            : error.ErrorMessage)
                        .Distinct()
                        .ToArray()
                });
            }

            try
            {
                var matches = await _memberService.GetSameNameMembersAsync(
                    model.Member);

                if (matches.Any() && !model.ConfirmDifferentPerson)
                {
                    return Json(new
                    {
                        requiresConfirmation = true,

                        matches = matches.Select(member => new
                        {
                            id = member.Id,
                            name = $"{member.Name} {member.LastName}".Trim(),
                            phone = member.PhoneNumber,
                            mail = member.Mail,
                            active = member.Active,
                            text = GetQuickMemberText(member)
                        })
                    });
                }

                var memberId = await _memberService.CreateMemberAsync(model.Member);

                return Json(new
                {
                    success = true,
                    member = new
                    {
                        id = memberId,
                        text = GetQuickMemberText(new MemberListDto
                        {
                            Id = memberId,
                            Name = model.Member.Name.Trim(),
                            LastName = model.Member.LastName.Trim(),
                            PhoneNumber = model.Member.PhoneNumber?.Trim(),
                            Mail = model.Member.Mail?.Trim(),
                            Active = true
                        })
                    }
                });
            }
            catch (ValidationException exception)
            {
                return UnprocessableEntity(new
                {
                    errors = exception.Errors
                        .Select(error => error.ErrorMessage)
                        .Distinct()
                        .ToArray()
                });
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Hızlı üye kaydı oluşturulamadı.");

                return StatusCode(500, new
                {
                    message = "Üye kaydı tamamlanamadı. Tekrar denemeden önce mevcut üyeleri kontrol ediniz."
                });
            }
        }

        private static string GetQuickMemberText(MemberListDto member)
        {
            var contact = !string.IsNullOrWhiteSpace(member.PhoneNumber) ? member.PhoneNumber : member.Mail;

            return $"{member.Name} {member.LastName}".Trim() + (string.IsNullOrWhiteSpace(contact) ? "" : $" · {contact}");
        }
    }
}
