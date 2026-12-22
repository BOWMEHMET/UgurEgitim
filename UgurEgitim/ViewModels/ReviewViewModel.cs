using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.ViewModels
{
    public class ReviewViewModel
    {
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; }

        public string UserId { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? UserProfileImageUrl { get; set; }
        public string CourseTitle { get; set; } = string.Empty;

        [Range(1, 5, ErrorMessage = "Lütfen 1 ile 5 arasında puan veriniz.")]
        [Display(Name = "Puan")]
        public int Rating { get; set; } = 5;

        [Required(ErrorMessage = "Yorum alanı boş bırakılamaz.")]
        [StringLength(1000, ErrorMessage = "Yorum en fazla 1000 karakter olabilir.")]
        [Display(Name = "Yorumunuz")]
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }
}
