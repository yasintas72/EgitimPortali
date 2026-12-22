using AutoMapper;
using EgitimPortali.Data;
using EgitimPortali.Models;
using EgitimPortali.Services;
using EgitimPortali.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IActivityLogService _logService;
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;

        public AccountController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IActivityLogService logService,
            AppDbContext context,
            IMapper mapper)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logService = logService;
            _context = context;
            _mapper = mapper;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return User.IsInRole("Admin")
                    ? RedirectToAction("Index", "Admin")
                    : RedirectToAction("StudentPortal", "Home");
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            var loginInput = model.Email.Trim();

            var user = await _userManager.FindByEmailAsync(loginInput)
                       ?? await _userManager.FindByNameAsync(loginInput);

            if (user == null)
            {
                ViewBag.Error = "Kullanıcı adı/e-posta veya şifre hatalı.";
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                isPersistent: model.RememberMe,
                lockoutOnFailure: false);

            if (!result.Succeeded)
            {
                ViewBag.Error = "Kullanıcı adı/e-posta veya şifre hatalı.";
                return View(model);
            }

            var roles = await _userManager.GetRolesAsync(user);
            var roleText = roles.FirstOrDefault() ?? "Student";

            await _logService.LogAsync("Hesap", "Giriş", $"{user.FullName} ({roleText}) sisteme giriş yaptı.", user.FullName);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (roles.Contains("Admin"))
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

            var email = model.Email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "Bu e-posta adresi ile zaten bir hesap kayıtlı.");
                return View(model);
            }

            var newUser = _mapper.Map<AppUser>(model);

            var createResult = await _userManager.CreateAsync(newUser, model.Password.Trim());

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            await _userManager.AddToRoleAsync(newUser, "Student");
            await _logService.LogAsync("Hesap", "Kayıt", $"Yeni öğrenci kaydı oluşturuldu: {newUser.FullName} ({newUser.Email}).", newUser.FullName);

            TempData["RegisterSuccess"] = "Kaydınız oluşturuldu. Hesabınızla giriş yapabilirsiniz.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction(nameof(Login));

            var roles = await _userManager.GetRolesAsync(user);
            var enrolledCount = await _context.CourseEnrollments.CountAsync(e => e.UserId == user.Id);
            var completedLessonsCount = await _context.LessonProgresses.CountAsync(p => p.UserId == user.Id && p.IsCompleted);
            var reviewCount = await _context.CourseReviews.CountAsync(r => r.UserId == user.Id);

            ViewBag.UserRoles = roles;
            ViewBag.EnrolledCount = enrolledCount;
            ViewBag.CompletedLessonsCount = completedLessonsCount;
            ViewBag.ReviewCount = reviewCount;

            return View(user);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string fullName, string? phoneNumber)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction(nameof(Login));

            var cleanedName = (fullName ?? string.Empty).Trim();
            var cleanedPhone = (phoneNumber ?? string.Empty).Trim();

            if (cleanedName.Length < 2 || cleanedName.Length > 100)
            {
                TempData["ProfileError"] = "Ad Soyad alanı 2 ile 100 karakter arasında olmalıdır.";
                return RedirectToAction(nameof(Profile));
            }

            user.FullName = cleanedName;
            user.PhoneNumber = string.IsNullOrWhiteSpace(cleanedPhone) ? null : cleanedPhone;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                TempData["ProfileError"] = string.Join(" ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Profile));
            }

            await _signInManager.RefreshSignInAsync(user);
            await _logService.LogAsync("Hesap", "Profil Güncelleme", $"{user.FullName} profil bilgilerini güncelledi.", user.FullName);

            TempData["ProfileSuccess"] = "Profil bilgileriniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction(nameof(Login));

            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                TempData["PasswordError"] = "Lütfen tüm şifre alanlarını doldurun.";
                return RedirectToAction(nameof(Profile));
            }

            if (newPassword != confirmPassword)
            {
                TempData["PasswordError"] = "Yeni şifre ile şifre tekrarı birbiriyle eşleşmiyor.";
                return RedirectToAction(nameof(Profile));
            }

            if (currentPassword == newPassword)
            {
                TempData["PasswordError"] = "Yeni şifreniz mevcut şifrenizle aynı olamaz.";
                return RedirectToAction(nameof(Profile));
            }

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
            {
                var errorMessages = result.Errors.Select(e => e.Code switch
                {
                    "PasswordMismatch" => "Mevcut şifreniz hatalı.",
                    "PasswordTooShort" => "Yeni şifreniz minimum uzunluk kuralını karşılamıyor.",
                    "PasswordRequiresDigit" => "Yeni şifreniz en az bir rakam içermelidir.",
                    "PasswordRequiresLower" => "Yeni şifreniz en az bir küçük harf içermelidir.",
                    "PasswordRequiresUpper" => "Yeni şifreniz en az bir büyük harf içermelidir.",
                    "PasswordRequiresNonAlphanumeric" => "Yeni şifreniz en az bir özel karakter içermelidir.",
                    _ => e.Description
                });

                TempData["PasswordError"] = string.Join(" ", errorMessages);
                return RedirectToAction(nameof(Profile));
            }

            await _signInManager.RefreshSignInAsync(user);
            await _logService.LogAsync("Hesap", "Şifre Değişikliği", $"{user.FullName} hesap şifresini güncelledi.", user.FullName);

            TempData["PasswordSuccess"] = "Şifreniz başarıyla değiştirildi.";
            return RedirectToAction(nameof(Profile));
        }

        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}