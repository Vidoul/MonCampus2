using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MonCampus2.Data;
using MonCampus2.Models;
using MonCampus2.Models.ViewModels;

namespace MonCampus2.Controllers
{
    [Authorize]
    public class LearnController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public LearnController(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        private string CurrentUserId => _users.GetUserId(User)!;

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int courseId)
        {
            var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == courseId && c.IsPublished);
            if (course == null) return NotFound();
            var uid = CurrentUserId;

            if (!await _db.Enrollments.AnyAsync(e => e.CourseId == courseId && e.UserId == uid))
            {
                _db.Enrollments.Add(new Enrollment { CourseId = courseId, UserId = uid });
                await _db.SaveChangesAsync();
                TempData["Msg"] = "Inscription confirmée. Bon apprentissage !";
            }
            return RedirectToAction(nameof(Course), new { id = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unenroll(int courseId)
        {
            var uid = CurrentUserId;
            var enrollment = await _db.Enrollments.FirstOrDefaultAsync(e => e.CourseId == courseId && e.UserId == uid);
            if (enrollment != null)
            {
                _db.Enrollments.Remove(enrollment);
                await _db.SaveChangesAsync();
                TempData["Msg"] = "Vous vous êtes désinscrit du cours.";
            }
            return RedirectToAction("Details", "Courses", new { id = courseId });
        }

        // Vue d'apprentissage : table des matières + leçon active.
        public async Task<IActionResult> Course(int id, int? lessonId)
        {
            var course = await _db.Courses
                .Include(c => c.Sections.OrderBy(s => s.Order))
                    .ThenInclude(s => s.Lessons.OrderBy(l => l.Order))
                        .ThenInclude(l => l.Quiz)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();

            var uid = CurrentUserId;
            var isAuthor = course.AuthorId == uid;
            var isEnrolled = await _db.Enrollments.AnyAsync(e => e.CourseId == id && e.UserId == uid);
            if (!isAuthor && !isEnrolled)
                return RedirectToAction("Details", "Courses", new { id });

            var allLessons = course.Sections.SelectMany(s => s.Lessons).ToList();
            var completed = await _db.LessonProgresses
                .Where(p => p.UserId == uid && allLessons.Select(l => l.Id).Contains(p.LessonId))
                .Select(p => p.LessonId)
                .ToListAsync();

            var current = lessonId.HasValue
                ? allLessons.FirstOrDefault(l => l.Id == lessonId.Value)
                : allLessons.FirstOrDefault();

            QuizAttempt? lastAttempt = null;
            if (current?.Type == LessonType.Quiz && current.QuizId != null)
            {
                lastAttempt = await _db.QuizAttempts
                    .Where(at => at.QuizId == current.QuizId && at.UserId == uid)
                    .OrderByDescending(at => at.SubmittedAt)
                    .FirstOrDefaultAsync();
            }

            var vm = new LearnVm
            {
                Course = course,
                CurrentLesson = current,
                CompletedLessonIds = completed.ToHashSet(),
                TotalLessons = allLessons.Count,
                ProgressPercent = allLessons.Count == 0 ? 0 : (int)Math.Round(100.0 * completed.Count / allLessons.Count),
                IsEnrolled = isEnrolled,
                IsAuthor = isAuthor,
                LastAttempt = lastAttempt
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int lessonId)
        {
            var lesson = await _db.Lessons.Include(l => l.Section).FirstOrDefaultAsync(l => l.Id == lessonId);
            if (lesson == null) return NotFound();
            var uid = CurrentUserId;

            if (!await _db.LessonProgresses.AnyAsync(p => p.UserId == uid && p.LessonId == lessonId))
            {
                _db.LessonProgresses.Add(new LessonProgress { UserId = uid, LessonId = lessonId });
                await _db.SaveChangesAsync();
            }

            // Passe à la leçon suivante si elle existe.
            var lessons = await _db.Lessons
                .Where(l => l.Section!.CourseId == lesson.Section!.CourseId)
                .OrderBy(l => l.Section!.Order).ThenBy(l => l.Order)
                .Select(l => l.Id)
                .ToListAsync();
            var idx = lessons.IndexOf(lessonId);
            var next = idx >= 0 && idx < lessons.Count - 1 ? lessons[idx + 1] : lessonId;

            return RedirectToAction(nameof(Course), new { id = lesson.Section!.CourseId, lessonId = next });
        }
    }
}
