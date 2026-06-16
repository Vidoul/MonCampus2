using System.ComponentModel.DataAnnotations;

namespace MonCampus2.Models
{
    /// <summary>Une formation créée par un membre, composée de sections ordonnées.</summary>
    public class Course
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le titre est obligatoire.")]
        [StringLength(120)]
        [Display(Name = "Titre")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Une courte description est obligatoire.")]
        [StringLength(2000)]
        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Catégorie")]
        public CourseCategory Category { get; set; } = CourseCategory.Autre;

        [Display(Name = "Niveau")]
        public CourseLevel Level { get; set; } = CourseLevel.Debutant;

        [Display(Name = "Image de couverture (URL)")]
        [StringLength(500)]
        public string? CoverImageUrl { get; set; }

        [Display(Name = "Publié")]
        public bool IsPublished { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Auteur
        public string AuthorId { get; set; } = string.Empty;
        public ApplicationUser? Author { get; set; }

        public ICollection<Section> Sections { get; set; } = new List<Section>();
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    }
}
