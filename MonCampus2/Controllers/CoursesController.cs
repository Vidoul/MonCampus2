using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MonCampus2.Data;
using MonCampus2.Models;
using MonCampus2.Models.ViewModels;

namespace MonCampus2.Controllers
{
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly IWebHostEnvironment _env;

        public CoursesController(ApplicationDbContext db, UserManager<ApplicationUser> users, IWebHostEnvironment env)
        {
            _db = db;
            _users = users;
            _env = env;
        }

        private string? CurrentUserId => _users.GetUserId(User);

        // ---------- Catalogue public ----------
        public async Task<IActionResult> Index(string? q, CourseCategory? category, CourseLevel? level)
        {
            var query = _db.Courses
                .Include(c => c.Author)
                .Where(c => c.IsPublished);

            return await BuildCatalog(query, q, category, level);
        }

        private async Task<IActionResult> BuildCatalog(IQueryable<Course> query, string? q, CourseCategory? category, CourseLevel? level)
        {
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(c => c.Title.Contains(q) || c.Description.Contains(q));
            if (category.HasValue)
                query = query.Where(c => c.Category == category.Value);
            if (level.HasValue)
                query = query.Where(c => c.Level == level.Value);

            var uid = CurrentUserId;
            var enrolledIds = uid == null
                ? new List<int>()
                : await _db.Enrollments.Where(e => e.UserId == uid).Select(e => e.CourseId).ToListAsync();

            var courses = await query
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new CourseCardVm
                {
                    Course = c,
                    EnrollmentCount = c.Enrollments.Count,
                    LessonCount = c.Sections.SelectMany(s => s.Lessons).Count(),
                    IsEnrolled = enrolledIds.Contains(c.Id)
                })
                .ToListAsync();

            return View("Index", new CatalogVm { Courses = courses, Query = q, Category = category, Level = level });
        }

        // ---------- Détails ----------
        public async Task<IActionResult> Details(int id)
        {
            var course = await _db.Courses
                .Include(c => c.Author)
                .Include(c => c.Sections.OrderBy(s => s.Order))
                    .ThenInclude(s => s.Lessons.OrderBy(l => l.Order))
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null) return NotFound();

            var uid = CurrentUserId;
            ViewBag.IsEnrolled = uid != null && course.Enrollments.Any(e => e.UserId == uid);
            ViewBag.IsAuthor = uid != null && course.AuthorId == uid;
            return View(course);
        }

        // ---------- Création ----------
        [Authorize]
        public IActionResult Create()
        {
            return View(new Course());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course model)
        {
            if (!ModelState.IsValid) return View(model);

            model.AuthorId = CurrentUserId!;
            model.CreatedAt = model.UpdatedAt = DateTime.UtcNow;
            _db.Courses.Add(model);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Cours créé. Ajoutez maintenant des sections et des leçons.";
            return RedirectToAction(nameof(Manage), new { id = model.Id });
        }

        // ---------- Édition des métadonnées ----------
        [Authorize]
        public async Task<IActionResult> Edit(int id)
        {
            var course = await _db.Courses.FindAsync(id);
            if (course == null) return NotFound();
            if (course.AuthorId != CurrentUserId) return Forbid();
            return View(course);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course model)
        {
            var course = await _db.Courses.FindAsync(id);
            if (course == null) return NotFound();
            if (course.AuthorId != CurrentUserId) return Forbid();
            if (!ModelState.IsValid) return View(model);

            course.Title = model.Title;
            course.Description = model.Description;
            course.Category = model.Category;
            course.Level = model.Level;
            course.CoverImageUrl = model.CoverImageUrl;
            course.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Cours mis à jour.";
            return RedirectToAction(nameof(Manage), new { id = course.Id });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublish(int id)
        {
            var course = await _db.Courses
                .Include(c => c.Sections).ThenInclude(s => s.Lessons)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();
            if (course.AuthorId != CurrentUserId) return Forbid();

            if (!course.IsPublished && !course.Sections.SelectMany(s => s.Lessons).Any())
            {
                TempData["Err"] = "Ajoutez au moins une leçon avant de publier.";
                return RedirectToAction(nameof(Manage), new { id });
            }

            course.IsPublished = !course.IsPublished;
            await _db.SaveChangesAsync();
            TempData["Msg"] = course.IsPublished ? "Cours publié 🎉" : "Cours repassé en brouillon.";
            return RedirectToAction(nameof(Manage), new { id });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var course = await _db.Courses.FindAsync(id);
            if (course == null) return NotFound();
            if (course.AuthorId != CurrentUserId) return Forbid();
            _db.Courses.Remove(course);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Cours supprimé.";
            return RedirectToAction("Index", "Dashboard");
        }

        // ---------- Constructeur de cours ----------
        [Authorize]
        public async Task<IActionResult> Manage(int id)
        {
            var course = await _db.Courses
                .Include(c => c.Sections.OrderBy(s => s.Order))
                    .ThenInclude(s => s.Lessons.OrderBy(l => l.Order))
                        .ThenInclude(l => l.Quiz)
                            .ThenInclude(qz => qz!.Questions)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();
            if (course.AuthorId != CurrentUserId) return Forbid();
            return View(course);
        }

        // ---------- Sections ----------
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSection(int courseId, string title)
        {
            var course = await _db.Courses.Include(c => c.Sections).FirstOrDefaultAsync(c => c.Id == courseId);
            if (course == null) return NotFound();
            if (course.AuthorId != CurrentUserId) return Forbid();
            if (string.IsNullOrWhiteSpace(title)) { TempData["Err"] = "Le titre de la section est requis."; return RedirectToAction(nameof(Manage), new { id = courseId }); }

            var order = course.Sections.Count == 0 ? 0 : course.Sections.Max(s => s.Order) + 1;
            _db.Sections.Add(new Section { CourseId = courseId, Title = title.Trim(), Order = order });
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Manage), new { id = courseId });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSection(int sectionId)
        {
            var section = await _db.Sections.Include(s => s.Course).FirstOrDefaultAsync(s => s.Id == sectionId);
            if (section == null) return NotFound();
            if (section.Course!.AuthorId != CurrentUserId) return Forbid();
            var courseId = section.CourseId;
            _db.Sections.Remove(section);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Manage), new { id = courseId });
        }

        // ---------- Leçons ----------
        [Authorize]
        public async Task<IActionResult> CreateLesson(int sectionId)
        {
            var section = await _db.Sections.Include(s => s.Course).FirstOrDefaultAsync(s => s.Id == sectionId);
            if (section == null) return NotFound();
            if (section.Course!.AuthorId != CurrentUserId) return Forbid();
            ViewBag.Section = section;
            return View(new Lesson { SectionId = sectionId });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateLesson(Lesson model, IFormFile? document)
        {
            var section = await _db.Sections.Include(s => s.Course).Include(s => s.Lessons)
                .FirstOrDefaultAsync(s => s.Id == model.SectionId);
            if (section == null) return NotFound();
            if (section.Course!.AuthorId != CurrentUserId) return Forbid();

            ModelState.Remove(nameof(Lesson.Url));
            ModelState.Remove(nameof(Lesson.TextContent));
            if (!ModelState.IsValid) { ViewBag.Section = section; return View(model); }

            model.Order = section.Lessons.Count == 0 ? 0 : section.Lessons.Max(l => l.Order) + 1;

            if (model.Type == LessonType.Document && document != null)
                await SaveDocument(model, document);

            if (model.Type == LessonType.Quiz)
            {
                var quiz = new Quiz { Title = model.Title };
                _db.Quizzes.Add(quiz);
                await _db.SaveChangesAsync();
                model.QuizId = quiz.Id;
            }

            _db.Lessons.Add(model);
            await _db.SaveChangesAsync();

            // Le QCM se construit dans son propre éditeur.
            if (model.Type == LessonType.Quiz)
                return RedirectToAction("Manage", "Quizzes", new { id = model.QuizId });

            return RedirectToAction(nameof(Manage), new { id = section.CourseId });
        }

        [Authorize]
        public async Task<IActionResult> EditLesson(int id)
        {
            var lesson = await _db.Lessons.Include(l => l.Section).ThenInclude(s => s!.Course)
                .FirstOrDefaultAsync(l => l.Id == id);
            if (lesson == null) return NotFound();
            if (lesson.Section!.Course!.AuthorId != CurrentUserId) return Forbid();
            ViewBag.Section = lesson.Section;
            return View("CreateLesson", lesson);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLesson(int id, Lesson model, IFormFile? document)
        {
            var lesson = await _db.Lessons.Include(l => l.Section).ThenInclude(s => s!.Course)
                .FirstOrDefaultAsync(l => l.Id == id);
            if (lesson == null) return NotFound();
            if (lesson.Section!.Course!.AuthorId != CurrentUserId) return Forbid();

            ModelState.Remove(nameof(Lesson.Url));
            ModelState.Remove(nameof(Lesson.TextContent));
            if (!ModelState.IsValid) { ViewBag.Section = lesson.Section; return View("CreateLesson", model); }

            lesson.Title = model.Title;
            lesson.TextContent = model.TextContent;
            lesson.Url = model.Url;
            if (lesson.Type == LessonType.Document && document != null)
                await SaveDocument(lesson, document);

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Manage), new { id = lesson.Section!.CourseId });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteLesson(int id)
        {
            var lesson = await _db.Lessons.Include(l => l.Section).ThenInclude(s => s!.Course)
                .FirstOrDefaultAsync(l => l.Id == id);
            if (lesson == null) return NotFound();
            if (lesson.Section!.Course!.AuthorId != CurrentUserId) return Forbid();
            var courseId = lesson.Section!.CourseId;
            _db.Lessons.Remove(lesson);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Manage), new { id = courseId });
        }

        // ---------- Classement ----------
        [Authorize]
        public async Task<IActionResult> Leaderboard(int id)
        {
            var course = await _db.Courses
                .Include(c => c.Sections).ThenInclude(s => s.Lessons)
                .Include(c => c.Enrollments).ThenInclude(e => e.User)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();

            var allLessons = course.Sections.SelectMany(s => s.Lessons).ToList();
            var lessonIds = allLessons.Select(l => l.Id).ToList();
            var quizIds = allLessons.Where(l => l.QuizId != null).Select(l => l.QuizId!.Value).ToList();
            int total = lessonIds.Count;

            var progressData = await _db.LessonProgresses
                .Where(p => lessonIds.Contains(p.LessonId))
                .GroupBy(p => p.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToListAsync();

            var quizData = await _db.QuizAttempts
                .Where(a => quizIds.Contains(a.QuizId))
                .GroupBy(a => a.UserId)
                .Select(g => new { UserId = g.Key, Best = g.Max(x => x.ScorePercent) })
                .ToListAsync();

            var rows = course.Enrollments.Select(e =>
            {
                var pc = progressData.FirstOrDefault(p => p.UserId == e.UserId)?.Count ?? 0;
                var best = quizData.FirstOrDefault(q => q.UserId == e.UserId)?.Best ?? 0;
                return new LeaderboardRow
                {
                    UserId = e.UserId,
                    DisplayName = e.User?.DisplayName ?? "Membre",
                    CompletedLessons = pc,
                    ProgressPercent = total == 0 ? 0 : (int)Math.Round(100.0 * pc / total),
                    BestQuizScore = best
                };
            })
            .OrderByDescending(r => r.ProgressPercent)
            .ThenByDescending(r => r.BestQuizScore)
            .ToList();

            return View(new LeaderboardVm { Course = course, Rows = rows });
        }

        // ---------- Suivi des élèves (formateur) ----------
        [Authorize]
        public async Task<IActionResult> Students(int id)
        {
            var course = await _db.Courses
                .Include(c => c.Sections).ThenInclude(s => s.Lessons)
                .Include(c => c.Enrollments).ThenInclude(e => e.User)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();
            if (course.AuthorId != CurrentUserId) return Forbid();

            var allLessons = course.Sections.SelectMany(s => s.Lessons).ToList();
            var lessonIds = allLessons.Select(l => l.Id).ToList();
            var quizIds = allLessons.Where(l => l.QuizId != null).Select(l => l.QuizId!.Value).ToList();
            int total = lessonIds.Count;

            var progress = await _db.LessonProgresses
                .Where(p => lessonIds.Contains(p.LessonId))
                .GroupBy(p => p.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToListAsync();

            var attempts = await _db.QuizAttempts
                .Where(a => quizIds.Contains(a.QuizId))
                .Include(a => a.Quiz)
                .OrderByDescending(a => a.SubmittedAt)
                .ToListAsync();

            var rows = course.Enrollments.Select(e =>
            {
                var done = progress.FirstOrDefault(p => p.UserId == e.UserId)?.Count ?? 0;
                return new StudentProgressRow
                {
                    UserId = e.UserId,
                    DisplayName = e.User?.DisplayName ?? "Membre",
                    Email = e.User?.Email ?? "",
                    EnrolledAt = e.EnrolledAt,
                    CompletedLessons = done,
                    ProgressPercent = total == 0 ? 0 : (int)Math.Round(100.0 * done / total),
                    Attempts = attempts.Where(a => a.UserId == e.UserId).ToList()
                };
            })
            .OrderByDescending(r => r.ProgressPercent)
            .ThenBy(r => r.DisplayName)
            .ToList();

            return View(new CourseStudentsVm
            {
                Course = course,
                Students = rows,
                TotalLessons = total,
                QuizCount = quizIds.Count
            });
        }

        private async Task SaveDocument(Lesson lesson, IFormFile document)
        {
            var uploads = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploads);
            var safeName = $"{Guid.NewGuid():N}{Path.GetExtension(document.FileName)}";
            var fullPath = Path.Combine(uploads, safeName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
                await document.CopyToAsync(stream);
            lesson.DocumentPath = $"/uploads/{safeName}";
            lesson.DocumentName = Path.GetFileName(document.FileName);
        }
    }
}
