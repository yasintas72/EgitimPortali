using System.Security.Claims;
using EgitimPortali.Data;
using EgitimPortali.Models;
using EgitimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminRoleController : Controller
    {
        private readonly RoleManager<AppRole> _roleManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly AppDbContext _context;
        private readonly IActivityLogService _logService;
        private static readonly string[] ProtectedRoles = { "Admin" };

        public AdminRoleController(
            RoleManager<AppRole> roleManager,
            UserManager<AppUser> userManager,
            AppDbContext context,
            IActivityLogService logService)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _context = context;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var id) ? id : 0;
        }

        public async Task<IActionResult> Index()
        {
            var roles = await _roleManager.Roles.OrderBy(r => r.Id).ToListAsync();
            var counts = await _context.UserRoles
                .GroupBy(ur => ur.RoleId)
                .Select(g => new { RoleId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RoleId, x => x.Count);

            var userCounts = new Dictionary<int, int>();
            foreach (var role in roles)
            {
                userCounts[role.Id] = counts.TryGetValue(role.Id, out var c) ? c : 0;
            }

            ViewBag.UserCounts = userCounts;
            ViewBag.ProtectedRoles = ProtectedRoles;
            return View(roles);
        }

        [HttpPost]
        public async Task<IActionResult> CreateAjax(string name)
        {
            var cleanName = (name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(cleanName) || cleanName.Length < 2)
                return Json(new { success = false, message = "Rol adı en az 2 karakter olmalıdır." });

            if (await _roleManager.RoleExistsAsync(cleanName))
                return Json(new { success = false, message = "Bu isimde bir rol zaten mevcut." });

            var role = new AppRole { Name = cleanName };
            var result = await _roleManager.CreateAsync(role);

            if (!result.Succeeded)
            {
                var err = string.Join(" ", result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = err });
            }

            await _logService.LogAsync("Rol", "Ekleme", $"'{role.Name}' rolü oluşturuldu.");

            return Json(new
            {
                success = true,
                data = new { id = role.Id, name = role.Name, userCount = 0 }
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAjax(int id, string name)
        {
            var cleanName = (name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(cleanName) || cleanName.Length < 2)
                return Json(new { success = false, message = "Rol adı en az 2 karakter olmalıdır." });

            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
                return Json(new { success = false, message = "Rol bulunamadı." });

            if (ProtectedRoles.Contains(role.Name))
                return Json(new { success = false, message = $"'{role.Name}' sistem rolünün adı değiştirilemez." });

            var existing = await _roleManager.FindByNameAsync(cleanName);
            if (existing != null && existing.Id != id)
                return Json(new { success = false, message = "Bu isimde başka bir rol zaten mevcut." });

            var oldName = role.Name;
            role.Name = cleanName;
            var result = await _roleManager.UpdateAsync(role);

            if (!result.Succeeded)
            {
                var err = string.Join(" ", result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = err });
            }

            await _logService.LogAsync("Rol", "Güncelleme", $"'{oldName}' rolü '{role.Name}' olarak güncellendi.");

            return Json(new
            {
                success = true,
                data = new { id = role.Id, name = role.Name }
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAjax(int id)
        {
            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
                return Json(new { success = false, message = "Rol bulunamadı." });

            if (ProtectedRoles.Contains(role.Name))
                return Json(new { success = false, message = $"'{role.Name}' temel sistem rolü silinemez." });

            var userCount = await _context.UserRoles.CountAsync(ur => ur.RoleId == role.Id);
            if (userCount > 0)
                return Json(new { success = false, message = $"Bu rolde {userCount} kullanıcı var. Önce kullanıcıları bu rolden çıkarın." });

            var roleName = role.Name;
            var result = await _roleManager.DeleteAsync(role);
            if (!result.Succeeded)
                return Json(new { success = false, message = "Rol silinemedi." });

            await _logService.LogAsync("Rol", "Silme", $"'{roleName}' rolü silindi.");
            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> GetRoleUsersAjax(int roleId)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null)
                return Json(new { success = false, message = "Rol bulunamadı." });

            var allUsers = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
            var inRoleIds = await _context.UserRoles
                .Where(ur => ur.RoleId == role.Id)
                .Select(ur => ur.UserId)
                .ToListAsync();

            var inRoleSet = inRoleIds.ToHashSet();
            var currentUserId = GetCurrentUserId();

            var list = allUsers.Select(u => new
            {
                id = u.Id,
                fullName = u.FullName,
                email = u.Email,
                inRole = inRoleSet.Contains(u.Id),
                isLockedSelfAdmin = role.Name == "Admin" && u.Id == currentUserId
            });

            return Json(new { success = true, roleName = role.Name, users = list });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleUserRoleAjax(int roleId, int userId, bool assign)
        {
            try
            {
                var role = await _roleManager.FindByIdAsync(roleId.ToString());
                var user = await _userManager.FindByIdAsync(userId.ToString());

                if (role == null || user == null)
                    return Json(new { success = false, message = "Rol veya kullanıcı bulunamadı." });

                if (!assign && role.Name == "Admin" && user.Id == GetCurrentUserId())
                    return Json(new { success = false, message = "Kendi Admin yetkinizi kaldıramazsınız." });

                var existingLink = await _context.UserRoles
                    .FirstOrDefaultAsync(ur => ur.RoleId == role.Id && ur.UserId == user.Id);

                if (assign && existingLink == null)
                {
                    _context.UserRoles.Add(new IdentityUserRole<int>
                    {
                        UserId = user.Id,
                        RoleId = role.Id
                    });
                    await _context.SaveChangesAsync();
                }
                else if (!assign && existingLink != null)
                {
                    _context.UserRoles.Remove(existingLink);
                    await _context.SaveChangesAsync();
                }

                await _logService.LogAsync(
                    "Rol",
                    "Yetki",
                    assign
                        ? $"'{user.FullName}' kullanıcısına '{role.Name}' rolü atandı."
                        : $"'{user.FullName}' kullanıcısından '{role.Name}' rolü kaldırıldı.");

                var updatedCount = await _context.UserRoles.CountAsync(ur => ur.RoleId == role.Id);
                return Json(new { success = true, userCount = updatedCount });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Kayıt sırasında hata oluştu: " + ex.Message });
            }
        }
    }
}