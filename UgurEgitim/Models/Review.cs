using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.Models
{
    public class Review
    {
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; }
        public Course? Course { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }

        [Range(1, 5, ErrorMessage = "Puan 1 ile 5 arasında olmalıdır.")]
        [Display(Name = "Puan (1-5)")]
        public int Rating { get; set; } = 5;

        [Required(ErrorMessage = "Yorum metni zorunludur.")]
        [StringLength(1000, ErrorMessage = "Yorum en fazla 1000 karakter olabilir.")]
        [Display(Name = "Yorumunuz")]
        public string Comment { get; set; } = string.Empty;

        [Display(Name = "Tarih")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Güncellenme Tarihi")]
        public DateTime? UpdatedDate { get; set; }
    }
}
