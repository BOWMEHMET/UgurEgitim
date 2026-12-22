using System.ComponentModel.DataAnnotations;

namespace UgurEgitim.ViewModels
{
    public class RoleViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Rol adı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Rol adı 2-50 karakter arasında olmalıdır.")]
        [Display(Name = "Rol Adı")]
        public string Name { get; set; } = string.Empty;

        public int UserCount { get; set; }
        public bool IsSystemRole { get; set; }
    }
}
