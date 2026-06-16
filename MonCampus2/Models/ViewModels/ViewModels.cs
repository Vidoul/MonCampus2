namespace MonCampus2.Models.ViewModels
{
    /// <summary>Carte d'un cours dans le catalogue / tableau de bord.</summary>
    public class CourseCardVm
    {
        public Course Course { get; set; } = null!;
        public int EnrollmentCount { get; set; }
        public int LessonCount { get; set; }
        public bool IsEnrolled { get; set; }
        public int ProgressPercent { get; set; }
    }

    /// <summary>Catalogue filtrable.</summary>
    public class CatalogVm
    {
        public List<CourseCardVm> Courses { get; set; } = new();
        public string? Query { get; set; }
        public CourseCategory? Category { get; set; }
        public CourseLevel? Level { get; set; }
    }

    /// <summary>Vue d'apprentissage : un cours, sa table des matières et la leçon active.</summary>
    public class LearnVm
    {
        public Course Course { get; set; } = null!;
        public Lesson? CurrentLesson { get; set; }
        public HashSet<int> CompletedLessonIds { get; set; } = new();
        public int ProgressPercent { get; set; }
        public int TotalLessons { get; set; }
        public bool IsEnrolled { get; set; }
        public bool IsAuthor { get; set; }
        public QuizAttempt? LastAttempt { get; set; }
    }

    /// <summary>Tableau de bord personnel.</summary>
    public class DashboardVm
    {
        public List<CourseCardVm> CreatedCourses { get; set; } = new();
        public List<CourseCardVm> EnrolledCourses { get; set; } = new();
        public List<QuizAttempt> RecentAttempts { get; set; } = new();
        public int TotalLearners { get; set; }
        public int CoursesCreated { get; set; }
        public int CoursesEnrolled { get; set; }
        public int QuizzesPassed { get; set; }
        public double AverageScore { get; set; }
    }

    /// <summary>Une ligne du classement d'un cours.</summary>
    public class LeaderboardRow
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int ProgressPercent { get; set; }
        public int BestQuizScore { get; set; }
        public int CompletedLessons { get; set; }
    }

    public class LeaderboardVm
    {
        public Course Course { get; set; } = null!;
        public List<LeaderboardRow> Rows { get; set; } = new();
    }

    /// <summary>Résultat détaillé d'une tentative de QCM (correction).</summary>
    public class QuizResultVm
    {
        public QuizAttempt Attempt { get; set; } = null!;
        public Quiz Quiz { get; set; } = null!;
        public int? LessonId { get; set; }
    }

    /// <summary>Suivi des élèves d'un cours (vue formateur).</summary>
    public class CourseStudentsVm
    {
        public Course Course { get; set; } = null!;
        public List<StudentProgressRow> Students { get; set; } = new();
        public int TotalLessons { get; set; }
        public int QuizCount { get; set; }
    }

    public class StudentProgressRow
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int CompletedLessons { get; set; }
        public int ProgressPercent { get; set; }
        public DateTime EnrolledAt { get; set; }
        public List<QuizAttempt> Attempts { get; set; } = new();
        public int? BestScore => Attempts.Count == 0 ? null : Attempts.Max(a => a.ScorePercent);
    }
}
