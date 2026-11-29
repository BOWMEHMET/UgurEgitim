using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Kullanıcı adı giriniz.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre giriniz.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}