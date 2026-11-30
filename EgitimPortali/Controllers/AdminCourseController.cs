using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminCourseController : Controller
    {
        private readonly ICourseRepository _courseRepository;
        private readonly IGenericRepository<Category> _categoryRepository;
        private readonly IWebHostEnvironment _env;
        private readonly IActivityLogService _logService;

        public AdminCourseController(
            ICourseRepository courseRepository,
            IGenericRepository<Category> categoryRepository,
            IWebHostEnvironment env,
            IActivityLogService logService)
        {
            _courseRepository = courseRepository;
            _categoryRepository = categoryRepository;
            _env = env;
            _logService = logService;
        }

        public async Task<IActionResult> Index()
        {
            await LoadCategoriesAsync();
            var courses = await _courseRepository.GetCoursesWithDetailsAsync();
            return View(courses);
        }

        public async Task<IActionResult> Details(int id)
        {
            var course = await _courseRepository.GetCourseWithDetailsAsync(id);
            if (course == null)
                return NotFound();

            return View(course);
        }

        [HttpGet]
        public async Task<IActionResult> FilterAjax(string? search, int? categoryId, string? level, string? status)
        {
            var courses = await _courseRepository.GetCoursesWithDetailsAsync();
            var query = courses.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(c =>
                    c.Title.ToLowerInvariant().Contains(term) ||
                    c.InstructorName.ToLowerInvariant().Contains(term));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(c => c.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(level))
            {
                query = query.Where(c => (c.Level ?? "Başlangıç") == level);
            }

            if (status == "published")
            {
                query = query.Where(c => c.IsPublished);
            }
            else if (status == "draft")
            {
                query = query.Where(c => !c.IsPublished);
            }

            var result = query.Select(c => new
            {
                id = c.Id,
                title = c.Title,
                imageUrl = c.ImageUrl ?? "",
                categoryName = c.Category?.Name ?? "-",
                level = string.IsNullOrWhiteSpace(c.Level) ? "Başlangıç" : c.Level,
                instructorName = c.InstructorName,
                lessonCount = c.Lessons.Count,
                price = c.Price,
                isPublished = c.IsPublished
            }).ToList();

            return Json(new { success = true, count = result.Count, data = result });
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategoriesAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course course, IFormFile? imageFile)
        {
            if (imageFile != null && imageFile.Length > 0)
            {
                var (isValid, errorMessage) = ValidateImageFile(imageFile);
                if (!isValid)
                    ModelState.AddModelError("ImageUrl", errorMessage);
            }

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync(course.CategoryId);
                return View(course);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                course.ImageUrl = await SaveCourseImageAsync(imageFile);
            }

            course.CreatedDate = DateTime.Now;
            await _courseRepository.AddAsync(course);
            await _logService.LogAsync("Kurs", "Ekleme", $"'{course.Title}' kursu eklendi (Eğitmen: {course.InstructorName}, Seviye: {course.Level}).");

            TempData["Success"] = "Kurs başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var course = await _courseRepository.GetByIdAsync(id);
            if (course == null)
                return NotFound();

            await LoadCategoriesAsync(course.CategoryId);
            return View(course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Course course, IFormFile? imageFile)
        {
            if (imageFile != null && imageFile.Length > 0)
            {
                var (isValid, errorMessage) = ValidateImageFile(imageFile);
                if (!isValid)
                    ModelState.AddModelError("ImageUrl", errorMessage);
            }

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync(course.CategoryId);
                return View(course);
            }

            var existing = await _courseRepository.GetByIdAsync(course.Id);
            if (existing == null)
                return NotFound();

            existing.Title = course.Title;
            existing.Description = course.Description;
            existing.InstructorName = course.InstructorName;
            existing.Price = course.Price;
            existing.Level = course.Level;
            existing.IsPublished = course.IsPublished;
            existing.CategoryId = course.CategoryId;

            if (imageFile != null && imageFile.Length > 0)
            {
                DeleteLocalImage(existing.ImageUrl);
                existing.ImageUrl = await SaveCourseImageAsync(imageFile);
            }
            else if (!string.IsNullOrWhiteSpace(course.ImageUrl))
            {
                existing.ImageUrl = course.ImageUrl;
            }

            await _courseRepository.UpdateAsync(existing);
            await _logService.LogAsync("Kurs", "Güncelleme", $"'{existing.Title}' kursu güncellendi.");

            TempData["Success"] = "Kurs başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var existing = await _courseRepository.GetByIdAsync(id);
            if (existing != null)
            {
                DeleteLocalImage(existing.ImageUrl);
                await _courseRepository.DeleteAsync(id);
                await _logService.LogAsync("Kurs", "Silme", $"'{existing.Title}' kursu silindi.");
                TempData["Success"] = "Kurs ve kapak görseli silindi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAjax(int id)
        {
            var existing = await _courseRepository.GetByIdAsync(id);
            if (existing == null)
                return Json(new { success = false, message = "Kurs bulunamadı." });

            DeleteLocalImage(existing.ImageUrl);
            await _courseRepository.DeleteAsync(id);
            await _logService.LogAsync("Kurs", "Silme", $"'{existing.Title}' kursu silindi.");

            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> TogglePublishAjax(int id)
        {
            var course = await _courseRepository.GetByIdAsync(id);
            if (course == null)
                return Json(new { success = false });

            course.IsPublished = !course.IsPublished;
            await _courseRepository.UpdateAsync(course);

            var statusText = course.IsPublished ? "Yayında" : "Taslak";
            await _logService.LogAsync("Kurs", "Güncelleme", $"'{course.Title}' kursunun yayın durumu '{statusText}' yapıldı.");

            return Json(new { success = true, isPublished = course.IsPublished });
        }

        private async Task LoadCategoriesAsync(int? selectedId = null)
        {
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", selectedId);
        }

        private static (bool IsValid, string ErrorMessage) ValidateImageFile(IFormFile file)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
                return (false, "Sadece .jpg, .jpeg, .png veya .webp formatında görsel yükleyebilirsiniz.");

            if (file.Length > 5 * 1024 * 1024)
                return (false, "Görsel boyutu en fazla 5 MB olabilir.");

            return (true, string.Empty);
        }

        private async Task<string> SaveCourseImageAsync(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "courses");
            Directory.CreateDirectory(uploadsFolder);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/courses/{uniqueFileName}";
        }

        private void DeleteLocalImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/uploads/courses/"))
                return;

            var relativePath = imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_env.WebRootPath, relativePath);

            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
    }
}