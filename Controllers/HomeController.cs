using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using System.Diagnostics;

namespace MiniELearning.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext db;

        private readonly IWebHostEnvironment _env;

        public HomeController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            db = context;
            _env = env;

        }
        public async Task<IActionResult> Index(int? categoryId, int page = 1)
        {
            const int pageSize = 1;
            if (page < 1) page = 1;

            IQueryable<Course> query = db.Courses.Include(c => c.Category)
                                    .Where(c => c.Status == Status.Approved);

            // filtrare dupa categoriue
            if (categoryId.HasValue)
            {
                var category = await db.Categories.FindAsync(categoryId.Value);
                if (category == null)
                {
                    TempData["ErrorMessage"] = "This category does not exist.";
                    return RedirectToAction(nameof(Index));
                }

                query = query.Where(c => c.CategoryId == categoryId.Value);
                ViewBag.CategoryName = category.Name;
            }
            ViewBag.CategoryId = categoryId;

            query = query.OrderBy(c => c.Title);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            if (totalPages > 0 && page > totalPages)
                page = totalPages;

            var courses = await query.Skip((page - 1) * pageSize)
                                      .Take(pageSize)
                                      .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(courses);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

    }
}
