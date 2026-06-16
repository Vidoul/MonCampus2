using System.ComponentModel.DataAnnotations;

namespace MonCampus2.Models
{
    /// <summary>Une option de réponse proposée pour une question.</summary>
    public class AnswerOption
    {
        public int Id { get; set; }

        [Required]
        [StringLength(300)]
        [Display(Name = "Réponse")]
        public string Text { get; set; } = string.Empty;

        [Display(Name = "Bonne réponse")]
        public bool IsCorrect { get; set; }

        public int Order { get; set; }

        public int QuestionId { get; set; }
        public Question? Question { get; set; }
    }
}
