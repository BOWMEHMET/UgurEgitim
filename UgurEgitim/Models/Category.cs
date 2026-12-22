using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kategori adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Kategori Adı")]
        public string Name { get; set; } = string.Empty;

        [StringLength(300)]
        [Display(Name = "Kategori Açıklaması")]
        public string? Description { get; set; }

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Aktif mi?")]
        public bool IsActive { get; set; } = true;

        // Bir kategoride birden fazla eğitim olabilir (1-N İlişki)
        public ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}
