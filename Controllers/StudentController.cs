using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;

namespace MiniELearning.Controllers;

[Authorize(Roles ="Student")]
public class StudentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var userId = user.Id;

        var enrolledCourses = await _context.Enrollments
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .Include(e => e.Course)
                .ThenInclude(c => c.Category)
            .Include(e => e.Course)
                .ThenInclude(c => c.Lessons)
            .Select(e => e.Course)
            .Where(c => c != null)
            .Distinct()
            .ToListAsync();

        var wishlistCourses = await _context.Wishlists
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Include(w => w.Course)
                .ThenInclude(c => c.Category)
            .Select(w => w.Course)
            .Where(c => c != null)
            .Distinct()
            .ToListAsync();

        var completedLessons = await _context.LessonCompletions
            .AsNoTracking()
            .Where(lc => lc.UserId == userId)
            .Include(lc => lc.Lesson)
                .ThenInclude(l => l.Course)
            .OrderByDescending(lc => lc.CompletedAt)
            .ToListAsync();

        var completedLessonIds = completedLessons
            .Select(lc => lc.LessonId)
            .ToHashSet();

        var completedCourses = enrolledCourses
            .Where(c => c.Lessons != null &&
                        c.Lessons.Count > 0 &&
                        c.Lessons.All(l => completedLessonIds.Contains(l.Id)))
            .ToList();

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            fullName = user.UserName ?? user.Email ?? "Student";
        }

        ViewBag.FullName = fullName;
        ViewBag.Email = user.Email ?? string.Empty;
        ViewBag.UserName = user.UserName ?? string.Empty;

        ViewBag.EnrolledCoursesCount = enrolledCourses.Count;
        ViewBag.WishlistCoursesCount = wishlistCourses.Count;
        ViewBag.CompletedLessonsCount = completedLessons.Count;
        ViewBag.CompletedCoursesCount = completedCourses.Count;

        ViewBag.CompletedCourses = completedCourses;
        ViewBag.CompletedLessons = completedLessons;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkLessonComplete(int lessonId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var lessonExists = await _context.Lessons
            .AnyAsync(l => l.Id == lessonId);

        if (!lessonExists)
        {
            return NotFound();
        }

        var existing = await _context.LessonCompletions
            .FirstOrDefaultAsync(lc => lc.UserId == userId && lc.LessonId == lessonId);

        if (existing == null)
        {
            _context.LessonCompletions.Add(new LessonCompletion
            {
                UserId = userId,
                LessonId = lessonId,
                CompletedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Lesson marked as completed.";
        }
        else
        {
            TempData["InfoMessage"] = "This lesson is already marked as completed.";
        }

        return RedirectToAction("Show", "Lessons", new { id = lessonId });
    }
}