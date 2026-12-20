using AutoMapper;
using BusinessLayer.Abstract;
using BusinessLayer.DTOs.User;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using PathojaPilatesProject.Models.WebSite.Register;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace PathojaPilatesProject.Controllers
{
    public class LoginController : Controller
    {
        private readonly IUserService _userService;
        private readonly IMapper _mapper;
        private readonly ITeacherService _teacherService;

        public LoginController(IUserService userService, IMapper mapper,ITeacherService teacherService)
        {
            _userService = userService;
            _mapper = mapper;
            _teacherService = teacherService;
        }

        //Yeni Kayıt
        [HttpGet]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SignUp(SignUpVM model)
        {

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                // VM → DTO dönüşümü (UI Mapping)
                var dto = _mapper.Map<SignUpDto>(model);

                // Manager → Entity mapping & eklemeler
                await _userService.AddUserAsync(dto);

                TempData["SuccessMessage"] = "Kayıt işleminiz başarıyla tamamlandı";
                return RedirectToAction("Index","Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }
        
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var dto = _mapper.Map<LoginDto>(model); 
            var checkUser = await _userService.CheckUserAsync(dto.Email, dto.Password);

            if (!checkUser)
            {
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return View(model);
            }

            var user = await _userService.GetByEmailAsync(dto.Email);
            if (user == null || !user.Active)
            {
                ModelState.AddModelError(string.Empty, "Hesap pasif veya bulunamadı.");
                return View(model);
            }


            string roleName = user.UserRoleId switch
            {
                1 => "Admin",
                2 => "Teacher",
                _ => "Member"
            };

            if (roleName == "Teacher")
            {
                var teacherId = await _teacherService.GetActiveTeacherIdByUserIdAsync(user.Id);

                if (!teacherId.HasValue)
                {
                    ModelState.AddModelError(string.Empty,"Aktif eğitmen kaydınız bulunmuyor.");
                    return View(model);
                }
            }

            var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Mail),
                    new Claim(ClaimTypes.Name, $"{user.Name} {user.LastName}".Trim()),
                    new Claim(ClaimTypes.Role, roleName)
                };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,principal,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14),
                    AllowRefresh = true
                });

            if (roleName == "Admin")
                return RedirectToAction("Index", "Institution");

            if (roleName == "Teacher")
                return RedirectToAction("Index", "TeacherLesson");

            if (roleName == "Member")
                return RedirectToAction("Index", "Profile");

            return RedirectToAction("Index", "Home");
        }

        [Authorize]                                
        [HttpPost]
        [ValidateAntiForgeryToken]                  
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Denied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
    }
}
