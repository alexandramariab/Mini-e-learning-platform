using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; // SelectListItem (lista pentru dropdown)
using Microsoft.EntityFrameworkCore; // Include(), ToListAsync(), FirstOrDefaultAsync() etc.
using Microsoft.Identity.Client.Extensions.Msal;
using MiniELearning.Data;
using MiniELearning.Models;
using MiniELearning.Services;
using static System.Net.Mime.MediaTypeNames;

namespace MiniELearning.Controllers
{
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext db;

        private readonly IWebHostEnvironment _env;

        public CoursesController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            db = context;
            _env = env;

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
        public async Task<IActionResult> Create(Course course, IFormFile? Image)
        {
            try
            {
                if (Image != null && Image.Length > 0)
                {
                    // Verificăm extensia
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };

                    var fileExtension = Path.GetExtension(Image.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("Image", "The file should be an image (jpg, jpeg, png, gif).");
                        course.CategoryList = await GetAllCategories();
                        return View(course);
                    }

                    // Verificăm dimensiunea fișierului (maximum 10 MB)
                    if (Image.Length > 10 * 1024 * 1024)
                    {
                        ModelState.AddModelError("Image", "The file cannot exceed 10 MB.");
                        course.CategoryList = await GetAllCategories();
                        return View(course);
                    }

                    // Numele fișierului salvat este generat de aplicație (Guid + extensia verificată).
                    // Numele trimis de browser (Image.FileName) nu se folosește în cale: ar putea suprascrie
                    // un fișier existent sau ar putea conține „../”.
                    var fileName = Guid.NewGuid().ToString() + fileExtension;

                    // Cale stocare
                    var storagePath = Path.Combine(_env.WebRootPath, "images", fileName);
                    var databaseFileName = "/images/" + fileName;

                    // Salvare fișier
                    using (var fileStream = new FileStream(storagePath, FileMode.Create))
                    {
                        await Image.CopyToAsync(fileStream);
                    }
                    ModelState.Remove(nameof(course.ImagePath));
                    course.ImagePath = databaseFileName;
                }

                if (TryValidateModel(course))
                {
                    // Adăugare curs
                    db.Courses.Add(course);
                    await db.SaveChangesAsync();
                    TempData["message"] = "The course was added successfully.";
                    TempData["messageType"] = "alert-success";
                    // Redirecționare după succes
                    return RedirectToAction("Index", "Courses");
                }
                course.CategoryList = await GetAllCategories();
                return View(course);
            }
            catch(Exception ex)
            {
                ModelState.AddModelError("", "A apărut o eroare la salvarea imaginii: " + ex.Message);
                course.CategoryList = await GetAllCategories();
                return View(course);
            }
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
