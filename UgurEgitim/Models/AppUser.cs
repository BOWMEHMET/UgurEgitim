using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.Models
{
    public class AppUser : IdentityUser
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Profil Görseli")]
        public string? ProfileImageUrl { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Son Aktif Tarihi")]
        public DateTime? LastActiveDate { get; set; }

        public ICollection<Course> CreatedCourses { get; set; } = new List<Course>();
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
