using System.ComponentModel.DataAnnotations;

namespace EgitimPortali.Models
{
    public class ActivityLog
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string UserName { get; set; } = "Sistem";

        [Required]
        [StringLength(50)]
        public string Module { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string ActionType { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}