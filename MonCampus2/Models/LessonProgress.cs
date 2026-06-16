namespace MonCampus2.Models
{
    /// <summary>Marque qu'un membre a terminé une leçon (suivi de progression).</summary>
    public class LessonProgress
    {
        public int Id { get; set; }

        public int LessonId { get; set; }
        public Lesson? Lesson { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
    }
}
