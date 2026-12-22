using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UgurEgitim.Models
{
    public class Enrollment
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }

        [Required]
        public int CourseId { get; set; }
        public Course? Course { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Ödenen Tutar (TL)")]
        public decimal PricePaid { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime EnrolledDate { get; set; } = DateTime.Now;
    }
}
