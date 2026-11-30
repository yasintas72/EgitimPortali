using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EgitimPortali.Models
{
    public class Course
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kurs başlığı zorunludur.")]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Eğitmen adı zorunludur.")]
        [StringLength(100)]
        public string InstructorName { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        public bool IsPublished { get; set; } = true;

        [System.ComponentModel.DataAnnotations.StringLength(50)]
        public string Level { get; set; } = "Başlangıç";

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Foreign Key: Bu kurs hangi kategoriye ait?
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Bir kursun birden fazla dersi olabilir
        public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    }
}