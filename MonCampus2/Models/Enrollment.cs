namespace MonCampus2.Models
{
    /// <summary>Inscription d'un membre à un cours.</summary>
    public class Enrollment
    {
        public int Id { get; set; }

        public int CourseId { get; set; }
        public Course? Course { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    }
}
