namespace UgurEgitim.ViewModels
{
    public class ActivityItemViewModel
    {
        public int Id { get; set; }
        public string ActivityType { get; set; } = string.Empty; // "Sepet", "Favori", "Kayıt"
        public string UserId { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public decimal CoursePrice { get; set; }
        public DateTime AddedDate { get; set; }
    }
}
