using EgitimPortali.Models;

namespace EgitimPortali.ViewModels
{
    public class DashboardViewModel
    {
        // Mevcut İçerik & Kullanıcı İstatistikleri
        public int TotalCategories { get; set; }
        public int TotalCourses { get; set; }
        public int PublishedCourses { get; set; }
        public int TotalLessons { get; set; }
        public int TotalUsers { get; set; }
        public int TotalDurationMinutes { get; set; }

        // Yeni Satış, Etkileşim & Başarı İstatistikleri
        public int TotalEnrollments { get; set; }
        public int PaidSalesCount { get; set; }
        public int FreeEnrollmentsCount { get; set; }
        public int UniqueEnrolledStudents { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalReviews { get; set; }
        public double AveragePlatformRating { get; set; }
        public int CompletedCourseCount { get; set; }

        // Tablolar
        public List<Course> RecentCourses { get; set; } = new();
        public List<ActivityLog> RecentLogs { get; set; } = new();
        public List<CourseEnrollment> RecentEnrollments { get; set; } = new();
        public List<TopCourseStatViewModel> TopCourses { get; set; } = new();

        // Chart.js Grafik Verileri
        public List<string> CategoryNames { get; set; } = new();
        public List<int> CategoryCourseCounts { get; set; } = new();
        public List<string> CourseTitles { get; set; } = new();
        public List<int> CourseLessonCounts { get; set; } = new();
    }

    public class TopCourseStatViewModel
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CategoryName { get; set; } = "-";
        public int EnrollmentCount { get; set; }
        public decimal Revenue { get; set; }
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
    }
}