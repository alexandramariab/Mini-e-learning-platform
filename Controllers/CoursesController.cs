using Azure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; // SelectListItem (lista pentru dropdown)
using Microsoft.EntityFrameworkCore; // Include(), ToListAsync(), FirstOrDefaultAsync() etc.
using Microsoft.Identity.Client.Extensions.Msal;
using MiniELearning.Data;
using MiniELearning.Models;
//using MiniELearning.Services;
//using static System.Net.Mime.MediaTypeNames;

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

        public async Task<IActionResult> Index(int page = 1)
        {
            const int pageSize = 1;
            if (page < 1) page = 1;

            var query = db.Courses.Include(c => c.Category)
                                  .OrderBy(c => c.Title);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            if (totalPages > 0 && page > totalPages)
                page = totalPages;

            var courses = await query
                                    .Skip((page - 1) * pageSize)
                                    .Take(pageSize)
                                    .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;


            return View(courses);
        }

        public async Task<IActionResult> Show(int id)
        {
            Course? c = await db.Courses
                                .Include(e => e.Category)
                                .Include(c => c.Lessons.OrderBy(l => l.OrdNum))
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
            const string defaultImagePath = "/images/espresso.jpg";

            try
            {
                if (Image != null && Image.Length > 0)
                {
                    // Verificăm extensia
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };

                    var fileExtension = Path.GetExtension(Image.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("ImagePath", "The file should be an image (jpg, jpeg, png, gif).");
                        course.CategoryList = await GetAllCategories();
                        return View(course);
                    }

                    // Verificăm dimensiunea fișierului (maximum 10 MB)
                    if (Image.Length > 10 * 1024 * 1024)
                    {
                        ModelState.AddModelError("ImagePath", "The file cannot exceed 10 MB.");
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
                else if (string.IsNullOrWhiteSpace(course.ImagePath))
                {
                    course.ImagePath = defaultImagePath;
                    ModelState.Remove(nameof(course.ImagePath));
                }

                if (TryValidateModel(course))
                {
                    db.Courses.Add(course);
                    await db.SaveChangesAsync();
                    TempData["SuccessMessage"] = "The course was added successfully.";
                    return RedirectToAction("Show", "Courses", new { id = course.Id});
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
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course requestCourse)
        {
            Course? c = await db.Courses
                                .Include(e => e.Category)
                                .FirstOrDefaultAsync(e => e.Id == id);
            if (c is null)
            {
                return NotFound();
            }

            // D1-07: wrong data duce la the form again
            if (!ModelState.IsValid)
            {
                requestCourse.CategoryList = await GetAllCategories();
                return View(requestCourse);
            }

            try
            {
                c.Title = requestCourse.Title;
                c.Description = requestCourse.Description;
                c.MaxEnrollments = requestCourse.MaxEnrollments;
                c.Level = requestCourse.Level;
                // D1-07: after every edit the course goes back to "Pending"
                // and leaves the catalog until it is approved again.
                c.Status = Status.Pending;
                c.CategoryId = requestCourse.CategoryId;

                await db.SaveChangesAsync();
                TempData["SuccessMessage"] = "The course was saved and is waiting for approval again.";
                return RedirectToAction("Show", new { id = c.Id });
            }
            catch (Exception)
            {
                requestCourse.CategoryList = await GetAllCategories();
                return View(requestCourse);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            const string defaultImagePath = "/images/espresso.jpg";

            Course? c = await db.Courses.FindAsync(id);
            if (c is null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(c.ImagePath))
            {
                var normalizedDbPath = c.ImagePath.Trim().Replace('\\', '/');
                var normalizedDefaultPath = defaultImagePath.Trim().Replace('\\', '/');

                bool isDefaultImage =
                    string.Equals(normalizedDbPath, normalizedDefaultPath, StringComparison.OrdinalIgnoreCase) ||
                    normalizedDbPath.EndsWith(normalizedDefaultPath, StringComparison.OrdinalIgnoreCase);

                if (!isDefaultImage)
                {
                    var imagesRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "images"));
                    var relativePath = normalizedDbPath.TrimStart('/');
                    var candidatePath = Path.GetFullPath(Path.Combine(_env.WebRootPath, relativePath));

                    // Verificăm că fișierul se află efectiv în wwwroot/images înainte de ștergere
                    bool isInsideImagesFolder =
                        candidatePath.StartsWith(imagesRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(candidatePath, imagesRoot, StringComparison.OrdinalIgnoreCase);

                    if (isInsideImagesFolder && System.IO.File.Exists(candidatePath))
                    {
                        System.IO.File.Delete(candidatePath);
                    }
                }
            }

            db.Courses.Remove(c);
            await db.SaveChangesAsync();

            TempData["SuccessMessage"] = "The course was deleted successfully.";
            return RedirectToAction("Index", "Courses");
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
