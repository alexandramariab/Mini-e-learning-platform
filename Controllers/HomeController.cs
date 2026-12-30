using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using System.Diagnostics;

namespace MiniELearning.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly IWebHostEnvironment _env;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public HomeController(ApplicationDbContext context, IWebHostEnvironment env,
                                UserManager<ApplicationUser> userManager,
                                RoleManager<IdentityRole> roleManager)
    {
        db = context;
        _env = env;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [HttpGet]
    //si utilizatorul nelogat poate vedea cursurile postate
    public async Task<IActionResult> Index(int? categoryId, Level? level, string? search, int page = 1)
    {
        const int pageSize = 1;
        if (page < 1) page = 1;
        var userId = _userManager.GetUserId(User); // D1-20, null for visitors
        IQueryable<Course> query = db.Courses
                                .Include(c => c.Category)
                                .Include(u => u.User)
                                .Include(c => c.Enrollments) // D1-16
                                .Include(c => c.Wishlists.Where(w => w.UserId == userId)) // D1-20: only mine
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

        // D1-28: filter by level, together with the category
        if (level.HasValue)
        {
            query = query.Where(c => c.Level == level.Value);
        }
        ViewBag.Level = level;

        // D1-28: the options for the two dropdowns, with the current choice selected
        var categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        ViewBag.Categories = new SelectList(categories, "Id", "Name", categoryId);
        ViewBag.Levels = new SelectList(Enum.GetValues<Level>(), level);
        // D1-27: partial search in the title (SQL Server ignores upper/lower case)
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(c => c.Title.Contains(search));
        }
        ViewBag.Search = search;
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
