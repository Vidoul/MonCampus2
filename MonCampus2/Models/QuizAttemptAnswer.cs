namespace MonCampus2.Models
{
    /// <summary>Réponse donnée à une question lors d'une tentative de QCM.</summary>
    public class QuizAttemptAnswer
    {
        public int Id { get; set; }

        public int QuizAttemptId { get; set; }
        public QuizAttempt? QuizAttempt { get; set; }

        public int QuestionId { get; set; }
        public Question? Question { get; set; }

        /// <summary>Identifiants des options cochées, séparés par des virgules.</summary>
        public string SelectedOptionIds { get; set; } = string.Empty;

        public bool IsCorrect { get; set; }
    }
}
