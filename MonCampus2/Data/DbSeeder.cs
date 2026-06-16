using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MonCampus2.Models;

namespace MonCampus2.Data
{
    /// <summary>
    /// Initialise une base de démonstration riche : plusieurs formateurs, des cours
    /// variés, des élèves inscrits, leur progression et leurs tentatives de QCM.
    /// Ne s'exécute que si la base ne contient encore aucun cours.
    /// </summary>
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();

            if (await db.Courses.AnyAsync()) return;

            // --- Membres ---------------------------------------------------------
            async Task<ApplicationUser> User(string email, string pwd, string name, string? bio = null)
            {
                var u = await users.FindByEmailAsync(email);
                if (u != null) return u;
                u = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name, Bio = bio };
                await users.CreateAsync(u, pwd);
                return u;
            }

            // Formateurs
            var camille = await User("demo@moncampus.fr", "Demo123!", "Camille Démo", "Formatrice en développement, passionnée de pédagogie.");
            var sophie = await User("sophie.dev@moncampus.fr", "Formateur123!", "Sophie Martin", "Développeuse web full-stack.");
            var marie = await User("marie.design@moncampus.fr", "Formateur123!", "Marie Lefèvre", "Directrice artistique et formatrice en design.");
            var thomas = await User("thomas.pro@moncampus.fr", "Formateur123!", "Thomas Bernard", "Consultant en marketing et gestion de projet.");

            // Élèves
            var lucas = await User("lucas.eleve@moncampus.fr", "Eleve123!", "Lucas Petit");
            var emma = await User("emma.eleve@moncampus.fr", "Eleve123!", "Emma Roux");
            var noah = await User("noah.eleve@moncampus.fr", "Eleve123!", "Noah Garcia");
            var lea = await User("lea.eleve@moncampus.fr", "Eleve123!", "Léa Moreau");
            var hugo = await User("hugo.eleve@moncampus.fr", "Eleve123!", "Hugo Fontaine");

            // --- Fabriques de contenu -------------------------------------------
            int qOrder;
            Question Q(string text, QuestionType type, int points, params (string txt, bool ok)[] opts)
            {
                var q = new Question { Text = text, Type = type, Points = points, Order = qOrder++ };
                int oo = 0;
                foreach (var (txt, ok) in opts)
                    q.Options.Add(new AnswerOption { Text = txt, IsCorrect = ok, Order = oo++ });
                return q;
            }

            Lesson Text(string title, int order, string html) =>
                new() { Title = title, Type = LessonType.Texte, Order = order, TextContent = html };
            Lesson Video(string title, int order, string url) =>
                new() { Title = title, Type = LessonType.Video, Order = order, Url = url };
            Lesson Link(string title, int order, string url) =>
                new() { Title = title, Type = LessonType.Lien, Order = order, Url = url };

            // --- Cours -----------------------------------------------------------
            qOrder = 0;
            var cSharp = new Course
            {
                Title = "Découvrir le C# en douceur",
                Description = "Une introduction conviviale au langage C# : variables, types, conditions et boucles. Idéal pour débuter la programmation.",
                Category = CourseCategory.Developpement,
                Level = CourseLevel.Debutant,
                IsPublished = true,
                AuthorId = camille.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-30),
                Sections =
                {
                    new Section { Title = "Premiers pas", Order = 0, Lessons =
                    {
                        Text("Qu'est-ce que le C# ?", 0, "<p>Le <strong>C#</strong> est un langage moderne et orienté objet créé par Microsoft. Il sert à créer des applications web, mobiles, de bureau et des jeux.</p><p>Dans ce cours, vous écrirez vos premières lignes de code.</p>"),
                        Video("Installer son environnement", 1, "https://www.youtube.com/watch?v=dQw4w9WgXcQ"),
                        Link("Documentation officielle C#", 2, "https://learn.microsoft.com/dotnet/csharp/")
                    }},
                    new Section { Title = "Les bases du langage", Order = 1, Lessons =
                    {
                        Text("Variables et types", 0, "<p>Une <code>variable</code> stocke une valeur. Les types courants sont <code>int</code>, <code>double</code>, <code>string</code> et <code>bool</code>.</p>"),
                        new Lesson { Title = "QCM : les bases du C#", Type = LessonType.Quiz, Order = 1, Quiz = new Quiz
                        {
                            Title = "QCM : les bases du C#", Description = "Validez vos connaissances fondamentales.", PassingScore = 50,
                            Questions =
                            {
                                Q("Qui a créé le langage C# ?", QuestionType.ChoixUnique, 1, ("Microsoft", true), ("Google", false), ("Apple", false)),
                                Q("Lesquels sont des types numériques ?", QuestionType.ChoixMultiple, 2, ("int", true), ("double", true), ("string", false)),
                                Q("Quel mot-clé déclare une constante ?", QuestionType.ChoixUnique, 1, ("const", true), ("var", false), ("static", false))
                            }
                        }}
                    }}
                }
            };

            qOrder = 0;
            var algo = new Course
            {
                Title = "Algorithmique : penser comme un développeur",
                Description = "Apprenez à décomposer un problème, écrire un algorithme clair et raisonner sur sa complexité.",
                Category = CourseCategory.Developpement,
                Level = CourseLevel.Intermediaire,
                IsPublished = true,
                AuthorId = camille.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-20),
                Sections =
                {
                    new Section { Title = "Fondations", Order = 0, Lessons =
                    {
                        Text("Qu'est-ce qu'un algorithme ?", 0, "<p>Un <strong>algorithme</strong> est une suite finie d'instructions permettant de résoudre un problème.</p>"),
                        Text("Les structures de contrôle", 1, "<p>Conditions (<code>if</code>), boucles (<code>for</code>, <code>while</code>) et fonctions structurent un programme.</p>"),
                        new Lesson { Title = "QCM : raisonnement algorithmique", Type = LessonType.Quiz, Order = 2, Quiz = new Quiz
                        {
                            Title = "QCM : raisonnement algorithmique", PassingScore = 60,
                            Questions =
                            {
                                Q("Quelle structure répète des instructions ?", QuestionType.ChoixUnique, 1, ("Une boucle", true), ("Une variable", false), ("Un commentaire", false)),
                                Q("Que vaut la complexité d'un parcours simple de tableau ?", QuestionType.ChoixUnique, 2, ("O(n)", true), ("O(1)", false), ("O(n²)", false))
                            }
                        }}
                    }}
                }
            };

            qOrder = 0;
            var web = new Course
            {
                Title = "HTML & CSS pour débutants",
                Description = "Construisez vos premières pages web : structure HTML, mise en forme CSS et bonnes pratiques responsive.",
                Category = CourseCategory.Developpement,
                Level = CourseLevel.Debutant,
                IsPublished = true,
                AuthorId = sophie.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-25),
                Sections =
                {
                    new Section { Title = "Le langage HTML", Order = 0, Lessons =
                    {
                        Text("La structure d'une page", 0, "<p>Une page HTML est composée de <code>balises</code> imbriquées : <code>html</code>, <code>head</code>, <code>body</code>.</p>"),
                        Link("Référence HTML (MDN)", 1, "https://developer.mozilla.org/fr/docs/Web/HTML"),
                        new Lesson { Title = "QCM : bases du web", Type = LessonType.Quiz, Order = 2, Quiz = new Quiz
                        {
                            Title = "QCM : bases du web", PassingScore = 50,
                            Questions =
                            {
                                Q("Que signifie HTML ?", QuestionType.ChoixUnique, 1, ("HyperText Markup Language", true), ("High Tech Modern Language", false), ("Home Tool Markup Language", false)),
                                Q("Quelle balise crée un lien ?", QuestionType.ChoixUnique, 1, ("a", true), ("p", false), ("div", false))
                            }
                        }}
                    }}
                }
            };

            qOrder = 0;
            var design = new Course
            {
                Title = "Les fondamentaux du design graphique",
                Description = "Couleur, typographie, composition : maîtrisez les bases pour créer des visuels équilibrés et professionnels.",
                Category = CourseCategory.Design,
                Level = CourseLevel.Debutant,
                IsPublished = true,
                AuthorId = marie.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-15),
                Sections =
                {
                    new Section { Title = "Voir comme un designer", Order = 0, Lessons =
                    {
                        Text("La théorie des couleurs", 0, "<p>Le cercle chromatique aide à choisir des palettes harmonieuses : complémentaires, analogues, triadiques.</p>"),
                        Text("La typographie", 1, "<p>Choisir une police lisible et hiérarchiser l'information est essentiel.</p>"),
                        new Lesson { Title = "QCM : culture design", Type = LessonType.Quiz, Order = 2, Quiz = new Quiz
                        {
                            Title = "QCM : culture design", PassingScore = 50,
                            Questions =
                            {
                                Q("Quelles couleurs sont complémentaires ?", QuestionType.ChoixUnique, 1, ("Bleu et orange", true), ("Bleu et vert", false), ("Rouge et rose", false)),
                                Q("Qu'est-ce qu'une police « serif » ?", QuestionType.ChoixUnique, 1, ("Une police à empattements", true), ("Une police sans contour", false), ("Une police manuscrite", false))
                            }
                        }}
                    }}
                }
            };

            qOrder = 0;
            var marketing = new Course
            {
                Title = "Marketing digital : premiers pas",
                Description = "Découvrez les leviers du marketing en ligne : SEO, réseaux sociaux, e-mailing et mesure de la performance.",
                Category = CourseCategory.Marketing,
                Level = CourseLevel.Debutant,
                IsPublished = true,
                AuthorId = thomas.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                Sections =
                {
                    new Section { Title = "Panorama", Order = 0, Lessons =
                    {
                        Text("Les canaux du marketing digital", 0, "<p>SEO, SEA, réseaux sociaux, e-mailing : chaque canal a ses usages et ses indicateurs.</p>"),
                        new Lesson { Title = "QCM : vocabulaire marketing", Type = LessonType.Quiz, Order = 1, Quiz = new Quiz
                        {
                            Title = "QCM : vocabulaire marketing", PassingScore = 50,
                            Questions =
                            {
                                Q("Que signifie SEO ?", QuestionType.ChoixUnique, 1, ("Search Engine Optimization", true), ("Social Echo Output", false), ("Secure Email Operation", false)),
                                Q("Lesquels sont des réseaux sociaux ?", QuestionType.ChoixMultiple, 2, ("LinkedIn", true), ("Instagram", true), ("Photoshop", false))
                            }
                        }}
                    }}
                }
            };

            qOrder = 0;
            var projet = new Course
            {
                Title = "Gérer un projet avec méthode",
                Description = "Cadrage, planification, suivi : les bases de la gestion de projet, du cycle en V aux méthodes agiles.",
                Category = CourseCategory.Business,
                Level = CourseLevel.Intermediaire,
                IsPublished = true,
                AuthorId = thomas.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-5),
                Sections =
                {
                    new Section { Title = "Cadrer un projet", Order = 0, Lessons =
                    {
                        Text("Définir le périmètre", 0, "<p>Un projet réussi commence par un cadrage clair : objectifs, livrables, parties prenantes.</p>"),
                        Link("Le manifeste Agile", 1, "https://agilemanifesto.org/iso/fr/manifesto.html")
                    }}
                }
            };

            var courses = new[] { cSharp, algo, web, design, marketing, projet };
            db.Courses.AddRange(courses);
            await db.SaveChangesAsync();

            // --- Inscriptions ----------------------------------------------------
            void Enroll(Course c, params ApplicationUser[] studentList)
            {
                foreach (var st in studentList)
                    db.Enrollments.Add(new Enrollment { CourseId = c.Id, UserId = st.Id, EnrolledAt = c.CreatedAt.AddDays(1) });
            }
            Enroll(cSharp, lucas, emma, noah, lea, hugo);
            Enroll(algo, emma, hugo, lucas);
            Enroll(web, lucas, lea, noah);
            Enroll(design, emma, hugo);
            Enroll(marketing, lucas, noah, lea);
            Enroll(projet, hugo);
            await db.SaveChangesAsync();

            // --- Progression + tentatives ---------------------------------------
            var rng = new Random(42);

            // Marque les N premières leçons d'un cours comme terminées pour un élève.
            void Progress(Course c, ApplicationUser st, int count)
            {
                var lessonIds = c.Sections.OrderBy(s => s.Order).SelectMany(s => s.Lessons.OrderBy(l => l.Order)).Select(l => l.Id).ToList();
                foreach (var id in lessonIds.Take(count))
                    db.LessonProgresses.Add(new LessonProgress { UserId = st.Id, LessonId = id, CompletedAt = c.CreatedAt.AddDays(2) });
            }

            // Crée une tentative de QCM avec une part de bonnes réponses donnée.
            void Attempt(Quiz quiz, ApplicationUser st, double correctRatio, DateTime when)
            {
                var attempt = new QuizAttempt { QuizId = quiz.Id, UserId = st.Id, StartedAt = when, SubmittedAt = when };
                int earned = 0, total = 0;
                foreach (var q in quiz.Questions.OrderBy(x => x.Order))
                {
                    total += q.Points;
                    var correctIds = q.Options.Where(o => o.IsCorrect).Select(o => o.Id).OrderBy(x => x).ToList();
                    bool answerWell = rng.NextDouble() < correctRatio;
                    List<int> selected;
                    if (answerWell)
                        selected = correctIds;
                    else
                    {
                        var wrong = q.Options.FirstOrDefault(o => !o.IsCorrect);
                        selected = wrong != null ? new List<int> { wrong.Id } : correctIds;
                    }
                    bool ok = selected.OrderBy(x => x).SequenceEqual(correctIds);
                    if (ok) earned += q.Points;
                    attempt.Answers.Add(new QuizAttemptAnswer { QuestionId = q.Id, SelectedOptionIds = string.Join(",", selected), IsCorrect = ok });
                }
                attempt.EarnedPoints = earned;
                attempt.TotalPoints = total;
                attempt.ScorePercent = total == 0 ? 0 : (int)Math.Round(100.0 * earned / total);
                attempt.Passed = attempt.ScorePercent >= quiz.PassingScore;
                db.QuizAttempts.Add(attempt);
            }

            Quiz QuizOf(Course c) => c.Sections.SelectMany(s => s.Lessons).First(l => l.Quiz != null).Quiz!;

            // Cours C# (le plus riche pour la démo formateur de Camille)
            var qCs = QuizOf(cSharp);
            Progress(cSharp, lucas, 5); Attempt(qCs, lucas, 1.0, DateTime.UtcNow.AddDays(-8));
            Progress(cSharp, emma, 4); Attempt(qCs, emma, 0.5, DateTime.UtcNow.AddDays(-7)); Attempt(qCs, emma, 0.9, DateTime.UtcNow.AddDays(-6));
            Progress(cSharp, noah, 2); Attempt(qCs, noah, 0.3, DateTime.UtcNow.AddDays(-5));
            Progress(cSharp, lea, 5); Attempt(qCs, lea, 0.8, DateTime.UtcNow.AddDays(-4));
            Progress(cSharp, hugo, 1);

            // Cours Algorithmique (Camille)
            var qAlgo = QuizOf(algo);
            Progress(algo, emma, 3); Attempt(qAlgo, emma, 1.0, DateTime.UtcNow.AddDays(-3));
            Progress(algo, hugo, 2); Attempt(qAlgo, hugo, 0.4, DateTime.UtcNow.AddDays(-2));
            Progress(algo, lucas, 1);

            // Cours HTML/CSS (Sophie)
            var qWeb = QuizOf(web);
            Progress(web, lucas, 3); Attempt(qWeb, lucas, 0.9, DateTime.UtcNow.AddDays(-4));
            Progress(web, lea, 2); Attempt(qWeb, lea, 0.5, DateTime.UtcNow.AddDays(-3));

            // Cours Design (Marie)
            var qDesign = QuizOf(design);
            Progress(design, emma, 3); Attempt(qDesign, emma, 1.0, DateTime.UtcNow.AddDays(-2));
            Progress(design, hugo, 1);

            // Cours Marketing (Thomas)
            var qMkt = QuizOf(marketing);
            Progress(marketing, noah, 2); Attempt(qMkt, noah, 0.8, DateTime.UtcNow.AddDays(-1));
            Progress(marketing, lucas, 1);

            await db.SaveChangesAsync();
        }
    }
}
