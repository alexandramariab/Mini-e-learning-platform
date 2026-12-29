using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;

namespace MiniELearning.Controllers;

[Authorize(Roles ="Admin")]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public CategoriesController(ApplicationDbContext db,
                            UserManager<ApplicationUser> userManager,
                            RoleManager<IdentityRole> roleManager)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // get Categories
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = await _db.Categories
            .Include(c => c.Courses)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(categories);
    }

    // get Create
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // post Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Category category)
    {
        category.Name = category.Name?.Trim() ?? string.Empty;

        if (ModelState.IsValid && await NameExistsAsync(category.Name))
        {
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(category);
        }

        _db.Categories.Add(category);

        if (!await TrySaveAsync()) //incerc salvarea
        {
            return View(category);
        }

        TempData["SuccessMessage"] = $"Category \"{category.Name}\" was added successfully.";
        return RedirectToAction(nameof(Index));
    }

    // get Edit
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Category category)
    {
        if (id != category.Id)
        {
            return NotFound();
        }

        category.Name = category.Name?.Trim() ?? string.Empty;

        if (ModelState.IsValid && await NameExistsAsync(category.Name, excludeId: id))
        {
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(category);
        }

        var existing = await _db.Categories.FindAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        string currentName = existing.Name?.Trim() ?? string.Empty;
        if (string.Equals(currentName, category.Name, StringComparison.Ordinal))
        {
            return View(category);
        }

        existing.Name = category.Name;

        if (!await TrySaveAsync())
        {
            return View(category);
        }

        TempData["SuccessMessage"] = $"Category \"{existing.Name}\" was updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // get Delete  pag confirmare
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories
            .Include(c => c.Courses)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    // post Delete  
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _db.Categories
            .Include(c => c.Courses)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category == null)
        {
            TempData["ErrorMessage"] = "This category no longer exists.";
            return RedirectToAction(nameof(Index));
        }

        // salvam mai intai datele
        var categoryName = category.Name;
        var courseCount = category.Courses.Count;
        // TODO collect the image paths of the courses

        // stergem categoria cu tot cu tote cursurile
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();

        // TODO delete the image files 

        TempData["SuccessMessage"] =
            $"Category \"{categoryName}\" and its {courseCount} course(s) were deleted.";
        return RedirectToAction(nameof(Index));
    }


    //dacă mai există o categorie cu același nume
    private Task<bool> NameExistsAsync(string name, int excludeId = 0)
    {
        return _db.Categories.AnyAsync(c => c.Name == name && c.Id != excludeId);
    }

    // dacă două persoane salvează același nume în același moment, refuză a doua salvare
    private async Task<bool> TrySaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");
            return false;
        }
    }
}