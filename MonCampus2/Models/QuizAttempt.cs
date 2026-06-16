namespace MonCampus2.Models
{
    /// <summary>Une tentative de QCM par un membre (historique + score).</summary>
    public class QuizAttempt
    {
        public int Id { get; set; }

        public int QuizId { get; set; }
        public Quiz? Quiz { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? SubmittedAt { get; set; }

        /// <summary>Score en pourcentage (0-100).</summary>
        public int ScorePercent { get; set; }

        public int EarnedPoints { get; set; }
        public int TotalPoints { get; set; }

        public bool Passed { get; set; }

        public ICollection<QuizAttemptAnswer> Answers { get; set; } = new List<QuizAttemptAnswer>();
    }
}
