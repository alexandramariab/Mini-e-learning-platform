using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; // SelectListItem (lista pentru dropdown)
using Microsoft.EntityFrameworkCore; // Include(), ToListAsync(), FirstOrDefaultAsync() etc.
using MiniELearning.Data;
using MiniELearning.Services;
using MiniELearning.Models;

namespace MiniELearning.Controllers
{
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly IFileStorageService fss;

        public CoursesController(ApplicationDbContext context, IFileStorageService filestorage)
        {
            db = context;
            fss = filestorage;
        }

        public async Task<IActionResult> Index()
        {
            var query = db.Courses.Include(c => c.Category)
                                  .OrderBy(c => c.Title);
            var courses = await query.ToListAsync();

            ViewBag.Courses = courses;
            if (TempData.ContainsKey("SuccessMessage"))
            {
                ViewBag.Message = TempData["SuccessMessage"];
            }

            return View();
        }

        public async Task<IActionResult> Show(int id)
        {
            Course? c = await db.Courses
                                .Include(e => e.Category)
                                .FirstOrDefaultAsync(c => c.Id==id);
            if (c is null)
            {
                return NotFound();
            }

            return View(c);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var course = new Course
            {
                CategoryList = await GetAllCategories()
            };
            return View(course);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course course, IFormFile ImageFile)
        {
            try
            {
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    course.ImagePath = await fss.SaveFileAsync(ImageFile);
                }
            }
            catch (Exception ex)
            {
                // Dacă fișierul e .exe sau prea mare, prindem eroarea și o afișăm în formular
                ModelState.AddModelError("", ex.Message);
                return View(course);
            }

            if (ModelState.IsValid)
            {
                db.Courses.Add(course);
                await db.SaveChangesAsync();
                TempData["message"] = "Cursul a fost creat cu succes!";
                return RedirectToAction(nameof(Index));
            }

            return View(course);
        }

        public async Task<IActionResult> Edit(int id)
        {
            Course? c = await db.Courses
                                .Include(e => e.Category)
                                .FirstOrDefaultAsync(e => e.Id == id);
            if(c is null)
            {
                return NotFound();
            }
            c.CategoryList = await GetAllCategories();

            return View(c);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Course requestCourse)
        {
            Course? c = await db.Courses
                                .Include(e => e.Category)
                                .FirstOrDefaultAsync(e => e.Id == id);
            if (c is null)
            {
                return NotFound();
            }
            try
            {
                c.Title = requestCourse.Title;
                c.Description = requestCourse.Description;
                c.MaxEnrollments = requestCourse.MaxEnrollments;
                c.Level = requestCourse.Level;
                c.Status = requestCourse.Status;
                c.AdminFeedback = requestCourse.AdminFeedback;
                c.CategoryId = requestCourse.CategoryId;

                await db.SaveChangesAsync();
                TempData["SuccessMessage"] = "The course was edited succesfully.";
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                requestCourse.CategoryList = await GetAllCategories();
                return View(requestCourse);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            Course? c = await db.Courses.FindAsync(id);

            if (c is null)
            {
                return NotFound();
            }

            db.Courses.Remove(c);
            await db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Course deleted succesfully.";
            return RedirectToAction("Index");
        }

        [NonAction]
        public async Task<IEnumerable<SelectListItem>> GetAllCategories()
        {
            var selectList = new List<SelectListItem>();

            var categories = await (from cat in db.Categories
                                    orderby cat.Name
                                    select cat).ToListAsync();
            foreach (var category in categories)
            {
                selectList.Add(new SelectListItem
                {
                    Value = category.Id.ToString(),
                    Text = category.Name
                });
            }
            return selectList;
        }
    }
}
