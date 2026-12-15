using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;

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
    }
}
