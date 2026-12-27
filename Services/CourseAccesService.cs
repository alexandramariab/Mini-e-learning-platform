using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using System.Security.Claims;

namespace MiniELearning.Services;
// D2-13
//serviciu handler pt a determina proprietarul obiectului sau drepturile de vizionare a resurselor
public interface ICourseAccessService
{
    Task<bool> IsCourseOwnerAsync(int courseId, string? userId);
    Task<bool> IsLessonOwnerAsync(int lessonId, string? userId);
    Task<bool> IsBlockOwnerAsync(int blockId, string? userId);

    Task<bool> CanManageCourseAsync(int courseId, ClaimsPrincipal user);
    Task<bool> CanManageLessonAsync(int lessonId, ClaimsPrincipal user);
    Task<bool> CanManageBlockAsync(int blockId, ClaimsPrincipal user);
    Task<bool> CanViewCourseAsync(int courseId, ClaimsPrincipal user);
        //ascunde cursurile pending si rejected
        //TODO: ascunde cursurile pt: studentii not enrolled sau neautentificati si instructorii straini
}

public class CourseAccessService : ICourseAccessService
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;

    public CourseAccessService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        db = context;
        _userManager = userManager;
    }

    public async Task<bool> IsCourseOwnerAsync(int courseId, string? userId)
    {
        if (string.IsNullOrEmpty(userId)) return false;

        return await db.Courses.AnyAsync(c => c.Id == courseId && c.UserId == userId);
    }

    public async Task<bool> IsLessonOwnerAsync(int lessonId, string? userId)
    {
        if (string.IsNullOrEmpty(userId)) return false;

        return await db.Lessons.AnyAsync(l => l.Id == lessonId 
                                        && l.Course != null 
                                        && l.Course.UserId == userId);
    }

    public async Task<bool> IsBlockOwnerAsync(int blockId, string? userId)
    {
        if (string.IsNullOrEmpty(userId)) return false;

        return await db.LessonBlocks.AnyAsync(b => b.Id == blockId
                                                && b.Lesson != null
                                                && b.Lesson.Course != null
                                                && b.Lesson.Course.UserId == userId);
    }
    public async Task<bool> CanViewCourseAsync(int courseId, ClaimsPrincipal user)
    {
        var courseInfo = await db.Courses
                                        .Where(c => c.Id == courseId)
                                        .Select(c => new { c.Status })
                                        .FirstOrDefaultAsync();

        if (courseInfo is null)
        {
            return false;
        }

        if (courseInfo.Status == Status.Approved)
        {
            return true;
        }

        // Pending sau Rejected: vizibil doar pentru Admin
        return user.Identity?.IsAuthenticated == true && user.IsInRole("Admin");
    }

    public async Task<bool> CanManageCourseAsync(int courseId, ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin")) return true;
        var userId = _userManager.GetUserId(user);
        return await IsCourseOwnerAsync(courseId, userId);
    }

    public async Task<bool> CanManageLessonAsync(int lessonId, ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin")) return true;
        var userId = _userManager.GetUserId(user);
        return await IsLessonOwnerAsync(lessonId, userId);
    }

    public async Task<bool> CanManageBlockAsync(int blockId, ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin")) return true;
        var userId = _userManager.GetUserId(user);
        return await IsBlockOwnerAsync(blockId, userId);
    }
}
