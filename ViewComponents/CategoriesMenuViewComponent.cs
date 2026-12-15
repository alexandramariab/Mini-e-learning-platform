using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;

namespace MiniELearning.ViewComponents
{
    // arata categ din bd in top menu
    public class CategoriesMenuViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _db;

        public CategoriesMenuViewComponent(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var categories = await _db.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            // categ aleasa
            int.TryParse(Request.Query["categoryId"], out var selectedId);
            ViewBag.SelectedCategoryId = selectedId;

            return View(categories);
        }
    }
}