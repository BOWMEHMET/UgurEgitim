namespace UgurEgitim.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalAdmins { get; set; }
        public int TotalInstructors { get; set; }
        public int TotalStudents { get; set; }
        public int TotalRoles { get; set; }
        public int TotalCourses { get; set; }
        public int ActiveCourses { get; set; }
        public int TotalCategories { get; set; }
        public int TotalLessons { get; set; }
        public int TotalEnrollments { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalReviews { get; set; }
        public int TotalCartItems { get; set; }
        public int TotalFavorites { get; set; }

        public List<AdminUserViewModel> RecentUsers { get; set; } = new List<AdminUserViewModel>();
        public List<CourseCardViewModel> RecentCourses { get; set; } = new List<CourseCardViewModel>();
    }
}
