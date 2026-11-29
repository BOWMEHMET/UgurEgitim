using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.Models
{
    public class AppUser
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        public string Password { get; set; } = string.Empty;

        // "Admin" veya "User" değerini tutacak
        public string Role { get; set; } = "User";
    }
}