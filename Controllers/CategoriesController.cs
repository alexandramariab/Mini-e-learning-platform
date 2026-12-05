using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;

namespace MiniELearning.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _db;

        public CategoriesController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: /Categories
        public async Task<IActionResult> Index()
        {
            var categories = await _db.Categories
                .Include(c => c.Courses)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        // GET: /Categories/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Categories/Create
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

            if (!await TrySaveAsync())
            {
                return View(category);
            }

            TempData["SuccessMessage"] = $"Category \"{category.Name}\" was added successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Categories/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _db.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // POST: /Categories/Edit/5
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

            existing.Name = category.Name;

            if (!await TrySaveAsync())
            {
                return View(category);
            }

            TempData["SuccessMessage"] = $"Category \"{existing.Name}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Categories/Delete/5  -> confirmation page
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

        // POST: /Categories/Delete/5  -> the actual deletion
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

            // 1. Save the data we need BEFORE deleting (afterwards it is gone from the database).
            var categoryName = category.Name;
            var courseCount = category.Courses.Count;
            // TODO (stage 2): collect the image paths of the courses here.

            // 2. Delete the category. Its courses are deleted in cascade (ON DELETE CASCADE).
            _db.Categories.Remove(category);
            await _db.SaveChangesAsync();

            // TODO (stage 2): delete the image files from disk here.

            TempData["SuccessMessage"] =
                $"Category \"{categoryName}\" and its {courseCount} course(s) were deleted.";
            return RedirectToAction(nameof(Index));
        }


        // Verifică dacă mai există o categorie cu același nume (în afară de cea editată).
        private Task<bool> NameExistsAsync(string name, int excludeId = 0)
        {
            return _db.Categories.AnyAsync(c => c.Name == name && c.Id != excludeId);
        }

        // Plasă de siguranță: dacă două persoane salvează același nume în același moment,
        // indexul unic din baza de date refuză a doua salvare.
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
}