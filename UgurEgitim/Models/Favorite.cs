namespace UgurEgitim.Models
{
    public class Favorite
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public Course? Course { get; set; }
        public DateTime AddedDate { get; set; } = DateTime.Now;
    }
}
