using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using MiniELearning.Services;
using System.Security.Claims;

namespace MiniELearning.Controllers;

[Authorize]
public class LessonsController : Controller
{
    private readonly ApplicationDbContext db;

    private readonly IWebHostEnvironment _env;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ICourseAccessService _courseAccess;

    public LessonsController(ApplicationDbContext context, 
                            IWebHostEnvironment env,
                            UserManager<ApplicationUser> userManager,
                            RoleManager<IdentityRole> roleManager,
                            ICourseAccessService courseAccess)
    {
        db = context;
        _env = env;
        _userManager = userManager;
        _roleManager = roleManager;
        _courseAccess = courseAccess;
    }

    //trimitem lista de lectii din acelasi curs catre View, pt meniul lateral
    public record LessonNavItem(int Id, string Title, int OrdNum);

    [Authorize(Roles =("Student,Instructor,Admin"))]
    public async Task<IActionResult> Show(int id)
    {
        var lesson = await db.Lessons
                                    .Include(l => l.Course)
                                    .Include(l => l.Blocks.OrderBy(b => b.Order))
                                    .FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null || !lesson.CourseId.HasValue)
        {
            return NotFound();
        }
        if (!await _courseAccess.CanViewLessonAsync(id, User))
        {
            return Forbid();
        }
        var courseLessons = await db.Lessons
                                .AsNoTracking()
                                .Where(l => l.CourseId == lesson.CourseId.Value)
                                .OrderBy(l => l.OrdNum)
                                .ThenBy(l => l.Id)
                                .Select(l => new LessonNavItem(l.Id, l.Title, l.OrdNum))
                                .ToListAsync();

        ViewBag.CourseLessons = courseLessons;
        ViewBag.CanManageLesson = await _courseAccess.CanManageLessonAsync(id, User);

        bool isLessonCompleted = false;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            isLessonCompleted = await db.LessonCompletions
                .AsNoTracking()
                .AnyAsync(lc => lc.UserId == userId && lc.LessonId == id);
        }
        ViewBag.IsLessonCompleted = isLessonCompleted;
        return View(lesson);
    }

    [HttpGet]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> Create(int courseId)
    {
        var course = await db.Courses.FindAsync(courseId);
        if (course is null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageCourseAsync(course.Id, User);
        if (!canManage)
        {
            return Forbid();
        }

        ViewBag.CourseTitle = course.Title;
        ViewBag.ExistingLessons = await db.Lessons
                                            .Where(l => l.CourseId == courseId)
                                            .OrderBy(l => l.OrdNum)
                                            .ToListAsync();

        var lesson = new Lesson
        {
            CourseId = courseId
        };

        return View(lesson);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> Create(Lesson lesson)
    {
        var course = await db.Courses.FindAsync(lesson.CourseId);
        if (course is null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageCourseAsync(course.Id, User);
        if (!canManage)
        {
            return Forbid();
        }

        // Verificam daca OrdNum este deja ocupat in acest curs
        bool isOrdNumTaken = await db.Lessons
            .AnyAsync(l => l.CourseId == lesson.CourseId && l.OrdNum == lesson.OrdNum);

        if (isOrdNumTaken)
        {
            ModelState.AddModelError(nameof(lesson.OrdNum), $"Order number #{lesson.OrdNum} is already occupied.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.CourseTitle = course.Title;
            ViewBag.ExistingLessons = await db.Lessons
                                            .Where(l => l.CourseId == lesson.CourseId)
                                            .OrderBy(l => l.OrdNum)
                                            .ToListAsync();

            return View(lesson);
        }

        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();

        TempData["message"] = "The lesson was created. Now you can add its content blocks.";
        TempData["messageType"] = "alert-success";

        return RedirectToAction("Show", "Courses", new { id = lesson.CourseId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var lesson = await db.Lessons.FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageLessonAsync(id, User);
        if (!canManage)
        {
            return Forbid();
        }

        var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == lesson.CourseId);
        ViewBag.CourseTitle = course?.Title ?? "Course";
        ViewBag.ExistingLessons = await db.Lessons
                                .Where(l => l.CourseId == lesson.CourseId)
                                .OrderBy(l => l.OrdNum)
                                .ToListAsync();

        return View(lesson);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Lesson input)
    {
        if (id != input.Id)
        {
            return BadRequest();
        }

        var lesson = await db.Lessons.FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageLessonAsync(id, User);
        if (!canManage)
        {
            return Forbid();
        }

        input.CourseId ??= lesson.CourseId;

        ModelState.Clear();
        TryValidateModel(input);

        bool isOrdNumTaken = await db.Lessons.AnyAsync(l =>
            l.CourseId == lesson.CourseId &&
            l.Id != lesson.Id &&
            l.OrdNum == input.OrdNum);

        if (isOrdNumTaken)
        {
            ModelState.AddModelError(nameof(Lesson.OrdNum),
                $"Order number #{input.OrdNum} is already occupied.");
        }

        if (!ModelState.IsValid)
        {
            var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == lesson.CourseId);
            ViewBag.CourseTitle = course?.Title ?? "Course";
            ViewBag.ExistingLessons = await db.Lessons
                .Where(l => l.CourseId == lesson.CourseId)
                .OrderBy(l => l.OrdNum)
                .ToListAsync();

            return View(input);
        }

        string oldTitle = lesson.Title?.Trim() ?? string.Empty;
        string newTitle = input.Title?.Trim() ?? string.Empty;
        bool hasChanges = !string.Equals(oldTitle, newTitle, StringComparison.Ordinal)
            || lesson.OrdNum != input.OrdNum;

        if (!hasChanges)
        {
            var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == lesson.CourseId);
            ViewBag.CourseTitle = course?.Title ?? "Course";
            ViewBag.ExistingLessons = await db.Lessons
                .Where(l => l.CourseId == lesson.CourseId)
                .OrderBy(l => l.OrdNum)
                .ToListAsync();

            return View(input);
        }

        lesson.Title = newTitle;
        lesson.OrdNum = input.OrdNum;

        await db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Lesson was edited successfully.";

        return RedirectToAction("Show", "Lessons", new { id = lesson.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var lesson = await db.Lessons
            .Include(l => l.Blocks)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (lesson == null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageLessonAsync(id, User);
        if (!canManage)
        {
            return Forbid();
        }

        int? courseId = lesson.CourseId;

        if (lesson.Blocks != null && lesson.Blocks.Any())
        {
            db.LessonBlocks.RemoveRange(lesson.Blocks);
        }

        db.Lessons.Remove(lesson);
        await db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Lesson was deleted successfully.";

        if (courseId.HasValue)
        {
            return RedirectToAction("Show", "Courses", new { id = courseId.Value });
        }

        return RedirectToAction("Index", "Courses");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCompleted(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var lessonExists = await db.Lessons.AnyAsync(l => l.Id == id);
        if (!lessonExists)
        {
            return NotFound();
        }

        var existing = await db.LessonCompletions
            .FirstOrDefaultAsync(lc => lc.UserId == userId && lc.LessonId == id);

        if (existing != null)
        {
            db.LessonCompletions.Remove(existing);
        }
        else
        {
            db.LessonCompletions.Add(new LessonCompletion
            {
                UserId = userId,
                LessonId = id,
                CompletedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Show), new { id });
    }

}