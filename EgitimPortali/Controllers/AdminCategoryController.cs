using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminCategoryController : Controller
    {
        private readonly IGenericRepository<Category> _categoryRepository;
        private readonly IActivityLogService _logService;

        public AdminCategoryController(
            IGenericRepository<Category> categoryRepository,
            IActivityLogService logService)
        {
            _categoryRepository = categoryRepository;
            _logService = logService;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _categoryRepository.GetAllAsync();
            return View(categories);
        }

        [HttpPost]
        public async Task<IActionResult> CreateAjax(string name, string? description)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Json(new { success = false, message = "Kategori adı zorunludur." });

            var category = new Category
            {
                Name = name.Trim(),
                Description = description?.Trim(),
                IsActive = true
            };

            await _categoryRepository.AddAsync(category);
            await _logService.LogAsync("Kategori", "Ekleme", $"'{category.Name}' kategorisi eklendi.");

            return Json(new
            {
                success = true,
                data = new
                {
                    id = category.Id,
                    name = category.Name,
                    description = category.Description ?? "",
                    isActive = category.IsActive
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAjax(int id, string name, string? description)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Json(new { success = false, message = "Kategori adı zorunludur." });

            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return Json(new { success = false, message = "Kategori bulunamadı." });

            var oldName = category.Name;
            category.Name = name.Trim();
            category.Description = description?.Trim();

            await _categoryRepository.UpdateAsync(category);
            await _logService.LogAsync("Kategori", "Güncelleme", $"'{oldName}' kategorisi '{category.Name}' olarak güncellendi.");

            return Json(new
            {
                success = true,
                data = new
                {
                    id = category.Id,
                    name = category.Name,
                    description = category.Description ?? ""
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStatusAjax(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return Json(new { success = false });

            category.IsActive = !category.IsActive;
            await _categoryRepository.UpdateAsync(category);

            var statusText = category.IsActive ? "Aktif" : "Pasif";
            await _logService.LogAsync("Kategori", "Güncelleme", $"'{category.Name}' kategorisinin durumu '{statusText}' yapıldı.");

            return Json(new { success = true, isActive = category.IsActive });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAjax(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category != null)
            {
                await _categoryRepository.DeleteAsync(id);
                await _logService.LogAsync("Kategori", "Silme", $"'{category.Name}' kategorisi silindi.");
            }

            return Json(new { success = true });
        }
    }
}