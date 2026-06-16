using Microsoft.AspNetCore.Identity;

namespace MonCampus2.Models
{
    /// <summary>
    /// Membre de la communauté MonCampus. Un même utilisateur peut à la fois
    /// créer des formations et s'inscrire à celles des autres.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }

        public string? Bio { get; set; }

        public string? AvatarUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Cours créés par ce membre
        public ICollection<Course> CreatedCourses { get; set; } = new List<Course>();

        // Inscriptions de ce membre à des cours
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();

        /// <summary>Nom affiché : le nom complet si renseigné, sinon la partie locale de l'email.</summary>
        public string DisplayName => string.IsNullOrWhiteSpace(FullName)
            ? (Email ?? UserName ?? "Membre").Split('@')[0]
            : FullName!;
    }
}
