using Microsoft.Identity.Client.NativeInterop;
using System.ComponentModel.DataAnnotations;

namespace EgitimPortali.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kategori adı zorunludur.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // Bir kategorinin birden fazla kursu olabilir (Navigation Property)
        public ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}