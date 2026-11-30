using System.Text;
using EgitimPortali.Models;
using EgitimPortali.Repositories;
using EgitimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminReportController : Controller
    {
        private readonly ICourseRepository _courseRepository;
        private readonly IGenericRepository<AppUser> _userRepository;
        private readonly IActivityLogService _logService;

        public AdminReportController(
            ICourseRepository courseRepository,
            IGenericRepository<AppUser> userRepository,
            IActivityLogService logService)
        {
            _courseRepository = courseRepository;
            _userRepository = userRepository;
            _logService = logService;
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
            var users = (await _userRepository.GetAllAsync())
                .OrderBy(u => u.Id)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Kullanıcı No;Ad Soyad;E-posta;Rol");

            foreach (var u in users)
            {
                sb.AppendLine(string.Join(";",
                    u.Id,
                    EscapeCsv(u.FullName),
                    EscapeCsv(u.Email),
                    EscapeCsv(u.Role)));
            }

            await _logService.LogAsync("Rapor", "Dışa Aktar", $"Kullanıcılar Excel raporu indirildi ({users.Count} kayıt).", User.Identity?.Name ?? "Admin");

            var fileName = $"Kullanicilar_Raporu_{DateTime.Now:yyyyMMdd_HHmm}.csv";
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