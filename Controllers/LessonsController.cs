using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using MiniELearning.Services;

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

    [Authorize(Roles =("Student,Instructor,Admin"))]
    public async Task<IActionResult> Show(int id)
    {
        var lesson = await db.Lessons
                                    .Include(l => l.Course)
                                    .Include(l => l.Blocks.OrderBy(b => b.Order))
                                    .FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null)
        {
            return NotFound();
        }
        if (!lesson.CourseId.HasValue || !await _courseAccess.CanViewCourseAsync(lesson.CourseId.Value, User))
        {
            return NotFound();
        }
        ViewBag.CanManageLesson = await _courseAccess.CanManageLessonAsync(id, User);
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
}
