using System.Security.Claims;
using System.Text.RegularExpressions;
using AutoMapper;
using EgitimPortali.Data;
using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using EgitimPortali.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Controllers
{
    public class HomeController : Controller
    {
        private readonly ICourseRepository _courseRepository;
        private readonly IGenericRepository<Category> _categoryRepository;
        private readonly ILessonRepository _lessonRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly IActivityLogService _logService;
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;

        public HomeController(
            ICourseRepository courseRepository,
            IGenericRepository<Category> categoryRepository,
            ILessonRepository lessonRepository,
            UserManager<AppUser> userManager,
            IActivityLogService logService,
            AppDbContext context,
            IMapper mapper)
        {
            _courseRepository = courseRepository;
            _categoryRepository = categoryRepository;
            _lessonRepository = lessonRepository;
            _userManager = userManager;
            _logService = logService;
            _context = context;
            _mapper = mapper;
        }

        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var id) ? id : 0;
        }

        public async Task<IActionResult> Index(int? categoryId, string? search, string? level, string? priceFilter)
        {
            var allCourses = await _courseRepository.GetCoursesWithDetailsAsync();
            var publishedCourses = allCourses.Where(c => c.IsPublished).ToList();

            var categories = (await _categoryRepository.GetAllAsync())
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToList();

            var categoryCourseCounts = categories.ToDictionary(
                cat => cat.Id,
                cat => publishedCourses.Count(c => c.CategoryId == cat.Id));

            var enrolledCourseIds = new HashSet<int>();
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = GetCurrentUserId();
                if (userId > 0)
                {
                    var ids = await _context.CourseEnrollments
                        .Where(e => e.UserId == userId)
                        .Select(e => e.CourseId)
                        .ToListAsync();
                    enrolledCourseIds = ids.ToHashSet();
                }
            }

            // Kurs bazlı ortalama puan ve yorum sayıları
            var reviewStats = await _context.CourseReviews
                .GroupBy(r => r.CourseId)
                .Select(g => new
                {
                    CourseId = g.Key,
                    Avg = g.Average(r => (double)r.Rating),
                    Count = g.Count()
                })
                .ToListAsync();

            ViewBag.CourseRatingAvgs = reviewStats.ToDictionary(x => x.CourseId, x => Math.Round(x.Avg, 1));
            ViewBag.CourseRatingCounts = reviewStats.ToDictionary(x => x.CourseId, x => x.Count);

            ViewBag.Categories = categories;
            ViewBag.CategoryCourseCounts = categoryCourseCounts;
            ViewBag.EnrolledCourseIds = enrolledCourseIds;
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.SelectedLevel = level ?? "";
            ViewBag.SelectedPriceFilter = priceFilter ?? "";
            ViewBag.Search = search ?? "";

            // Hero bölümü canlı istatistikleri
            ViewBag.TotalPublishedCourses = publishedCourses.Count;
            ViewBag.TotalLessons = publishedCourses.Sum(c => c.Lessons?.Count ?? 0);
            ViewBag.TotalCategories = categories.Count;
            ViewBag.TotalMinutes = publishedCourses.Sum(c => c.Lessons?.Sum(l => l.DurationMinutes) ?? 0);

            var query = publishedCourses.AsEnumerable();

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(c => c.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(level))
            {
                query = query.Where(c => (c.Level ?? "Başlangıç") == level);
            }

            if (priceFilter == "free")
            {
                query = query.Where(c => c.Price == 0);
            }
            else if (priceFilter == "paid")
            {
                query = query.Where(c => c.Price > 0);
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

            var allCourses = await _courseRepository.GetCoursesWithDetailsAsync();
            var relatedCourses = allCourses
                .Where(c => c.IsPublished && c.Id != course.Id && c.CategoryId == course.CategoryId)
                .OrderByDescending(c => c.CreatedDate)
                .Take(3)
                .ToList();

            var isAuthenticated = User.Identity?.IsAuthenticated == true;
            var isAdmin = User.IsInRole("Admin");
            var currentUserId = isAuthenticated ? GetCurrentUserId() : 0;
            var isEnrolled = false;
            DateTime? enrolledDate = null;

            var completedLessonIds = new HashSet<int>();
            var courseLessonIds = course.Lessons?.Select(l => l.Id).ToList() ?? new List<int>();

            if (isAuthenticated && currentUserId > 0)
            {
                var enrollment = await _context.CourseEnrollments
                    .FirstOrDefaultAsync(e => e.UserId == currentUserId && e.CourseId == course.Id);

                if (enrollment != null)
                {
                    isEnrolled = true;
                    enrolledDate = enrollment.EnrolledDate;
                }

                if (courseLessonIds.Any())
                {
                    var completedIds = await _context.LessonProgresses
                        .Where(p => p.UserId == currentUserId && p.IsCompleted && courseLessonIds.Contains(p.LessonId))
                        .Select(p => p.LessonId)
                        .ToListAsync();

                    completedLessonIds = completedIds.ToHashSet();
                }
            }

            int totalLessonCount = courseLessonIds.Count;
            int completedLessonCount = completedLessonIds.Count;
            int progressPercentage = totalLessonCount > 0
                ? (int)Math.Round((completedLessonCount * 100.0) / totalLessonCount)
                : 0;
            bool isCourseCompleted = totalLessonCount > 0 && completedLessonCount >= totalLessonCount;

            // Değerlendirmeler ve puan ortalaması
            var reviews = await _context.CourseReviews
                .Include(r => r.User)
                .Where(r => r.CourseId == course.Id)
                .OrderByDescending(r => r.UpdatedDate ?? r.CreatedDate)
                .ToListAsync();

            var avgRating = reviews.Any() ? Math.Round(reviews.Average(r => r.Rating), 1) : 0.0;
            var currentUserReview = currentUserId > 0
                ? reviews.FirstOrDefault(r => r.UserId == currentUserId)
                : null;

            var enrolledStudentCount = await _context.CourseEnrollments
                .CountAsync(e => e.CourseId == course.Id);

            ViewBag.RelatedCourses = relatedCourses;
            ViewBag.IsAuthenticated = isAuthenticated;
            ViewBag.IsAdmin = isAdmin;
            ViewBag.CurrentUserId = currentUserId;
            ViewBag.IsEnrolled = isEnrolled;
            ViewBag.EnrolledDate = enrolledDate;
            ViewBag.HasFullAccess = isAdmin || isEnrolled;
            ViewBag.Reviews = reviews;
            ViewBag.AverageRating = avgRating;
            ViewBag.ReviewCount = reviews.Count;
            ViewBag.CurrentUserReview = currentUserReview;
            ViewBag.EnrolledStudentCount = enrolledStudentCount;

            // İlerleme verileri
            ViewBag.CompletedLessonIds = completedLessonIds;
            ViewBag.CompletedLessonCount = completedLessonCount;
            ViewBag.ProgressPercentage = progressPercentage;
            ViewBag.IsCourseCompleted = isCourseCompleted;

            return View(course);
        }

        [HttpGet]
        public async Task<IActionResult> PreviewLessonAjax(int id)
        {
            var lesson = await _lessonRepository.GetByIdAsync(id);
            if (lesson == null)
                return Json(new { success = false, message = "Ders bulunamadı." });

            var isLoggedIn = User.Identity?.IsAuthenticated == true;
            var isAdmin = User.IsInRole("Admin");
            var isEnrolled = false;
            var isCompleted = false;
            int userId = 0;

            if (isLoggedIn)
            {
                userId = GetCurrentUserId();
                isEnrolled = await _context.CourseEnrollments
                    .AnyAsync(e => e.UserId == userId && e.CourseId == lesson.CourseId);
            }

            var canWatch = lesson.IsFreePreview || isAdmin || isEnrolled;

            if (!canWatch)
            {
                if (!isLoggedIn)
                {
                    return Json(new
                    {
                        success = false,
                        requireLogin = true,
                        message = "Bu dersi izlemek için önce giriş yapmalı ve kursa kayıt olmalısınız."
                    });
                }

                var course = await _context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == lesson.CourseId);
                var isPaid = course != null && course.Price > 0;

                return Json(new
                {
                    success = false,
                    requireEnroll = true,
                    isPaid = isPaid,
                    message = isPaid
                        ? "Bu ders kilitli. Tüm dersleri açmak için önce kursu satın almalısınız."
                        : "Bu ders kilitli. Tüm dersleri açmak için önce kursa ücretsiz kayıt olmalısınız."
                });
            }

            if (isLoggedIn && userId > 0)
            {
                isCompleted = await _context.LessonProgresses
                    .AnyAsync(p => p.UserId == userId && p.LessonId == lesson.Id && p.IsCompleted);

                await _logService.LogAsync("Ders İzleme", "Görüntüleme", $"'{lesson.Title}' dersi açıldı.");
            }

            var lessonDto = _mapper.Map<LessonPreviewDto>(lesson);
            lessonDto.IsCompleted = isCompleted;
            lessonDto.CanTrackProgress = isLoggedIn && (isAdmin || isEnrolled);

            return Json(new { success = true, data = lessonDto });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ToggleLessonProgressAjax(int lessonId)
        {
            var userId = GetCurrentUserId();
            if (userId <= 0)
                return Json(new { success = false, message = "Kullanıcı oturumu doğrulanamadı." });

            var lesson = await _context.Lessons
                .Include(l => l.Course)
                .FirstOrDefaultAsync(l => l.Id == lessonId);

            if (lesson == null)
                return Json(new { success = false, message = "Ders bulunamadı." });

            var isAdmin = User.IsInRole("Admin");
            var isEnrolled = await _context.CourseEnrollments
                .AnyAsync(e => e.UserId == userId && e.CourseId == lesson.CourseId);

            if (!isAdmin && !isEnrolled)
                return Json(new { success = false, message = "İlerleme kaydetmek için önce kursa kayıt olmalısınız." });

            var existing = await _context.LessonProgresses
                .FirstOrDefaultAsync(p => p.UserId == userId && p.LessonId == lessonId);

            bool nowCompleted;
            if (existing != null)
            {
                _context.LessonProgresses.Remove(existing);
                nowCompleted = false;
            }
            else
            {
                _context.LessonProgresses.Add(new LessonProgress
                {
                    UserId = userId,
                    LessonId = lessonId,
                    IsCompleted = true,
                    CompletedDate = DateTime.Now
                });
                nowCompleted = true;
            }

            await _context.SaveChangesAsync();

            var courseLessonIds = await _context.Lessons
                .Where(l => l.CourseId == lesson.CourseId)
                .Select(l => l.Id)
                .ToListAsync();

            var completedCount = await _context.LessonProgresses
                .CountAsync(p => p.UserId == userId && p.IsCompleted && courseLessonIds.Contains(p.LessonId));

            int totalCount = courseLessonIds.Count;
            int progressPercentage = totalCount > 0
                ? (int)Math.Round((completedCount * 100.0) / totalCount)
                : 0;
            bool isCourseCompleted = totalCount > 0 && completedCount >= totalCount;

            if (nowCompleted)
            {
                await _logService.LogAsync(
                    "İlerleme",
                    "Ders Tamamlandı",
                    $"'{lesson.Title}' dersi tamamlandı ({progressPercentage}%).");

                if (isCourseCompleted)
                {
                    await _logService.LogAsync(
                        "Sertifika",
                        "Kurs Tamamlandı",
                        $"'{lesson.Course?.Title ?? "Kurs"}' %100 tamamlandı ve sertifika almaya hak kazanıldı.");
                }
            }

            return Json(new
            {
                success = true,
                isCompleted = nowCompleted,
                completedCount = completedCount,
                totalCount = totalCount,
                progressPercentage = progressPercentage,
                isCourseCompleted = isCourseCompleted,
                message = nowCompleted
                    ? (isCourseCompleted
                        ? "Tebrikler! Kursu %100 tamamladınız, sertifikanız hazır!"
                        : "Ders tamamlandı olarak işaretlendi.")
                    : "Ders tamamlandı işareti kaldırıldı."
            });
        }

        [Authorize]
        public async Task<IActionResult> Certificate(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            var userId = user?.Id ?? GetCurrentUserId();

            var course = await _courseRepository.GetCourseWithDetailsAsync(courseId);
            if (course == null || (!course.IsPublished && !User.IsInRole("Admin")))
                return NotFound();

            var isAdmin = User.IsInRole("Admin");
            var isEnrolled = await _context.CourseEnrollments
                .AnyAsync(e => e.UserId == userId && e.CourseId == courseId);

            if (!isAdmin && !isEnrolled)
            {
                TempData["Error"] = "Sertifika görüntüleyebilmek için önce kursa kayıt olmalısınız.";
                return RedirectToAction("CourseDetail", new { id = courseId });
            }

            var courseLessonIds = course.Lessons?.Select(l => l.Id).ToList() ?? new List<int>();
            if (!courseLessonIds.Any())
            {
                TempData["Error"] = "Bu kursta henüz tamamlanacak ders bulunmuyor.";
                return RedirectToAction("CourseDetail", new { id = courseId });
            }

            var progresses = await _context.LessonProgresses
                .Where(p => p.UserId == userId && p.IsCompleted && courseLessonIds.Contains(p.LessonId))
                .ToListAsync();

            if (progresses.Count < courseLessonIds.Count)
            {
                TempData["Error"] = $"Sertifika alabilmek için tüm dersleri tamamlamalısınız ({progresses.Count}/{courseLessonIds.Count}).";
                return RedirectToAction("CourseDetail", new { id = courseId });
            }

            var completionDate = progresses.Max(p => p.CompletedDate);
            var studentName = !string.IsNullOrWhiteSpace(user?.FullName)
                ? user.FullName
                : (user?.UserName ?? User.Identity?.Name ?? "Öğrenci");

            var certificateCode = $"EP-{course.Id:D3}-{userId:D4}-{completionDate:yyyyMMdd}";

            ViewBag.StudentName = studentName;
            ViewBag.CompletionDate = completionDate;
            ViewBag.CertificateCode = certificateCode;
            ViewBag.TotalLessons = courseLessonIds.Count;
            ViewBag.TotalMinutes = course.Lessons?.Sum(l => l.DurationMinutes) ?? 0;

            return View(course);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> EnrollCourseAjax(
            int courseId,
            string? cardHolderName,
            string? cardNumber,
            string? expiryDate,
            string? cvv)
        {
            var userId = GetCurrentUserId();
            if (userId <= 0)
                return Json(new { success = false, message = "Kullanıcı oturumu doğrulanamadı." });

            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == courseId);
            if (course == null || (!course.IsPublished && !User.IsInRole("Admin")))
                return Json(new { success = false, message = "Kurs bulunamadı." });

            var alreadyEnrolled = await _context.CourseEnrollments
                .AnyAsync(e => e.UserId == userId && e.CourseId == course.Id);

            if (alreadyEnrolled)
                return Json(new { success = true, alreadyEnrolled = true, message = "Bu kursa zaten kayıtlısınız." });

            // Ücretli kurslar için demo ödeme formu doğrulaması
            if (course.Price > 0)
            {
                var holder = (cardHolderName ?? string.Empty).Trim();
                var digitsCard = Regex.Replace(cardNumber ?? string.Empty, @"\D", "");
                var exp = (expiryDate ?? string.Empty).Trim();
                var digitsCvv = Regex.Replace(cvv ?? string.Empty, @"\D", "");

                if (holder.Length < 3)
                    return Json(new { success = false, message = "Lütfen kart üzerindeki ad soyad bilgisini girin." });

                if (digitsCard.Length != 16)
                    return Json(new { success = false, message = "Kart numarası 16 haneli olmalıdır." });

                if (!Regex.IsMatch(exp, @"^(0[1-9]|1[0-2])\/\d{2}$"))
                    return Json(new { success = false, message = "Son kullanma tarihi AA/YY formatında olmalıdır (Örn: 08/28)." });

                if (digitsCvv.Length < 3 || digitsCvv.Length > 4)
                    return Json(new { success = false, message = "CVV kodu 3 veya 4 haneli olmalıdır." });
            }

            var enrollment = new CourseEnrollment
            {
                UserId = userId,
                CourseId = course.Id,
                PaidPrice = course.Price,
                EnrolledDate = DateTime.Now
            };

            _context.CourseEnrollments.Add(enrollment);
            await _context.SaveChangesAsync();

            if (course.Price > 0)
            {
                await _logService.LogAsync(
                    "Satış",
                    "Satın Alma",
                    $"'{course.Title}' kursu ₺{course.Price:N2} tutarıyla satın alındı.");
            }
            else
            {
                await _logService.LogAsync(
                    "Kayıt",
                    "Ücretsiz Kayıt",
                    $"'{course.Title}' ücretsiz kursuna kayıt olundu.");
            }

            return Json(new
            {
                success = true,
                message = course.Price > 0
                    ? $"Ödeme onaylandı! '{course.Title}' kursunun tüm dersleri açıldı."
                    : $"Kayıt tamamlandı! '{course.Title}' kursunun tüm dersleri açıldı."
            });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SaveReviewAjax(int courseId, int rating, string? comment)
        {
            var userId = GetCurrentUserId();
            if (userId <= 0)
                return Json(new { success = false, message = "Kullanıcı oturumu doğrulanamadı." });

            if (rating < 1 || rating > 5)
                return Json(new { success = false, message = "Lütfen 1 ile 5 arasında bir yıldız puanı seçin." });

            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == courseId);
            if (course == null || (!course.IsPublished && !User.IsInRole("Admin")))
                return Json(new { success = false, message = "Kurs bulunamadı." });

            var isAdmin = User.IsInRole("Admin");
            var isEnrolled = await _context.CourseEnrollments
                .AnyAsync(e => e.UserId == userId && e.CourseId == courseId);

            if (!isAdmin && !isEnrolled)
                return Json(new { success = false, message = "Puanlama ve yorum yapabilmek için önce kursa kayıt olmalısınız." });

            var cleanedComment = (comment ?? string.Empty).Trim();
            if (cleanedComment.Length > 1000)
                return Json(new { success = false, message = "Yorum en fazla 1000 karakter olabilir." });

            var existingReview = await _context.CourseReviews
                .FirstOrDefaultAsync(r => r.UserId == userId && r.CourseId == courseId);

            bool isUpdate = existingReview != null;

            if (existingReview != null)
            {
                existingReview.Rating = rating;
                existingReview.Comment = string.IsNullOrWhiteSpace(cleanedComment) ? null : cleanedComment;
                existingReview.UpdatedDate = DateTime.Now;
            }
            else
            {
                _context.CourseReviews.Add(new CourseReview
                {
                    UserId = userId,
                    CourseId = courseId,
                    Rating = rating,
                    Comment = string.IsNullOrWhiteSpace(cleanedComment) ? null : cleanedComment,
                    CreatedDate = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            await _logService.LogAsync(
                "Değerlendirme",
                isUpdate ? "Yorum Güncelleme" : "Yeni Değerlendirme",
                $"'{course.Title}' kursuna {rating}/5 puan verildi.");

            return Json(new
            {
                success = true,
                message = isUpdate
                    ? "Değerlendirmeniz güncellendi."
                    : "Değerlendirmeniz eklendi, teşekkür ederiz!"
            });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> DeleteReviewAjax(int reviewId)
        {
            var userId = GetCurrentUserId();
            var review = await _context.CourseReviews
                .Include(r => r.Course)
                .FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review == null)
                return Json(new { success = false, message = "Yorum bulunamadı." });

            if (review.UserId != userId && !User.IsInRole("Admin"))
                return Json(new { success = false, message = "Bu yorumu silme yetkiniz yok." });

            var courseTitle = review.Course?.Title ?? "Kurs";
            _context.CourseReviews.Remove(review);
            await _context.SaveChangesAsync();

            await _logService.LogAsync("Değerlendirme", "Yorum Silme", $"'{courseTitle}' kursundaki bir yorum silindi.");

            return Json(new { success = true, message = "Değerlendirme silindi." });
        }

        [Authorize]
        public async Task<IActionResult> StudentPortal()
        {
            var user = await _userManager.GetUserAsync(User);
            var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();
            var userId = user?.Id ?? GetCurrentUserId();

            var enrollments = await _context.CourseEnrollments
                .Include(e => e.Course)
                    .ThenInclude(c => c!.Category)
                .Where(e => e.UserId == userId)
                .OrderByDescending(e => e.EnrolledDate)
                .ToListAsync();

            var enrollmentDates = enrollments.ToDictionary(e => e.CourseId, e => e.EnrolledDate);
            var enrolledCourseIds = enrollments.Select(e => e.CourseId).ToHashSet();

            var allCourses = await _courseRepository.GetCoursesWithDetailsAsync();
            var publishedCourses = allCourses.Where(c => c.IsPublished).ToList();

            var myCourses = publishedCourses
                .Where(c => enrolledCourseIds.Contains(c.Id))
                .OrderByDescending(c => enrollmentDates[c.Id])
                .ToList();

            // Kurs bazlı ilerleme hesaplamaları
            var completedLessonIds = (await _context.LessonProgresses
                .Where(p => p.UserId == userId && p.IsCompleted)
                .Select(p => p.LessonId)
                .ToListAsync())
                .ToHashSet();

            var courseProgressMap = new Dictionary<int, int>();
            var courseCompletedLessonCounts = new Dictionary<int, int>();
            int totalCompletedLessons = 0;
            int completedCourseCount = 0;

            foreach (var course in myCourses)
            {
                var lessonIds = course.Lessons?.Select(l => l.Id).ToList() ?? new List<int>();
                int completedInCourse = lessonIds.Count(lid => completedLessonIds.Contains(lid));
                int pct = lessonIds.Count > 0
                    ? (int)Math.Round((completedInCourse * 100.0) / lessonIds.Count)
                    : 0;

                courseCompletedLessonCounts[course.Id] = completedInCourse;
                courseProgressMap[course.Id] = pct;
                totalCompletedLessons += completedInCourse;

                if (lessonIds.Count > 0 && completedInCourse >= lessonIds.Count)
                    completedCourseCount++;
            }

            var myCategoryIds = myCourses.Select(c => c.CategoryId).Distinct().ToHashSet();
            var categories = (await _categoryRepository.GetAllAsync())
                .Where(c => c.IsActive && myCategoryIds.Contains(c.Id))
                .OrderBy(c => c.Name)
                .ToList();

            var myReviewsCount = await _context.CourseReviews
                .CountAsync(r => r.UserId == userId);

            ViewBag.CurrentUser = user;
            ViewBag.UserRoles = roles;
            ViewBag.Categories = categories;
            ViewBag.EnrollmentDates = enrollmentDates;
            ViewBag.EnrollmentHistory = enrollments;
            ViewBag.TotalLessons = myCourses.Sum(c => c.Lessons?.Count ?? 0);
            ViewBag.TotalMinutes = myCourses.Sum(c => c.Lessons?.Sum(l => l.DurationMinutes) ?? 0);
            ViewBag.MyReviewsCount = myReviewsCount;
            ViewBag.AvailableCourseCount = publishedCourses.Count;

            // İlerleme ve sertifika istatistikleri
            ViewBag.CourseProgressMap = courseProgressMap;
            ViewBag.CourseCompletedLessonCounts = courseCompletedLessonCounts;
            ViewBag.TotalCompletedLessons = totalCompletedLessons;
            ViewBag.CompletedCourseCount = completedCourseCount;

            return View(myCourses);
        }
    }
}