namespace EgitimPortali.ViewModels
{
    public class LessonPreviewDto
    {
        public int Id { get; set; }
        public int OrderIndex { get; set; }
        public string Title { get; set; } = string.Empty;
        public string VideoUrl { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public bool IsFreePreview { get; set; }
        public bool IsCompleted { get; set; }
        public bool CanTrackProgress { get; set; }
    }

    public class EnrollmentSummaryDto
    {
        public int Id { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string CategoryName { get; set; } = "-";
        public decimal PaidPrice { get; set; }
        public DateTime EnrolledDate { get; set; }
    }

    public class ReviewSummaryDto
    {
        public int Id { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime ReviewDate { get; set; }
    }
}