using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminLessonController : Controller
    {
        private readonly ILessonRepository _lessonRepository;
        private readonly ICourseRepository _courseRepository;
        private readonly IActivityLogService _logService;

        public AdminLessonController(
            ILessonRepository lessonRepository,
            ICourseRepository courseRepository,
            IActivityLogService logService)
        {
            _lessonRepository = lessonRepository;
            _courseRepository = courseRepository;
            _logService = logService;
        }

        public async Task<IActionResult> Index(int? courseId)
        {
            var lessons = courseId.HasValue
                ? await _lessonRepository.GetLessonsByCourseIdAsync(courseId.Value)
                : await _lessonRepository.GetLessonsWithCourseAsync();

            if (courseId.HasValue)
            {
                var course = await _courseRepository.GetByIdAsync(courseId.Value);
                foreach (var lesson in lessons)
                {
                    lesson.Course = course;
                }
            }

            await LoadCoursesAsync(courseId);
            return View(lessons);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCoursesAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Lesson lesson)
        {
            if (!ModelState.IsValid)
            {
                await LoadCoursesAsync(lesson.CourseId);
                return View(lesson);
            }

            await _lessonRepository.AddAsync(lesson);
            await _logService.LogAsync("Ders", "Ekleme", $"'{lesson.Title}' dersi eklendi ({lesson.DurationMinutes} dk).");

            TempData["Success"] = "Ders başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var lesson = await _lessonRepository.GetByIdAsync(id);
            if (lesson == null)
                return NotFound();

            await LoadCoursesAsync(lesson.CourseId);
            return View(lesson);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Lesson lesson)
        {
            if (!ModelState.IsValid)
            {
                await LoadCoursesAsync(lesson.CourseId);
                return View(lesson);
            }

            var existing = await _lessonRepository.GetByIdAsync(lesson.Id);
            if (existing == null)
                return NotFound();

            existing.Title = lesson.Title;
            existing.VideoUrl = lesson.VideoUrl;
            existing.DurationMinutes = lesson.DurationMinutes;
            existing.OrderIndex = lesson.OrderIndex;
            existing.CourseId = lesson.CourseId;
            existing.Content = lesson.Content;
            existing.IsFreePreview = lesson.IsFreePreview;

            await _lessonRepository.UpdateAsync(existing);
            await _logService.LogAsync("Ders", "Güncelleme", $"'{existing.Title}' dersi güncellendi.");

            TempData["Success"] = "Ders başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var lesson = await _lessonRepository.GetByIdAsync(id);
            if (lesson != null)
            {
                await _lessonRepository.DeleteAsync(id);
                await _logService.LogAsync("Ders", "Silme", $"'{lesson.Title}' dersi silindi.");
                TempData["Success"] = "Ders silindi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GetDetailAjax(int id)
        {
            var lesson = await _lessonRepository.GetByIdAsync(id);
            if (lesson == null)
                return Json(new { success = false, message = "Ders bulunamadı." });

            var course = await _courseRepository.GetByIdAsync(lesson.CourseId);

            return Json(new
            {
                success = true,
                data = new
                {
                    id = lesson.Id,
                    title = lesson.Title,
                    videoUrl = lesson.VideoUrl ?? "",
                    durationMinutes = lesson.DurationMinutes,
                    orderIndex = lesson.OrderIndex,
                    content = lesson.Content ?? "",
                    isFreePreview = lesson.IsFreePreview,
                    courseTitle = course?.Title ?? ""
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> CreateAjax(
            int courseId,
            string title,
            int orderIndex,
            int durationMinutes,
            string? videoUrl,
            string? content,
            bool isFreePreview)
        {
            if (courseId <= 0 || string.IsNullOrWhiteSpace(title))
                return Json(new { success = false, message = "Ders başlığı zorunludur." });

            var lesson = new Lesson
            {
                CourseId = courseId,
                Title = title.Trim(),
                OrderIndex = orderIndex > 0 ? orderIndex : 1,
                DurationMinutes = durationMinutes > 0 ? durationMinutes : 10,
                VideoUrl = string.IsNullOrWhiteSpace(videoUrl) ? null : videoUrl.Trim(),
                Content = string.IsNullOrWhiteSpace(content) ? null : content.Trim(),
                IsFreePreview = isFreePreview
            };

            await _lessonRepository.AddAsync(lesson);
            await _logService.LogAsync("Ders", "Ekleme", $"'{lesson.Title}' dersi müfredata hızlı eklendi ({lesson.DurationMinutes} dk).");

            return Json(new
            {
                success = true,
                data = new
                {
                    id = lesson.Id,
                    title = lesson.Title,
                    orderIndex = lesson.OrderIndex,
                    durationMinutes = lesson.DurationMinutes,
                    videoUrl = lesson.VideoUrl ?? "",
                    hasContent = !string.IsNullOrWhiteSpace(lesson.Content),
                    isFreePreview = lesson.IsFreePreview
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAjax(int id)
        {
            var lesson = await _lessonRepository.GetByIdAsync(id);
            if (lesson != null)
            {
                await _lessonRepository.DeleteAsync(id);
                await _logService.LogAsync("Ders", "Silme", $"'{lesson.Title}' dersi müfredattan silindi.");
            }

            return Json(new { success = true });
        }

        private async Task LoadCoursesAsync(int? selectedId = null)
        {
            var courses = await _courseRepository.GetAllAsync();
            ViewBag.Courses = new SelectList(courses, "Id", "Title", selectedId);
        }
    }
}