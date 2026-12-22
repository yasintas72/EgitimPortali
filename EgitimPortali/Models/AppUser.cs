using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace EgitimPortali.Models
{
    public class AppUser : IdentityUser<int>
    {
        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;
    }
}