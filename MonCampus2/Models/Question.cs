using System.ComponentModel.DataAnnotations;

namespace MonCampus2.Models
{
    /// <summary>Une question d'un QCM avec ses options de réponse.</summary>
    public class Question
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "L'intitulé de la question est obligatoire.")]
        [StringLength(500)]
        [Display(Name = "Question")]
        public string Text { get; set; } = string.Empty;

        [Display(Name = "Type")]
        public QuestionType Type { get; set; } = QuestionType.ChoixUnique;

        [Range(1, 100)]
        [Display(Name = "Points")]
        public int Points { get; set; } = 1;

        [Display(Name = "Ordre")]
        public int Order { get; set; }

        public int QuizId { get; set; }
        public Quiz? Quiz { get; set; }

        public ICollection<AnswerOption> Options { get; set; } = new List<AnswerOption>();
    }
}
