using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MonCampus2.Data;
using MonCampus2.Models;
using MonCampus2.Models.ViewModels;
using System.Diagnostics;

namespace MonCampus2.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            ViewBag.CourseCount = await _db.Courses.CountAsync(c => c.IsPublished);
            ViewBag.MemberCount = await _db.Users.CountAsync();
            ViewBag.LessonCount = await _db.Lessons.CountAsync();

            var featured = await _db.Courses
                .Where(c => c.IsPublished)
                .Include(c => c.Author)
                .Include(c => c.Enrollments)
                .Include(c => c.Sections).ThenInclude(s => s.Lessons)
                .OrderByDescending(c => c.Enrollments.Count)
                .ThenByDescending(c => c.CreatedAt)
                .Take(6)
                .Select(c => new CourseCardVm
                {
                    Course = c,
                    EnrollmentCount = c.Enrollments.Count,
                    LessonCount = c.Sections.SelectMany(s => s.Lessons).Count()
                })
                .ToListAsync();

            return View(featured);
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
