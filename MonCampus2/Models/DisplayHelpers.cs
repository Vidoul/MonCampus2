namespace MonCampus2.Models
{
    /// <summary>Libellés français, clés d'icônes et classes Tailwind pour les énumérations.</summary>
    public static class DisplayHelpers
    {
        public static string Label(this CourseCategory c) => c switch
        {
            CourseCategory.Developpement => "Développement",
            CourseCategory.Bienetre => "Bien-être",
            _ => c.ToString()
        };

        public static string Label(this CourseLevel l) => l switch
        {
            CourseLevel.Debutant => "Débutant",
            CourseLevel.Intermediaire => "Intermédiaire",
            CourseLevel.Avance => "Avancé",
            _ => l.ToString()
        };

        public static string Label(this LessonType t) => t switch
        {
            LessonType.Texte => "Leçon",
            LessonType.Video => "Vidéo",
            LessonType.Lien => "Lien externe",
            LessonType.Document => "Document",
            LessonType.Quiz => "QCM",
            _ => t.ToString()
        };

        /// <summary>Clé d'icône (voir <see cref="Icons"/>) associée au type de leçon.</summary>
        public static string IconName(this LessonType t) => t switch
        {
            LessonType.Texte => "document-text",
            LessonType.Video => "play",
            LessonType.Lien => "link",
            LessonType.Document => "paper-clip",
            LessonType.Quiz => "clipboard-check",
            _ => "book-open"
        };

        public static string IconName(this CourseCategory c) => c switch
        {
            CourseCategory.Developpement => "code",
            CourseCategory.Design => "palette",
            CourseCategory.Marketing => "megaphone",
            CourseCategory.Business => "briefcase",
            CourseCategory.Langues => "language",
            CourseCategory.Sciences => "beaker",
            CourseCategory.Musique => "music",
            CourseCategory.Photographie => "camera",
            CourseCategory.Bienetre => "heart",
            _ => "book-open"
        };

        /// <summary>Classes Tailwind d'un badge de niveau (pastille colorée sobre).</summary>
        public static string BadgeClass(this CourseLevel l) => l switch
        {
            CourseLevel.Debutant => "bg-emerald-50 text-emerald-700 ring-emerald-600/20",
            CourseLevel.Intermediaire => "bg-amber-50 text-amber-700 ring-amber-600/20",
            CourseLevel.Avance => "bg-rose-50 text-rose-700 ring-rose-600/20",
            _ => "bg-slate-100 text-slate-600 ring-slate-500/20"
        };
    }
}
