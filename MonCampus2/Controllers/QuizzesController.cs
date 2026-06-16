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
    public class QuizzesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public QuizzesController(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        private string CurrentUserId => _users.GetUserId(User)!;

        // Cours propriétaire d'un quiz (via la leçon qui le référence).
        private Task<Lesson?> LessonOfQuiz(int quizId) =>
            _db.Lessons.Include(l => l.Section).ThenInclude(s => s!.Course)
                .FirstOrDefaultAsync(l => l.QuizId == quizId);

        // ---------- Construction du QCM ----------
        public async Task<IActionResult> Manage(int id)
        {
            var quiz = await _db.Quizzes
                .Include(q => q.Questions.OrderBy(x => x.Order))
                    .ThenInclude(q => q.Options.OrderBy(o => o.Order))
                .FirstOrDefaultAsync(q => q.Id == id);
            if (quiz == null) return NotFound();

            var lesson = await LessonOfQuiz(id);
            if (lesson?.Section?.Course?.AuthorId != CurrentUserId) return Forbid();
            ViewBag.Lesson = lesson;
            return View(quiz);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMeta(int id, string title, string? description, int passingScore, int timeLimitMinutes)
        {
            var quiz = await _db.Quizzes.FindAsync(id);
            if (quiz == null) return NotFound();
            var lesson = await LessonOfQuiz(id);
            if (lesson?.Section?.Course?.AuthorId != CurrentUserId) return Forbid();

            quiz.Title = string.IsNullOrWhiteSpace(title) ? quiz.Title : title.Trim();
            quiz.Description = description;
            quiz.PassingScore = Math.Clamp(passingScore, 0, 100);
            quiz.TimeLimitMinutes = Math.Clamp(timeLimitMinutes, 0, 240);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "QCM mis à jour.";
            return RedirectToAction(nameof(Manage), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddQuestion(int quizId, string text, QuestionType type, int points,
            string[] optionText, int[] correct)
        {
            var quiz = await _db.Quizzes.Include(q => q.Questions).FirstOrDefaultAsync(q => q.Id == quizId);
            if (quiz == null) return NotFound();
            var lesson = await LessonOfQuiz(quizId);
            if (lesson?.Section?.Course?.AuthorId != CurrentUserId) return Forbid();

            var options = new List<AnswerOption>();
            for (int i = 0; i < optionText.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(optionText[i])) continue;
                options.Add(new AnswerOption
                {
                    Text = optionText[i].Trim(),
                    IsCorrect = correct?.Contains(i) ?? false,
                    Order = options.Count
                });
            }

            if (options.Count < 2 || !options.Any(o => o.IsCorrect))
            {
                TempData["Err"] = "Une question doit avoir au moins 2 options et une bonne réponse.";
                return RedirectToAction(nameof(Manage), new { id = quizId });
            }

            _db.Questions.Add(new Question
            {
                QuizId = quizId,
                Text = text.Trim(),
                Type = type,
                Points = Math.Clamp(points, 1, 100),
                Order = quiz.Questions.Count == 0 ? 0 : quiz.Questions.Max(q => q.Order) + 1,
                Options = options
            });
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Question ajoutée.";
            return RedirectToAction(nameof(Manage), new { id = quizId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteQuestion(int id)
        {
            var question = await _db.Questions.FindAsync(id);
            if (question == null) return NotFound();
            var lesson = await LessonOfQuiz(question.QuizId);
            if (lesson?.Section?.Course?.AuthorId != CurrentUserId) return Forbid();
            var quizId = question.QuizId;
            _db.Questions.Remove(question);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Manage), new { id = quizId });
        }

        // ---------- Passer le QCM ----------
        public async Task<IActionResult> Take(int lessonId)
        {
            var lesson = await _db.Lessons
                .Include(l => l.Section).ThenInclude(s => s!.Course)
                .Include(l => l.Quiz).ThenInclude(q => q!.Questions.OrderBy(x => x.Order))
                    .ThenInclude(q => q.Options.OrderBy(o => o.Order))
                .FirstOrDefaultAsync(l => l.Id == lessonId && l.Type == LessonType.Quiz);
            if (lesson?.Quiz == null) return NotFound();

            var courseId = lesson.Section!.CourseId;
            var uid = CurrentUserId;
            var isAuthor = lesson.Section!.Course!.AuthorId == uid;
            var isEnrolled = await _db.Enrollments.AnyAsync(e => e.CourseId == courseId && e.UserId == uid);
            if (!isAuthor && !isEnrolled) return RedirectToAction("Details", "Courses", new { id = courseId });

            if (!lesson.Quiz.Questions.Any())
            {
                TempData["Err"] = "Ce QCM ne contient pas encore de questions.";
                return RedirectToAction("Course", "Learn", new { id = courseId, lessonId });
            }

            ViewBag.LessonId = lessonId;
            return View(lesson.Quiz);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int lessonId)
        {
            var lesson = await _db.Lessons
                .Include(l => l.Section)
                .Include(l => l.Quiz).ThenInclude(q => q!.Questions)
                    .ThenInclude(q => q.Options)
                .FirstOrDefaultAsync(l => l.Id == lessonId && l.Type == LessonType.Quiz);
            if (lesson?.Quiz == null) return NotFound();

            var quiz = lesson.Quiz;
            var uid = CurrentUserId;

            var attempt = new QuizAttempt
            {
                QuizId = quiz.Id,
                UserId = uid,
                StartedAt = DateTime.UtcNow,
                SubmittedAt = DateTime.UtcNow
            };

            int earned = 0, total = 0;
            foreach (var q in quiz.Questions)
            {
                total += q.Points;
                var correctIds = q.Options.Where(o => o.IsCorrect).Select(o => o.Id).OrderBy(x => x).ToList();

                var selected = (Request.Form[$"q_{q.Id}"].ToArray() ?? Array.Empty<string>())
                    .Select(v => int.TryParse(v, out var n) ? n : -1)
                    .Where(n => n > 0)
                    .OrderBy(x => x)
                    .ToList();

                bool isCorrect = selected.SequenceEqual(correctIds);
                if (isCorrect) earned += q.Points;

                attempt.Answers.Add(new QuizAttemptAnswer
                {
                    QuestionId = q.Id,
                    SelectedOptionIds = string.Join(",", selected),
                    IsCorrect = isCorrect
                });
            }

            attempt.EarnedPoints = earned;
            attempt.TotalPoints = total;
            attempt.ScorePercent = total == 0 ? 0 : (int)Math.Round(100.0 * earned / total);
            attempt.Passed = attempt.ScorePercent >= quiz.PassingScore;

            _db.QuizAttempts.Add(attempt);

            // Marque la leçon QCM comme terminée si réussie.
            if (attempt.Passed && !await _db.LessonProgresses.AnyAsync(p => p.UserId == uid && p.LessonId == lessonId))
                _db.LessonProgresses.Add(new LessonProgress { UserId = uid, LessonId = lessonId });

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Result), new { attemptId = attempt.Id });
        }

        public async Task<IActionResult> Result(int attemptId)
        {
            var attempt = await _db.QuizAttempts
                .Include(a => a.Answers)
                .Include(a => a.Quiz).ThenInclude(q => q!.Questions.OrderBy(x => x.Order))
                    .ThenInclude(q => q.Options.OrderBy(o => o.Order))
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == attemptId);
            if (attempt == null) return NotFound();

            // L'élève voit sa tentative ; l'auteur du cours peut voir celles de ses élèves.
            var lesson = await _db.Lessons.Include(l => l.Section).ThenInclude(s => s!.Course)
                .FirstOrDefaultAsync(l => l.QuizId == attempt.QuizId);
            var isOwner = attempt.UserId == CurrentUserId;
            var isAuthor = lesson?.Section?.Course?.AuthorId == CurrentUserId;
            if (!isOwner && !isAuthor) return Forbid();

            if (!isOwner)
            {
                ViewBag.StudentName = attempt.User?.DisplayName;
                ViewBag.BackCourseId = lesson?.Section?.CourseId;
            }
            return View(new QuizResultVm { Attempt = attempt, Quiz = attempt.Quiz!, LessonId = lesson?.Id });
        }
    }
}
