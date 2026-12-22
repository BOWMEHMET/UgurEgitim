namespace UgurEgitim.ViewModels
{
    public class CourseCardViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string ShortDescription { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Level { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public bool CategoryIsActive { get; set; } = true;
        public string? CreatorUserId { get; set; }
        public string CreatorName { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public bool IsActive { get; set; }
        public bool IsFavorite { get; set; }
        public bool IsInCart { get; set; }
        public bool IsEnrolled { get; set; }
        public int FavoriteCount { get; set; }
        public int CartCount { get; set; }
        public int EnrollmentCount { get; set; }
        public int LessonCount { get; set; }
        public int TotalDurationMinutes { get; set; }
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
    }
}
