using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.ViewModels
{
    public class CourseFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Eğitim adı zorunludur.")]
        [StringLength(150, ErrorMessage = "En fazla 150 karakter olabilir.")]
        [Display(Name = "Eğitim Adı")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kısa açıklama zorunludur.")]
        [StringLength(250, ErrorMessage = "En fazla 250 karakter olabilir.")]
        [Display(Name = "Kısa Açıklama")]
        public string ShortDescription { get; set; } = string.Empty;

        [Required(ErrorMessage = "Eğitim bilgisi zorunludur.")]
        [Display(Name = "Eğitim Bilgisi (Detay)")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ücret zorunludur.")]
        [Range(0, 1000000, ErrorMessage = "Lütfen geçerli bir fiyat giriniz.")]
        [Display(Name = "Eğitim Fiyatı (TL)")]
        public decimal Price { get; set; }

        [StringLength(50)]
        [Display(Name = "Eğitim Seviyesi")]
        public string Level { get; set; } = "Tüm Seviyeler";

        [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir kategori seçiniz.")]
        [Display(Name = "Eğitim Kategorisi")]
        public int CategoryId { get; set; }

        [Display(Name = "Mevcut Görsel")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Eğitim Görseli")]
        public IFormFile? ImageFile { get; set; }

        [Display(Name = "Yayında (Aktif)")]
        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; }

        // Kategori açılır listesi veritabanından dinamik doldurulur
        public List<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    }
}
