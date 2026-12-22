namespace UgurEgitim.ViewModels
{
    public class CourseDetailViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string ShortDescription { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Level { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? CreatorUserId { get; set; }
        public string CreatorName { get; set; } = string.Empty;
        public string CreatorUserName { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public bool IsActive { get; set; }
        public bool IsFavorite { get; set; }
        public bool IsInCart { get; set; }
        public bool IsEnrolled { get; set; }
        public bool CanManage { get; set; }
        public int FavoriteCount { get; set; }
        public int EnrollmentCount { get; set; }
        public int TotalDurationMinutes { get; set; }
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public List<LessonViewModel> Lessons { get; set; } = new List<LessonViewModel>();
        public List<ReviewViewModel> Reviews { get; set; } = new List<ReviewViewModel>();
        public ReviewViewModel? CurrentUserReview { get; set; }
    }
}
