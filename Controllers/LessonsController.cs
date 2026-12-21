using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;

namespace MiniELearning.Controllers
{
    public class LessonsController : Controller
    {
        private readonly ApplicationDbContext db;

        private readonly IWebHostEnvironment _env;

        public LessonsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            db = context;
            _env = env;

        }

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

            return View(lesson);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int courseId)
        {
            var course = await db.Courses.FindAsync(courseId);
            if (course is null)
            {
                return NotFound();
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
        public async Task<IActionResult> Create(Lesson lesson)
        {
            var course = await db.Courses.FindAsync(lesson.CourseId);
            if (course is null)
            {
                return NotFound();
            }

            // Verificăm dacă OrdNum este deja ocupat în acest curs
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
}
