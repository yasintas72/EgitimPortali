namespace EgitimPortali.Models
{
    public class LessonProgress
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public int LessonId { get; set; }
        public Lesson? Lesson { get; set; }

        public bool IsCompleted { get; set; } = true;
        public DateTime CompletedDate { get; set; } = DateTime.Now;
    }
}