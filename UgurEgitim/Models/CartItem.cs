using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.Models
{
    public class CartItem
    {
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; }
        public Course? Course { get; set; }

        // Sepet öğesi artık hangi kullanıcıya aitse ona bağlanıyor (AspNetUsers.Id)
        [Required]
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }

        [Display(Name = "Sepete Eklenme Tarihi")]
        public DateTime AddedDate { get; set; } = DateTime.Now;
    }
}
