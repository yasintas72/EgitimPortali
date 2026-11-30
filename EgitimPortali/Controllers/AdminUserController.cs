using System.Security.Claims;
using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using EgitimPortali.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminUserController : Controller
    {
        private readonly IGenericRepository<AppUser> _userRepository;
        private readonly IActivityLogService _logService;
        private static readonly string[] AllowedRoles = { "Admin", "Eğitmen", "Öğrenci" };

        public AdminUserController(
            IGenericRepository<AppUser> userRepository,
            IActivityLogService logService)
        {
            _userRepository = userRepository;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var id) ? id : 0;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _userRepository.GetAllAsync();
            ViewBag.CurrentUserId = GetCurrentUserId();
            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> CreateAjax(string fullName, string email, string password, string role)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return Json(new { success = false, message = "Ad Soyad, E-posta ve Şifre alanları zorunludur." });

            if (password.Trim().Length < 6)
                return Json(new { success = false, message = "Şifre en az 6 karakter olmalıdır." });

            if (!AllowedRoles.Contains(role))
                role = "Öğrenci";

            var normalizedEmail = email.Trim().ToLowerInvariant();
            var existing = await _userRepository.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
            if (existing != null)
                return Json(new { success = false, message = "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten var." });

            var user = new AppUser
            {
                FullName = fullName.Trim(),
                Email = email.Trim(),
                Password = PasswordHelper.HashPassword(password.Trim()),
                Role = role
            };

            await _userRepository.AddAsync(user);
            await _logService.LogAsync("Kullanıcı", "Ekleme", $"'{user.FullName}' ({user.Email}) kullanıcısı '{user.Role}' rolüyle eklendi.");

            return Json(new
            {
                success = true,
                data = new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email,
                    role = user.Role
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAjax(int id, string fullName, string email, string? password, string role)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
                return Json(new { success = false, message = "Ad Soyad ve E-posta alanları zorunludur." });

            var user = await _userRepository.GetByIdAsync(id);
            if (user == null)
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });

            if (!AllowedRoles.Contains(role))
                role = "Öğrenci";

            var currentUserId = GetCurrentUserId();
            if (id == currentUserId && role != "Admin")
                return Json(new { success = false, message = "Aktif oturumdaki kendi yönetici rolünüzü değiştiremezsiniz." });

            var normalizedEmail = email.Trim().ToLowerInvariant();
            var duplicate = await _userRepository.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail && u.Id != id);
            if (duplicate != null)
                return Json(new { success = false, message = "Bu e-posta adresi başka bir kullanıcı tarafından kullanılıyor." });

            var passwordChanged = false;
            if (!string.IsNullOrWhiteSpace(password))
            {
                if (password.Trim().Length < 6)
                    return Json(new { success = false, message = "Yeni şifre en az 6 karakter olmalıdır." });

                user.Password = PasswordHelper.HashPassword(password.Trim());
                passwordChanged = true;
            }

            user.FullName = fullName.Trim();
            user.Email = email.Trim();
            user.Role = role;

            await _userRepository.UpdateAsync(user);
            await _logService.LogAsync(
                "Kullanıcı",
                "Güncelleme",
                $"'{user.FullName}' ({user.Email}) kullanıcısı güncellendi (Rol: {user.Role}{(passwordChanged ? ", şifre yenilendi" : "")}).");

            return Json(new
            {
                success = true,
                data = new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email,
                    role = user.Role
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAjax(int id)
        {
            if (id == GetCurrentUserId())
                return Json(new { success = false, message = "Aktif oturumdaki kendi hesabınızı silemezsiniz." });

            var user = await _userRepository.GetByIdAsync(id);
            if (user != null)
            {
                await _userRepository.DeleteAsync(id);
                await _logService.LogAsync("Kullanıcı", "Silme", $"'{user.FullName}' ({user.Email}) kullanıcısı silindi.");
            }

            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userRepository.GetByIdAsync(GetCurrentUserId());
            if (user == null)
                return RedirectToAction("Login", "Account");

            var model = new ChangePasswordViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ChangePasswordViewModel model)
        {
            var user = await _userRepository.GetByIdAsync(GetCurrentUserId());
            if (user == null)
                return RedirectToAction("Login", "Account");

            model.Email = user.Email;
            model.Role = user.Role;

            var wantsPasswordChange = !string.IsNullOrWhiteSpace(model.NewPassword) ||
                                      !string.IsNullOrWhiteSpace(model.ConfirmNewPassword) ||
                                      !string.IsNullOrWhiteSpace(model.CurrentPassword);

            if (wantsPasswordChange)
            {
                if (!PasswordHelper.VerifyPassword(model.CurrentPassword ?? "", user.Password))
                    ModelState.AddModelError("CurrentPassword", "Mevcut şifreniz hatalı.");

                if (string.IsNullOrWhiteSpace(model.NewPassword) || model.NewPassword.Length < 6)
                    ModelState.AddModelError("NewPassword", "Yeni şifre en az 6 karakter olmalıdır.");

                if (model.NewPassword != model.ConfirmNewPassword)
                    ModelState.AddModelError("ConfirmNewPassword", "Yeni şifreler birbiriyle uyuşmuyor.");
            }

            if (!ModelState.IsValid)
                return View(model);

            user.FullName = model.FullName.Trim();
            if (wantsPasswordChange && !string.IsNullOrWhiteSpace(model.NewPassword))
            {
                user.Password = PasswordHelper.HashPassword(model.NewPassword.Trim());
            }

            await _userRepository.UpdateAsync(user);
            await _logService.LogAsync(
                "Hesap",
                "Güncelleme",
                wantsPasswordChange
                    ? $"'{user.FullName}' profil bilgilerini ve şifresini güncelledi."
                    : $"'{user.FullName}' profil bilgilerini güncelledi.",
                user.FullName);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            TempData["Success"] = wantsPasswordChange
                ? "Profil bilgileriniz ve şifreniz başarıyla güncellendi."
                : "Profil bilgileriniz güncellendi.";

            return RedirectToAction(nameof(Profile));
        }
    }
}