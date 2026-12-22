using EgitimPortali.Data;
using EgitimPortali.Models;
using EgitimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminEnrollmentController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IActivityLogService _logService;

        public AdminEnrollmentController(AppDbContext context, IActivityLogService logService)
        {
            _context = context;
            _logService = logService;
        }

        public async Task<IActionResult> Index(int? courseId, int? userId, string? type, string? search)
        {
            var allEnrollments = await _context.CourseEnrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                    .ThenInclude(c => c!.Category)
                .OrderByDescending(e => e.EnrolledDate)
                .ToListAsync();

            var courses = await _context.Courses
                .OrderBy(c => c.Title)
                .ToListAsync();

            var users = await _context.Users
                .OrderBy(u => u.FullName)
                .ThenBy(u => u.UserName)
                .ToListAsync();

            // Genel özet istatistikleri
            ViewBag.TotalEnrollments = allEnrollments.Count;
            ViewBag.PaidSalesCount = allEnrollments.Count(e => e.PaidPrice > 0);
            ViewBag.FreeEnrollmentCount = allEnrollments.Count(e => e.PaidPrice <= 0);
            ViewBag.TotalRevenue = allEnrollments.Sum(e => e.PaidPrice);
            ViewBag.UniqueStudentCount = allEnrollments.Select(e => e.UserId).Distinct().Count();

            ViewBag.Courses = courses;
            ViewBag.Users = users;
            ViewBag.SelectedCourseId = courseId;
            ViewBag.SelectedUserId = userId;
            ViewBag.SelectedType = type ?? "";
            ViewBag.Search = search ?? "";

            var filtered = allEnrollments.AsEnumerable();

            if (courseId.HasValue && courseId.Value > 0)
                filtered = filtered.Where(e => e.CourseId == courseId.Value);

            if (userId.HasValue && userId.Value > 0)
                filtered = filtered.Where(e => e.UserId == userId.Value);

            if (type == "paid")
                filtered = filtered.Where(e => e.PaidPrice > 0);
            else if (type == "free")
                filtered = filtered.Where(e => e.PaidPrice <= 0);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                filtered = filtered.Where(e =>
                    (e.User?.FullName != null && e.User.FullName.ToLowerInvariant().Contains(term)) ||
                    (e.User?.Email != null && e.User.Email.ToLowerInvariant().Contains(term)) ||
                    (e.User?.UserName != null && e.User.UserName.ToLowerInvariant().Contains(term)) ||
                    (e.Course?.Title != null && e.Course.Title.ToLowerInvariant().Contains(term)));
            }

            return View(filtered.ToList());
        }

        [HttpPost]
        public async Task<IActionResult> ManualEnrollAjax(int userId, int courseId, decimal paidPrice = 0)
        {
            if (userId <= 0 || courseId <= 0)
                return Json(new { success = false, message = "Lütfen hem öğrenci hem kurs seçin." });

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == courseId);

            if (user == null || course == null)
                return Json(new { success = false, message = "Seçilen kullanıcı veya kurs bulunamadı." });

            var exists = await _context.CourseEnrollments
                .AnyAsync(e => e.UserId == userId && e.CourseId == courseId);

            if (exists)
                return Json(new { success = false, message = "Bu kullanıcı zaten seçilen kursa kayıtlı." });

            if (paidPrice < 0) paidPrice = 0;

            var enrollment = new CourseEnrollment
            {
                UserId = userId,
                CourseId = courseId,
                PaidPrice = paidPrice,
                EnrolledDate = DateTime.Now
            };

            _context.CourseEnrollments.Add(enrollment);
            await _context.SaveChangesAsync();

            var studentName = !string.IsNullOrWhiteSpace(user.FullName) ? user.FullName : (user.UserName ?? user.Email);
            await _logService.LogAsync(
                "Kayıt",
                "Manuel Tanımlama",
                $"'{studentName}' kullanıcısına '{course.Title}' kursu tanımlandı (₺{paidPrice:N2}).");

            return Json(new { success = true, message = $"'{studentName}' kullanıcısına kurs başarıyla tanımlandı." });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteEnrollmentAjax(int id)
        {
            var enrollment = await _context.CourseEnrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (enrollment == null)
                return Json(new { success = false, message = "Kayıt bulunamadı." });

            var studentName = !string.IsNullOrWhiteSpace(enrollment.User?.FullName)
                ? enrollment.User.FullName
                : (enrollment.User?.UserName ?? $"Kullanıcı #{enrollment.UserId}");
            var courseTitle = enrollment.Course?.Title ?? $"Kurs #{enrollment.CourseId}";

            _context.CourseEnrollments.Remove(enrollment);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "Kayıt",
                "Erişim İptali",
                $"'{studentName}' kullanıcısının '{courseTitle}' kurs erişimi kaldırıldı.");

            return Json(new { success = true, message = "Kurs erişimi kaldırıldı." });
        }

        public async Task<IActionResult> Reviews(int? courseId, int? rating, string? search)
        {
            var allReviews = await _context.CourseReviews
                .Include(r => r.User)
                .Include(r => r.Course)
                .OrderByDescending(r => r.UpdatedDate ?? r.CreatedDate)
                .ToListAsync();

            var courses = await _context.Courses
                .OrderBy(c => c.Title)
                .ToListAsync();

            ViewBag.TotalReviews = allReviews.Count;
            ViewBag.AverageRating = allReviews.Any() ? Math.Round(allReviews.Average(r => r.Rating), 1) : 0.0;
            ViewBag.FiveStarCount = allReviews.Count(r => r.Rating == 5);
            ViewBag.LowRatingCount = allReviews.Count(r => r.Rating <= 2);

            ViewBag.Courses = courses;
            ViewBag.SelectedCourseId = courseId;
            ViewBag.SelectedRating = rating;
            ViewBag.Search = search ?? "";

            var filtered = allReviews.AsEnumerable();

            if (courseId.HasValue && courseId.Value > 0)
                filtered = filtered.Where(r => r.CourseId == courseId.Value);

            if (rating.HasValue && rating.Value >= 1 && rating.Value <= 5)
                filtered = filtered.Where(r => r.Rating == rating.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                filtered = filtered.Where(r =>
                    (r.User?.FullName != null && r.User.FullName.ToLowerInvariant().Contains(term)) ||
                    (r.User?.Email != null && r.User.Email.ToLowerInvariant().Contains(term)) ||
                    (r.Course?.Title != null && r.Course.Title.ToLowerInvariant().Contains(term)) ||
                    (r.Comment != null && r.Comment.ToLowerInvariant().Contains(term)));
            }

            return View(filtered.ToList());
        }

        [HttpPost]
        public async Task<IActionResult> DeleteReviewAjax(int id)
        {
            var review = await _context.CourseReviews
                .Include(r => r.User)
                .Include(r => r.Course)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (review == null)
                return Json(new { success = false, message = "Değerlendirme bulunamadı." });

            var studentName = !string.IsNullOrWhiteSpace(review.User?.FullName)
                ? review.User.FullName
                : (review.User?.UserName ?? $"Kullanıcı #{review.UserId}");
            var courseTitle = review.Course?.Title ?? $"Kurs #{review.CourseId}";

            _context.CourseReviews.Remove(review);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "Değerlendirme",
                "Moderasyon Silme",
                $"'{studentName}' kullanıcısının '{courseTitle}' kursundaki değerlendirmesi yönetici tarafından silindi.");

            return Json(new { success = true, message = "Değerlendirme silindi." });
        }
    }
}