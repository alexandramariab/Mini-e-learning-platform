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
        public async Task<IActionResult> Index(int page=1)
        {
            const int pageSize = 1;
            if (page < 1) page = 1;

            var query = db.Courses.Include(c => c.Category)
                                    .Where(c => c.Status == Status.Approved)
                                    .OrderBy(c => c.Title);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            if (totalPages > 0 && page > totalPages)
                page = totalPages;

            var courses = await query.Skip((page-1)*pageSize)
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
