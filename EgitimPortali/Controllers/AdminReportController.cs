using System.Text;
using EgitimPortali.Data;
using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminReportController : Controller
    {
        private readonly ICourseRepository _courseRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly IActivityLogService _logService;
        private readonly AppDbContext _context;

        public AdminReportController(
            ICourseRepository courseRepository,
            UserManager<AppUser> userManager,
            IActivityLogService logService,
            AppDbContext context)
        {
            _courseRepository = courseRepository;
            _userManager = userManager;
            _logService = logService;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> ExportCourses()
        {
            var courses = (await _courseRepository.GetCoursesWithDetailsAsync())
                .OrderByDescending(c => c.CreatedDate)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Kurs No;Kurs Adı;Kategori;Seviye;Eğitmen;Ders Sayısı;Toplam Süre (dk);Fiyat (TL);Durum;Oluşturma Tarihi");

            foreach (var c in courses)
            {
                var lessonCount = c.Lessons?.Count ?? 0;
                var totalMinutes = c.Lessons?.Sum(l => l.DurationMinutes) ?? 0;
                var status = c.IsPublished ? "Yayında" : "Taslak";
                var price = c.Price == 0 ? "Ücretsiz" : c.Price.ToString("0.00");

                sb.AppendLine(string.Join(";",
                    c.Id,
                    EscapeCsv(c.Title),
                    EscapeCsv(c.Category?.Name ?? "-"),
                    EscapeCsv(string.IsNullOrWhiteSpace(c.Level) ? "Başlangıç" : c.Level),
                    EscapeCsv(c.InstructorName),
                    lessonCount,
                    totalMinutes,
                    price,
                    status,
                    c.CreatedDate.ToString("dd.MM.yyyy HH:mm")));
            }

            await _logService.LogAsync("Rapor", "Dışa Aktar", $"Kurslar Excel raporu indirildi ({courses.Count} kayıt).", User.Identity?.Name ?? "Admin");

            var fileName = $"Kurslar_Raporu_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return CreateCsvFile(sb.ToString(), fileName);
        }

        [HttpGet]
        public async Task<IActionResult> ExportLessons()
        {
            var courses = (await _courseRepository.GetCoursesWithDetailsAsync())
                .OrderBy(c => c.Title)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Kurs Adı;Kategori;Sıra;Ders Başlığı;Süre (dk);Erişim;Video URL");

            int totalLessons = 0;
            foreach (var c in courses)
            {
                var lessons = (c.Lessons ?? new List<Lesson>()).OrderBy(l => l.OrderIndex);
                foreach (var l in lessons)
                {
                    totalLessons++;
                    sb.AppendLine(string.Join(";",
                        EscapeCsv(c.Title),
                        EscapeCsv(c.Category?.Name ?? "-"),
                        l.OrderIndex,
                        EscapeCsv(l.Title),
                        l.DurationMinutes,
                        l.IsFreePreview ? "Ücretsiz Önizleme" : "Kayıtlı",
                        EscapeCsv(l.VideoUrl ?? "-")));
                }
            }

            await _logService.LogAsync("Rapor", "Dışa Aktar", $"Dersler ve müfredat Excel raporu indirildi ({totalLessons} ders).", User.Identity?.Name ?? "Admin");

            var fileName = $"Dersler_Raporu_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return CreateCsvFile(sb.ToString(), fileName);
        }

        [HttpGet]
        public async Task<IActionResult> ExportUsers()
        {
            var users = await _userManager.Users
                .OrderBy(u => u.Id)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Kullanıcı No;Ad Soyad;E-posta;Rol");

            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                var roleText = roles.Any() ? string.Join(", ", roles) : "Student";

                sb.AppendLine(string.Join(";",
                    u.Id,
                    EscapeCsv(u.FullName),
                    EscapeCsv(u.Email),
                    EscapeCsv(roleText)));
            }

            await _logService.LogAsync("Rapor", "Dışa Aktar", $"Kullanıcılar Excel raporu indirildi ({users.Count} kayıt).", User.Identity?.Name ?? "Admin");

            var fileName = $"Kullanicilar_Raporu_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return CreateCsvFile(sb.ToString(), fileName);
        }

        [HttpGet]
        public async Task<IActionResult> ExportEnrollments()
        {
            var enrollments = await _context.CourseEnrollments
                .Include(e => e.User)
                .Include(e => e.Course)
                    .ThenInclude(c => c!.Category)
                .Include(e => e.Course)
                    .ThenInclude(c => c!.Lessons)
                .OrderByDescending(e => e.EnrolledDate)
                .ToListAsync();

            var completedProgresses = await _context.LessonProgresses
                .AsNoTracking()
                .Where(p => p.IsCompleted)
                .Select(p => new { p.UserId, p.LessonId })
                .ToListAsync();

            var progressByUser = completedProgresses
                .GroupBy(p => p.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.LessonId).ToHashSet());

            var sb = new StringBuilder();
            sb.AppendLine("Kayıt No;Öğrenci;E-posta;Kurs;Kategori;İşlem Türü;Ödenen Tutar (TL);İlerleme (%);Durum;Kayıt Tarihi");

            foreach (var e in enrollments)
            {
                var studentName = !string.IsNullOrWhiteSpace(e.User?.FullName)
                    ? e.User.FullName
                    : (e.User?.UserName ?? $"Kullanıcı #{e.UserId}");
                var email = e.User?.Email ?? "-";
                var courseTitle = e.Course?.Title ?? $"Silinmiş Kurs (#{e.CourseId})";
                var categoryName = e.Course?.Category?.Name ?? "-";
                var typeText = e.PaidPrice > 0 ? "Satın Alma" : "Ücretsiz Kayıt";
                var paidText = e.PaidPrice > 0 ? e.PaidPrice.ToString("0.00") : "0,00";

                var courseLessonIds = e.Course?.Lessons?.Select(l => l.Id).ToList() ?? new List<int>();
                int completedCount = 0;
                if (courseLessonIds.Any() && progressByUser.TryGetValue(e.UserId, out var userDoneSet))
                {
                    completedCount = courseLessonIds.Count(lid => userDoneSet.Contains(lid));
                }

                int progressPct = courseLessonIds.Count > 0
                    ? (int)Math.Round((completedCount * 100.0) / courseLessonIds.Count)
                    : 0;

                string statusText = courseLessonIds.Count > 0 && completedCount >= courseLessonIds.Count
                    ? "Tamamlandı (Sertifikalı)"
                    : (completedCount > 0 ? "Devam Ediyor" : "Başlanmadı");

                sb.AppendLine(string.Join(";",
                    e.Id,
                    EscapeCsv(studentName),
                    EscapeCsv(email),
                    EscapeCsv(courseTitle),
                    EscapeCsv(categoryName),
                    typeText,
                    paidText,
                    progressPct,
                    statusText,
                    e.EnrolledDate.ToString("dd.MM.yyyy HH:mm")));
            }

            var totalRevenue = enrollments.Sum(x => x.PaidPrice);
            await _logService.LogAsync(
                "Rapor",
                "Dışa Aktar",
                $"Kayıtlar ve satışlar Excel raporu indirildi ({enrollments.Count} kayıt, Toplam: ₺{totalRevenue:N2}).",
                User.Identity?.Name ?? "Admin");

            var fileName = $"Kayitlar_Ve_Satislar_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return CreateCsvFile(sb.ToString(), fileName);
        }

        [HttpGet]
        public async Task<IActionResult> ExportReviews()
        {
            var reviews = await _context.CourseReviews
                .Include(r => r.User)
                .Include(r => r.Course)
                .OrderByDescending(r => r.UpdatedDate ?? r.CreatedDate)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Değerlendirme No;Öğrenci;E-posta;Kurs;Puan (1-5);Yorum;Tarih");

            foreach (var r in reviews)
            {
                var studentName = !string.IsNullOrWhiteSpace(r.User?.FullName)
                    ? r.User.FullName
                    : (r.User?.UserName ?? $"Kullanıcı #{r.UserId}");
                var email = r.User?.Email ?? "-";
                var courseTitle = r.Course?.Title ?? $"Silinmiş Kurs (#{r.CourseId})";
                var date = r.UpdatedDate ?? r.CreatedDate;

                sb.AppendLine(string.Join(";",
                    r.Id,
                    EscapeCsv(studentName),
                    EscapeCsv(email),
                    EscapeCsv(courseTitle),
                    r.Rating,
                    EscapeCsv(r.Comment ?? "-"),
                    date.ToString("dd.MM.yyyy HH:mm")));
            }

            await _logService.LogAsync(
                "Rapor",
                "Dışa Aktar",
                $"Kurs değerlendirmeleri Excel raporu indirildi ({reviews.Count} yorum).",
                User.Identity?.Name ?? "Admin");

            var fileName = $"Degerlendirmeler_Raporu_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return CreateCsvFile(sb.ToString(), fileName);
        }

        private static string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            var cleaned = value.Replace("\r", " ").Replace("\n", " ");
            if (cleaned.Contains(';') || cleaned.Contains('"'))
            {
                return $"\"{cleaned.Replace("\"", "\"\"")}\"";
            }
            return cleaned;
        }

        private FileContentResult CreateCsvFile(string csvContent, string fileName)
        {
            var preamble = Encoding.UTF8.GetPreamble();
            var contentBytes = Encoding.UTF8.GetBytes(csvContent);
            var resultBytes = new byte[preamble.Length + contentBytes.Length];

            Buffer.BlockCopy(preamble, 0, resultBytes, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, resultBytes, preamble.Length, contentBytes.Length);

            return File(resultBytes, "text/csv; charset=utf-8", fileName);
        }
    }
}