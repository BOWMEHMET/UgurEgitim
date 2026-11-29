using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.Models
{
    public class Course
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Eğitim adı zorunludur.")]
        [Display(Name = "Eğitim Adı")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
        [Display(Name = "Eğitim Kategorisi")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kısa açıklama zorunludur.")]
        [Display(Name = "Kısa Açıklama")]
        public string ShortDescription { get; set; } = string.Empty;

        [Required(ErrorMessage = "Eğitim bilgisi zorunludur.")]
        [Display(Name = "Eğitim Bilgisi (Detay)")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ücret zorunludur.")]
        [Display(Name = "Eğitim Fiyatı (TL)")]
        public decimal Price { get; set; }

        [Display(Name = "Eğitmen Adı")]
        public string Instructor { get; set; } = "Mehmet Uğur";

        [Display(Name = "Eğitim Görseli")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Düzenleme Tarihi")]
        public DateTime? UpdatedDate { get; set; }

        public bool IsActive { get; set; } = true;
    }
}