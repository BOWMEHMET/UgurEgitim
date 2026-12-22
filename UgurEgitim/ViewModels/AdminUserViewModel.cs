namespace UgurEgitim.ViewModels
{
    public class AdminUserViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public string Role { get; set; } = "User";
        public bool IsLockedOut { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? LastActiveDate { get; set; }
        public int CourseCount { get; set; }
        public int EnrollmentCount { get; set; }
        public int CartCount { get; set; }
        public int FavoriteCount { get; set; }
        public int ReviewCount { get; set; }
    }
}
