using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.ViewModels
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "En fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Kullanıcı Adı")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = "E-Posta")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Rol")]
        public string Role { get; set; } = "User";

        [Display(Name = "Mevcut Profil Fotoğrafı")]
        public string? ProfileImageUrl { get; set; }

        [Display(Name = "Profil Fotoğrafını Değiştir")]
        public IFormFile? ProfileImageFile { get; set; }

        public DateTime CreatedDate { get; set; }
        public DateTime? LastActiveDate { get; set; }
        public int EnrolledCount { get; set; }
        public int CreatedCourseCount { get; set; }
        public int FavoriteCount { get; set; }
        public int CartCount { get; set; }
        public int ReviewCount { get; set; }
    }
}
