using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using EgitimPortali.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IGenericRepository<Category> _categoryRepository;
        private readonly ICourseRepository _courseRepository;
        private readonly ILessonRepository _lessonRepository;
        private readonly IGenericRepository<AppUser> _userRepository;
        private readonly IActivityLogService _logService;

        public AdminController(
            IGenericRepository<Category> categoryRepository,
            ICourseRepository courseRepository,
            ILessonRepository lessonRepository,
            IGenericRepository<AppUser> userRepository,
            IActivityLogService logService)
        {
            _categoryRepository = categoryRepository;
            _courseRepository = courseRepository;
            _lessonRepository = lessonRepository;
            _userRepository = userRepository;
            _logService = logService;
        }

        public async Task<IActionResult> Index()
        {
            var allCategories = await _categoryRepository.GetAllAsync();
            var allCourses = await _courseRepository.GetCoursesWithDetailsAsync();
            var allLessons = await _lessonRepository.GetAllAsync();

            var topCoursesForChart = allCourses
                .OrderByDescending(c => c.Lessons.Count)
                .ThenBy(c => c.Title)
                .Take(7)
                .ToList();

            var viewModel = new DashboardViewModel
            {
                TotalCategories = allCategories.Count,
                TotalCourses = allCourses.Count,
                PublishedCourses = allCourses.Count(c => c.IsPublished),
                TotalLessons = allLessons.Count,
                TotalUsers = await _userRepository.CountAsync(),
                TotalDurationMinutes = allLessons.Sum(l => l.DurationMinutes),
                RecentCourses = allCourses.Take(5).ToList(),
                RecentLogs = await _logService.GetRecentLogsAsync(6),

                CategoryNames = allCategories.Select(c => c.Name).ToList(),
                CategoryCourseCounts = allCategories
                    .Select(cat => allCourses.Count(c => c.CategoryId == cat.Id))
                    .ToList(),

                CourseTitles = topCoursesForChart
                    .Select(c => c.Title.Length > 22 ? c.Title.Substring(0, 22) + "..." : c.Title)
                    .ToList(),
                CourseLessonCounts = topCoursesForChart
                    .Select(c => c.Lessons.Count)
                    .ToList()
            };

            return View(viewModel);
        }
    }
}