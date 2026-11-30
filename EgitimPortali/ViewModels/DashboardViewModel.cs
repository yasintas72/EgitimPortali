using EgitimPortali.Models;

namespace EgitimPortali.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalCategories { get; set; }
        public int TotalCourses { get; set; }
        public int PublishedCourses { get; set; }
        public int TotalLessons { get; set; }
        public int TotalUsers { get; set; }
        public int TotalDurationMinutes { get; set; }

        public List<Course> RecentCourses { get; set; } = new();

        public List<ActivityLog> RecentLogs { get; set; } = new();

        // Chart.js Grafik Verileri
        public List<string> CategoryNames { get; set; } = new();
        public List<int> CategoryCourseCounts { get; set; } = new();
        public List<string> CourseTitles { get; set; } = new();
        public List<int> CourseLessonCounts { get; set; } = new();
    }
}