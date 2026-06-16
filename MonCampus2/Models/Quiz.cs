using System.ComponentModel.DataAnnotations;

namespace MonCampus2.Models
{
    /// <summary>QCM rattaché à une leçon de type Quiz.</summary>
    public class Quiz
    {
        public int Id { get; set; }

        [Required]
        [StringLength(160)]
        [Display(Name = "Titre du QCM")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Consignes")]
        public string? Description { get; set; }

        [Range(0, 100)]
        [Display(Name = "Score de réussite (%)")]
        public int PassingScore { get; set; } = 50;

        [Range(0, 240)]
        [Display(Name = "Limite de temps (minutes, 0 = aucune)")]
        public int TimeLimitMinutes { get; set; }

        public ICollection<Question> Questions { get; set; } = new List<Question>();
    }
}
