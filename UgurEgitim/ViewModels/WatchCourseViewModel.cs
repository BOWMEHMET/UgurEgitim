namespace UgurEgitim.ViewModels
{
    public class WatchCourseViewModel
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string CreatorName { get; set; } = string.Empty;
        public bool IsEnrolledOrOwner { get; set; }
        public LessonViewModel? ActiveLesson { get; set; }
        public List<LessonViewModel> Lessons { get; set; } = new List<LessonViewModel>();
        public int TotalDurationMinutes { get; set; }
    }
}
