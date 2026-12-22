using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UgurEgitim.Models
{
    public class Course
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Eğitim adı zorunludur.")]
        [StringLength(150)]
        [Display(Name = "Eğitim Adı")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kısa açıklama zorunludur.")]
        [StringLength(250)]
        [Display(Name = "Kısa Açıklama")]
        public string ShortDescription { get; set; } = string.Empty;

        [Required(ErrorMessage = "Eğitim bilgisi zorunludur.")]
        [Display(Name = "Eğitim Bilgisi (Detay)")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ücret zorunludur.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Eğitim Fiyatı (TL)")]
        public decimal Price { get; set; }

        [StringLength(50)]
        [Display(Name = "Eğitim Seviyesi")]
        public string Level { get; set; } = "Tüm Seviyeler";

        [Display(Name = "Eğitim Görseli")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Düzenleme Tarihi")]
        public DateTime? UpdatedDate { get; set; }

        [Display(Name = "Yayında (Aktif)")]
        public bool IsActive { get; set; } = true;

        [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
        [Display(Name = "Eğitim Kategorisi")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        [Display(Name = "Oluşturan Kullanıcı")]
        public string? CreatorUserId { get; set; }
        public AppUser? CreatorUser { get; set; }

        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
