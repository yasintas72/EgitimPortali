using EgitimPortali.Data;
using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using EgitimPortali.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
        private readonly AppDbContext _context;

        public AdminController(
            IGenericRepository<Category> categoryRepository,
            ICourseRepository courseRepository,
            ILessonRepository lessonRepository,
            IGenericRepository<AppUser> userRepository,
            IActivityLogService logService,
            AppDbContext context)
        {
            _categoryRepository = categoryRepository;
            _courseRepository = courseRepository;
            _lessonRepository = lessonRepository;
            _userRepository = userRepository;
            _logService = logService;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var allCategories = await _categoryRepository.GetAllAsync();
            var allCourses = await _courseRepository.GetCoursesWithDetailsAsync();
            var allLessons = await _lessonRepository.GetAllAsync();

            var allEnrollments = await _context.CourseEnrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                .OrderByDescending(e => e.EnrolledDate)
                .ToListAsync();

            var allReviews = await _context.CourseReviews
                .AsNoTracking()
                .ToListAsync();

            var completedProgresses = await _context.LessonProgresses
                .AsNoTracking()
                .Where(p => p.IsCompleted)
                .Select(p => new { p.UserId, p.LessonId })
                .ToListAsync();

            // %100 tamamlanıp sertifika hak eden kurs-öğrenci sayısını hesapla
            var courseLessonMap = allCourses
                .Where(c => c.Lessons != null && c.Lessons.Any())
                .ToDictionary(c => c.Id, c => c.Lessons.Select(l => l.Id).ToHashSet());

            var progressByUser = completedProgresses
                .GroupBy(p => p.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.LessonId).ToHashSet());

            int completedCourseCount = 0;
            foreach (var enr in allEnrollments)
            {
                if (courseLessonMap.TryGetValue(enr.CourseId, out var requiredLessons) &&
                    progressByUser.TryGetValue(enr.UserId, out var userDoneLessons) &&
                    requiredLessons.All(lid => userDoneLessons.Contains(lid)))
                {
                    completedCourseCount++;
                }
            }

            // En popüler ve en yüksek puanlı kurslar özeti (İlk 5)
            var topCourses = allCourses
                .Select(c =>
                {
                    var cEnrollments = allEnrollments.Where(e => e.CourseId == c.Id).ToList();
                    var cReviews = allReviews.Where(r => r.CourseId == c.Id).ToList();
                    return new TopCourseStatViewModel
                    {
                        CourseId = c.Id,
                        Title = c.Title,
                        CategoryName = c.Category?.Name ?? "-",
                        EnrollmentCount = cEnrollments.Count,
                        Revenue = cEnrollments.Sum(e => e.PaidPrice),
                        AverageRating = cReviews.Any() ? Math.Round(cReviews.Average(r => r.Rating), 1) : 0.0,
                        ReviewCount = cReviews.Count
                    };
                })
                .OrderByDescending(x => x.EnrollmentCount)
                .ThenByDescending(x => x.AverageRating)
                .ThenByDescending(x => x.Revenue)
                .Take(5)
                .ToList();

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

                TotalEnrollments = allEnrollments.Count,
                PaidSalesCount = allEnrollments.Count(e => e.PaidPrice > 0),
                FreeEnrollmentsCount = allEnrollments.Count(e => e.PaidPrice <= 0),
                UniqueEnrolledStudents = allEnrollments.Select(e => e.UserId).Distinct().Count(),
                TotalRevenue = allEnrollments.Sum(e => e.PaidPrice),
                TotalReviews = allReviews.Count,
                AveragePlatformRating = allReviews.Any() ? Math.Round(allReviews.Average(r => r.Rating), 1) : 0.0,
                CompletedCourseCount = completedCourseCount,

                RecentCourses = allCourses.Take(5).ToList(),
                RecentLogs = await _logService.GetRecentLogsAsync(6),
                RecentEnrollments = allEnrollments.Take(5).ToList(),
                TopCourses = topCourses,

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