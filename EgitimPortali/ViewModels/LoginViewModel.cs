using System.ComponentModel.DataAnnotations;

namespace EgitimPortali.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "E-posta veya kullanıcı adı zorunludur.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre alanı zorunludur.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}