using System.ComponentModel.DataAnnotations;

namespace MonCampus2.Models
{
    /// <summary>
    /// Brique de contenu d'une section. Selon son <see cref="Type"/> elle porte
    /// du texte, une URL (vidéo/lien), un document joint ou un quiz.
    /// </summary>
    public class Lesson
    {
        public int Id { get; set; }

        [Required]
        [StringLength(160)]
        [Display(Name = "Titre de la leçon")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Type de contenu")]
        public LessonType Type { get; set; } = LessonType.Texte;

        [Display(Name = "Ordre")]
        public int Order { get; set; }

        // Type = Texte
        [Display(Name = "Contenu")]
        public string? TextContent { get; set; }

        // Type = Video ou Lien
        [Display(Name = "URL")]
        [StringLength(1000)]
        public string? Url { get; set; }

        // Type = Document (fichier téléversé dans wwwroot/uploads)
        public string? DocumentPath { get; set; }
        public string? DocumentName { get; set; }

        // Type = Quiz
        public int? QuizId { get; set; }
        public Quiz? Quiz { get; set; }

        public int SectionId { get; set; }
        public Section? Section { get; set; }
    }
}
