namespace MonCampus2.Models
{
    /// <summary>Catégorie thématique d'un cours (sert au filtrage du catalogue).</summary>
    public enum CourseCategory
    {
        Developpement,
        Design,
        Marketing,
        Business,
        Langues,
        Sciences,
        Musique,
        Photographie,
        Bienetre,
        Autre
    }

    /// <summary>Niveau de difficulté d'un cours.</summary>
    public enum CourseLevel
    {
        Debutant,
        Intermediaire,
        Avance
    }

    /// <summary>Type d'une leçon : conditionne le contenu affiché à l'apprenant.</summary>
    public enum LessonType
    {
        Texte,
        Video,
        Lien,
        Document,
        Quiz
    }

    /// <summary>Une question peut accepter une seule ou plusieurs bonnes réponses.</summary>
    public enum QuestionType
    {
        ChoixUnique,
        ChoixMultiple
    }
}
