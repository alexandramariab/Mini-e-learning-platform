using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        db = context;
        _userManager = userManager;
    }

    //Dashboard instructor
    public async Task<IActionResult> Index()
    {
        var students = await _userManager.GetUsersInRoleAsync("Student");
        var instructors = await _userManager.GetUsersInRoleAsync("Instructor");

        ViewBag.StudentsCount = students.Count;
        ViewBag.InstructorsCount = instructors.Count;
        ViewBag.CoursesCount = await db.Courses.CountAsync();
        ViewBag.LessonsCount = await db.Lessons.CountAsync();
        ViewBag.PendingCoursesCount = await db.Courses.CountAsync(c => c.Status == Status.Pending);
        ViewBag.PendingRequestsCount = await db.InstructorRequests.CountAsync(r => r.Status == Status.Pending);

        return View();
    }

}