using System.ComponentModel.DataAnnotations;

namespace EgitimPortali.Models
{
    public class Lesson
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ders başlığı zorunludur.")]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        public string? VideoUrl { get; set; }

        public int DurationMinutes { get; set; }

        public int OrderIndex { get; set; }

        public string? Content { get; set; }

        public bool IsFreePreview { get; set; } = false;

        // Foreign Key: Bu ders hangi kursa ait?
        public int CourseId { get; set; }
        public Course? Course { get; set; }
    }
}