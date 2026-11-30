using System.ComponentModel.DataAnnotations;

namespace EgitimPortali.Models
{
    public class AppUser
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string Role { get; set; } = "Student"; // "Admin" veya "Student"
    }
}