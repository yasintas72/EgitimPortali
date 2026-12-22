using System.Security.Claims;
using EgitimPortali.Models;
using EgitimPortali.Services;
using EgitimPortali.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminUserController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IActivityLogService _logService;

        public AdminUserController(
            UserManager<AppUser> userManager,
            RoleManager<AppRole> roleManager,
            SignInManager<AppUser> signInManager,
            IActivityLogService logService)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var id) ? id : 0;
        }

        private async Task EnsureRoleExistsAsync(string roleName)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new AppRole { Name = roleName });
            }
        }

        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();
            var userRoles = new Dictionary<int, string>();

            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                userRoles[u.Id] = roles.FirstOrDefault() ?? "Student";
            }

            ViewBag.CurrentUserId = GetCurrentUserId();
            ViewBag.UserRoles = userRoles;
            ViewBag.Roles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();
            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> CreateAjax(string fullName, string email, string password, string role)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return Json(new { success = false, message = "Ad Soyad, E-posta ve Şifre alanları zorunludur." });

            if (password.Trim().Length < 6)
                return Json(new { success = false, message = "Şifre en az 6 karakter olmalıdır." });

            if (string.IsNullOrWhiteSpace(role) || !await _roleManager.RoleExistsAsync(role))
                role = "Student";

            var cleanEmail = email.Trim();
            var existing = await _userManager.FindByEmailAsync(cleanEmail);
            if (existing != null)
                return Json(new { success = false, message = "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten var." });

            var user = new AppUser
            {
                FullName = fullName.Trim(),
                UserName = cleanEmail,
                Email = cleanEmail,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, password.Trim());
            if (!createResult.Succeeded)
            {
                var errorMsg = string.Join(" ", createResult.Errors.Select(e => e.Description));
                return Json(new { success = false, message = errorMsg });
            }

            await EnsureRoleExistsAsync(role);
            await _userManager.AddToRoleAsync(user, role);

            await _logService.LogAsync("Kullanıcı", "Ekleme", $"'{user.FullName}' ({user.Email}) kullanıcısı '{role}' rolüyle eklendi.");

            return Json(new
            {
                success = true,
                data = new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email,
                    role = role
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAjax(int id, string fullName, string email, string? password, string role)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
                return Json(new { success = false, message = "Ad Soyad ve E-posta alanları zorunludur." });

            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });

            if (string.IsNullOrWhiteSpace(role) || !await _roleManager.RoleExistsAsync(role))
                role = "Student";

            var currentUserId = GetCurrentUserId();
            if (id == currentUserId && role != "Admin")
                return Json(new { success = false, message = "Aktif oturumdaki kendi yönetici rolünüzü değiştiremezsiniz." });

            var cleanEmail = email.Trim();
            var duplicate = await _userManager.FindByEmailAsync(cleanEmail);
            if (duplicate != null && duplicate.Id != id)
                return Json(new { success = false, message = "Bu e-posta adresi başka bir kullanıcı tarafından kullanılıyor." });

            var passwordChanged = false;
            if (!string.IsNullOrWhiteSpace(password))
            {
                if (password.Trim().Length < 6)
                    return Json(new { success = false, message = "Yeni şifre en az 6 karakter olmalıdır." });

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var passResult = await _userManager.ResetPasswordAsync(user, token, password.Trim());
                if (!passResult.Succeeded)
                {
                    var errorMsg = string.Join(" ", passResult.Errors.Select(e => e.Description));
                    return Json(new { success = false, message = errorMsg });
                }
                passwordChanged = true;
            }

            user.FullName = fullName.Trim();
            user.Email = cleanEmail;
            user.UserName = cleanEmail;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                var errorMsg = string.Join(" ", updateResult.Errors.Select(e => e.Description));
                return Json(new { success = false, message = errorMsg });
            }

            // Rol güncelleme
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (!currentRoles.Contains(role))
            {
                await EnsureRoleExistsAsync(role);
                if (currentRoles.Any())
                    await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, role);
            }

            await _logService.LogAsync(
                "Kullanıcı",
                "Güncelleme",
                $"'{user.FullName}' ({user.Email}) kullanıcısı güncellendi (Rol: {role}{(passwordChanged ? ", şifre yenilendi" : "")}).");

            return Json(new
            {
                success = true,
                data = new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email,
                    role = role
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAjax(int id)
        {
            if (id == GetCurrentUserId())
                return Json(new { success = false, message = "Aktif oturumdaki kendi hesabınızı silemezsiniz." });

            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user != null)
            {
                await _userManager.DeleteAsync(user);
                await _logService.LogAsync("Kullanıcı", "Silme", $"'{user.FullName}' ({user.Email}) kullanıcısı silindi.");
            }

            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.FindByIdAsync(GetCurrentUserId().ToString());
            if (user == null)
                return RedirectToAction("Login", "Account");

            var roles = await _userManager.GetRolesAsync(user);

            var model = new ChangePasswordViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = roles.FirstOrDefault() ?? "Student"
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ChangePasswordViewModel model)
        {
            var user = await _userManager.FindByIdAsync(GetCurrentUserId().ToString());
            if (user == null)
                return RedirectToAction("Login", "Account");

            var roles = await _userManager.GetRolesAsync(user);
            model.Email = user.Email ?? string.Empty;
            model.Role = roles.FirstOrDefault() ?? "Student";

            var wantsPasswordChange = !string.IsNullOrWhiteSpace(model.NewPassword) ||
                                      !string.IsNullOrWhiteSpace(model.ConfirmNewPassword) ||
                                      !string.IsNullOrWhiteSpace(model.CurrentPassword);

            if (wantsPasswordChange)
            {
                if (string.IsNullOrWhiteSpace(model.NewPassword) || model.NewPassword.Length < 6)
                    ModelState.AddModelError("NewPassword", "Yeni şifre en az 6 karakter olmalıdır.");

                if (model.NewPassword != model.ConfirmNewPassword)
                    ModelState.AddModelError("ConfirmNewPassword", "Yeni şifreler birbiriyle uyuşmuyor.");
            }

            if (!ModelState.IsValid)
                return View(model);

            user.FullName = model.FullName.Trim();
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            if (wantsPasswordChange && !string.IsNullOrWhiteSpace(model.NewPassword))
            {
                var passResult = await _userManager.ChangePasswordAsync(
                    user,
                    model.CurrentPassword ?? string.Empty,
                    model.NewPassword.Trim());

                if (!passResult.Succeeded)
                {
                    ModelState.AddModelError("CurrentPassword", "Mevcut şifreniz hatalı veya yeni şifre kurallara uymuyor.");
                    return View(model);
                }
            }

            await _logService.LogAsync(
                "Hesap",
                "Güncelleme",
                wantsPasswordChange
                    ? $"'{user.FullName}' profil bilgilerini ve şifresini güncelledi."
                    : $"'{user.FullName}' profil bilgilerini güncelledi.",
                user.FullName);

            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = wantsPasswordChange
                ? "Profil bilgileriniz ve şifreniz başarıyla güncellendi."
                : "Profil bilgileriniz güncellendi.";

            return RedirectToAction(nameof(Profile));
        }
    }
}