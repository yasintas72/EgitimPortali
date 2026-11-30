using EgitimPortali.Models;
using EgitimPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EgitimPortali.Controllers
{
    public class HomeController : Controller
    {
        private readonly ICourseRepository _courseRepository;
        private readonly IGenericRepository<Category> _categoryRepository;
        private readonly ILessonRepository _lessonRepository;

        public HomeController(
            ICourseRepository courseRepository,
            IGenericRepository<Category> categoryRepository,
            ILessonRepository lessonRepository)
        {
            _courseRepository = courseRepository;
            _categoryRepository = categoryRepository;
            _lessonRepository = lessonRepository;
        }

        public async Task<IActionResult> Index(int? categoryId, string? search, string? level)
        {
            var allCourses = await _courseRepository.GetCoursesWithDetailsAsync();
            var publishedCourses = allCourses.Where(c => c.IsPublished).ToList();

            var categories = (await _categoryRepository.GetAllAsync())
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToList();

            ViewBag.Categories = categories;
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.SelectedLevel = level ?? "";
            ViewBag.Search = search ?? "";

            // Hero bölümü canlı istatistikleri
            ViewBag.TotalPublishedCourses = publishedCourses.Count;
            ViewBag.TotalLessons = publishedCourses.Sum(c => c.Lessons?.Count ?? 0);
            ViewBag.TotalCategories = categories.Count;

            var query = publishedCourses.AsEnumerable();

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(c => c.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(level))
            {
                query = query.Where(c => (c.Level ?? "Başlangıç") == level);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(c =>
                    c.Title.ToLowerInvariant().Contains(term) ||
                    (c.Description != null && c.Description.ToLowerInvariant().Contains(term)) ||
                    c.InstructorName.ToLowerInvariant().Contains(term));
            }

            return View(query.OrderByDescending(c => c.CreatedDate).ToList());
        }

        public async Task<IActionResult> CourseDetail(int id)
        {
            var course = await _courseRepository.GetCourseWithDetailsAsync(id);
            if (course == null || (!course.IsPublished && !User.IsInRole("Admin")))
                return NotFound();

            return View(course);
        }

        [HttpGet]
        public async Task<IActionResult> PreviewLessonAjax(int id)
        {
            var lesson = await _lessonRepository.GetByIdAsync(id);
            if (lesson == null)
                return Json(new { success = false, message = "Ders bulunamadı." });

            if (!lesson.IsFreePreview && !User.IsInRole("Admin"))
                return Json(new { success = false, message = "Bu ders ücretsiz önizlemeye kapalıdır." });

            return Json(new
            {
                success = true,
                data = new
                {
                    title = lesson.Title,
                    videoUrl = lesson.VideoUrl ?? "",
                    content = lesson.Content ?? "",
                    durationMinutes = lesson.DurationMinutes
                }
            });
        }

        [Authorize]
        public IActionResult StudentPortal()
        {
            return View();
        }
    }
}