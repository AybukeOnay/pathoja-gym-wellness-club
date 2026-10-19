using AutoMapper;
using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Member.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FluentValidation;
using PathojaPilatesProject.Services.Excel;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MemberController : Controller
    {
        private readonly IMemberService _memberService;
        private readonly IMemberExcelService _memberExcelService;

        public MemberController(IMemberService memberService, IMemberExcelService memberExcelService)
        {
            _memberService = memberService;
            _memberExcelService = memberExcelService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, bool? active, int page = 1)
        {
            if(!ModelState.IsValid) return BadRequest("Filtre veya sayfa değeri geçersiz");
            var model = await _memberService.GetMemberListAsync(search, active, page);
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

        [HttpGet]
        public async Task<IActionResult> ExportMembers(string? search, bool? active)
        {
            if (!ModelState.IsValid)
                return BadRequest("Geçersiz filtre bilgisi.");

            var members = await _memberService.GetMembersForExportAsync(search,active);
            var file = _memberExcelService.CreateMemberList(members);
            var fileName =
                $"Pathoja-Uyeler-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx";
            return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

    }
}
