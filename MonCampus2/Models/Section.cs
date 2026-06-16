using System.ComponentModel.DataAnnotations;

namespace MonCampus2.Models
{
    /// <summary>Section (chapitre) d'un cours, regroupant des leçons ordonnées.</summary>
    public class Section
    {
        public int Id { get; set; }

        [Required]
        [StringLength(120)]
        [Display(Name = "Titre de la section")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Ordre")]
        public int Order { get; set; }

        public int CourseId { get; set; }
        public Course? Course { get; set; }

        public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    }
}
