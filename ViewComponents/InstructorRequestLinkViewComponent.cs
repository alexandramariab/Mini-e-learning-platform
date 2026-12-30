using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;

namespace MiniELearning.ViewComponents
{
    // D1-24: the menu link of the student: "Become an instructor" or "My request"
    public class InstructorRequestLinkViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public InstructorRequestLinkViewComponent(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = _userManager.GetUserId(HttpContext.User);
            bool hasRequest = await _db.InstructorRequests.AnyAsync(r => r.UserId == userId);

            return View(hasRequest);
        }
    }
}