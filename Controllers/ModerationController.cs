using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;

namespace MiniELearning.Controllers
{
    // dai approve sau reject la cursuri
    public class ModerationController : Controller
    {
        private const int MaxFeedbackLength = 1000;

        private readonly ApplicationDbContext _db;

        public ModerationController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET lista cursuri in asteptare
        public async Task<IActionResult> Index()
        {
            var pendingCourses = await _db.Courses
                .Include(c => c.Category)
                .Where(c => c.Status == Status.Pending)
                .OrderBy(c => c.Title)
                .ToListAsync();

            return View(pendingCourses);
        }

        // post: approve
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var course = await FindPendingCourseAsync(id);
            if (course == null)
            {
                return RedirectToAction(nameof(Index));
            }

            course.Status = Status.Approved;
            course.AdminFeedback = string.Empty;
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Course \"{course.Title}\" was approved and is now in the catalog.";
            return RedirectToAction(nameof(Index));
        }

        // post reject
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? feedback)
        {
            feedback = feedback?.Trim() ?? string.Empty;

            if (feedback.Length == 0)
            {
                TempData["ErrorMessage"] = "Please write a feedback before rejecting a course.";
                return RedirectToAction(nameof(Index));
            }

            if (feedback.Length > MaxFeedbackLength)
            {
                TempData["ErrorMessage"] = $"The feedback cannot be longer than {MaxFeedbackLength} characters.";
                return RedirectToAction(nameof(Index));
            }

            var course = await FindPendingCourseAsync(id);
            if (course == null)
            {
                return RedirectToAction(nameof(Index));
            }

            course.Status = Status.Rejected;
            course.AdminFeedback = feedback;
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Course \"{course.Title}\" was rejected. The feedback is shown on the course page.";
            return RedirectToAction(nameof(Index));
        }

        // cauta cursul doar daca exista si asteapta approval
        private async Task<Course?> FindPendingCourseAsync(int id)
        {
            var course = await _db.Courses.FindAsync(id);

            if (course == null)
            {
                TempData["ErrorMessage"] = "This course no longer exists.";
                return null;
            }

            if (course.Status != Status.Pending)
            {
                TempData["ErrorMessage"] = $"Course \"{course.Title}\" was already moderated.";
                return null;
            }

            return course;
        }
    }
}