using System.Security.Claims;
using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using EgitimPortali.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace EgitimPortali.Controllers
{
    public class AccountController : Controller
    {
        private readonly IGenericRepository<AppUser> _userRepository;
        private readonly IActivityLogService _logService;

        public AccountController(
            IGenericRepository<AppUser> userRepository,
            IActivityLogService logService)
        {
            _userRepository = userRepository;
            _logService = logService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return User.IsInRole("Admin")
                    ? RedirectToAction("Index", "Admin")
                    : RedirectToAction("StudentPortal", "Home");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var loginInput = model.Email.Trim().ToLower();

            var user = await _userRepository.FirstOrDefaultAsync(u => u.Email.ToLower() == loginInput)
                       ?? await _userRepository.FirstOrDefaultAsync(u => u.Email.ToLower().StartsWith(loginInput + "@"));

            if (user == null || !PasswordHelper.VerifyPassword(model.Password, user.Password))
            {
                ViewBag.Error = "Kullanıcı adı/e-posta veya şifre hatalı.";
                return View(model);
            }

            if (!PasswordHelper.IsHashed(user.Password))
            {
                user.Password = PasswordHelper.HashPassword(model.Password);
                await _userRepository.UpdateAsync(user);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe
            };

            if (model.RememberMe)
            {
                authProperties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14);
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                authProperties);

            await _logService.LogAsync("Hesap", "Giriş", $"{user.FullName} ({user.Role}) sisteme giriş yaptı.", user.FullName);

            if (user.Role == "Admin")
                return RedirectToAction("Index", "Admin");

            return RedirectToAction("StudentPortal", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return User.IsInRole("Admin")
                    ? RedirectToAction("Index", "Admin")
                    : RedirectToAction("StudentPortal", "Home");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var normalizedEmail = model.Email.Trim().ToLower();
            var existingUser = await _userRepository.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "Bu e-posta adresi ile zaten bir hesap kayıtlı.");
                return View(model);
            }

            var newUser = new AppUser
            {
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                Password = PasswordHelper.HashPassword(model.Password.Trim()),
                Role = "Öğrenci"
            };

            await _userRepository.AddAsync(newUser);
            await _logService.LogAsync("Hesap", "Kayıt", $"Yeni öğrenci kaydı oluşturuldu: {newUser.FullName} ({newUser.Email}).", newUser.FullName);

            TempData["RegisterSuccess"] = "Kaydınız oluşturuldu. Hesabınızla giriş yapabilirsiniz.";
            return RedirectToAction(nameof(Login));
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}