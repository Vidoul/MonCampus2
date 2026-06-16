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
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        public async Task<IActionResult> Index()
        {
            var uid = _users.GetUserId(User)!;

            // Cours créés par le membre.
            var created = await _db.Courses
                .Where(c => c.AuthorId == uid)
                .Include(c => c.Sections).ThenInclude(s => s.Lessons)
                .Include(c => c.Enrollments)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            var createdCards = created.Select(c => new CourseCardVm
            {
                Course = c,
                EnrollmentCount = c.Enrollments.Count,
                LessonCount = c.Sections.SelectMany(s => s.Lessons).Count()
            }).ToList();

            // Cours suivis par le membre.
            var enrolledCourses = await _db.Enrollments
                .Where(e => e.UserId == uid)
                .Include(e => e.Course).ThenInclude(c => c!.Sections).ThenInclude(s => s.Lessons)
                .Include(e => e.Course).ThenInclude(c => c!.Author)
                .Select(e => e.Course!)
                .ToListAsync();

            var myLessonProgress = await _db.LessonProgresses
                .Where(p => p.UserId == uid)
                .Select(p => p.LessonId)
                .ToListAsync();
            var doneSet = myLessonProgress.ToHashSet();

            var enrolledCards = enrolledCourses.Select(c =>
            {
                var lessons = c.Sections.SelectMany(s => s.Lessons).ToList();
                var done = lessons.Count(l => doneSet.Contains(l.Id));
                return new CourseCardVm
                {
                    Course = c,
                    LessonCount = lessons.Count,
                    IsEnrolled = true,
                    ProgressPercent = lessons.Count == 0 ? 0 : (int)Math.Round(100.0 * done / lessons.Count)
                };
            }).ToList();

            // Statistiques QCM.
            var attempts = await _db.QuizAttempts
                .Where(a => a.UserId == uid)
                .Include(a => a.Quiz)
                .OrderByDescending(a => a.SubmittedAt)
                .ToListAsync();

            var vm = new DashboardVm
            {
                CreatedCourses = createdCards,
                EnrolledCourses = enrolledCards,
                RecentAttempts = attempts.Take(5).ToList(),
                CoursesCreated = created.Count,
                CoursesEnrolled = enrolledCards.Count,
                TotalLearners = created.Sum(c => c.Enrollments.Count),
                QuizzesPassed = attempts.Count(a => a.Passed),
                AverageScore = attempts.Count == 0 ? 0 : Math.Round(attempts.Average(a => a.ScorePercent), 0)
            };
            return View(vm);
        }
    }
}
