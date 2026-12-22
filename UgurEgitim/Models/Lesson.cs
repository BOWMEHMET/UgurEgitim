using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.Models
{
    public class Lesson
    {
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; }
        public Course? Course { get; set; }

        [Required(ErrorMessage = "Ders başlığı zorunludur.")]
        [StringLength(150, ErrorMessage = "En fazla 150 karakter olabilir.")]
        [Display(Name = "Ders Başlığı")]
        public string Title { get; set; } = string.Empty;

        [Range(1, 600, ErrorMessage = "Süre 1 ile 600 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (Dakika)")]
        public int DurationMinutes { get; set; } = 10;

        [StringLength(300)]
        [Display(Name = "Video Bağlantısı (YouTube URL - İsteğe Bağlı)")]
        public string? VideoUrl { get; set; }

        [Display(Name = "Ders İçeriği / Notlar")]
        public string? TextContent { get; set; }

        [Range(1, 999, ErrorMessage = "Sıra numarası 1-999 arasında olmalıdır.")]
        [Display(Name = "Ders Sırası")]
        public int OrderIndex { get; set; } = 1;

        [Display(Name = "Ücretsiz Önizlemeye Açık")]
        public bool IsFreePreview { get; set; }

        [Display(Name = "Eklenme Tarihi")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}
