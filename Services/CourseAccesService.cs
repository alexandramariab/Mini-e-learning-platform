using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using System.Security.Claims;

namespace MiniELearning.Services;

// D2-13 / D2-19
// Serviciu pentru determinarea proprietarului și a drepturilor de acces la cursuri, lecții și blocuri
public interface ICourseAccessService
{
    Task<bool> IsCourseOwnerAsync(int courseId, string? userId);
    Task<bool> IsLessonOwnerAsync(int lessonId, string? userId);
    Task<bool> IsBlockOwnerAsync(int blockId, string? userId);

    Task<bool> CanManageCourseAsync(int courseId, ClaimsPrincipal user);
    Task<bool> CanManageLessonAsync(int lessonId, ClaimsPrincipal user);
    Task<bool> CanManageBlockAsync(int blockId, ClaimsPrincipal user);

    Task<bool> CanViewCourseAsync(int courseId, ClaimsPrincipal user);
    Task<bool> CanViewLessonAsync(int lessonId, ClaimsPrincipal user);
    Task<bool> CanViewBlockAsync(int blockId, ClaimsPrincipal user);
    Task<bool> CanViewCourseContentAsync(int courseId, ClaimsPrincipal user);
}

public class CourseAccessService : ICourseAccessService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public CourseAccessService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _db = context;
        _userManager = userManager;
    }

    public async Task<bool> IsCourseOwnerAsync(int courseId, string? userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        return await _db.Courses
            .AsNoTracking()
            .AnyAsync(c => c.Id == courseId && c.UserId == userId);
    }

    public async Task<bool> IsLessonOwnerAsync(int lessonId, string? userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        return await _db.Lessons
            .AsNoTracking()
            .AnyAsync(l => l.Id == lessonId
                           && l.Course != null
                           && l.Course.UserId == userId);
    }

    public async Task<bool> IsBlockOwnerAsync(int blockId, string? userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        return await _db.LessonBlocks
            .AsNoTracking()
            .AnyAsync(b => b.Id == blockId
                           && b.Lesson != null
                           && b.Lesson.Course != null
                           && b.Lesson.Course.UserId == userId);
    }

    public async Task<bool> CanManageCourseAsync(int courseId, ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        var userId = _userManager.GetUserId(user);
        return await IsCourseOwnerAsync(courseId, userId);
    }

    public async Task<bool> CanManageLessonAsync(int lessonId, ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        var userId = _userManager.GetUserId(user);
        return await IsLessonOwnerAsync(lessonId, userId);
    }

    public async Task<bool> CanManageBlockAsync(int blockId, ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        var userId = _userManager.GetUserId(user);
        return await IsBlockOwnerAsync(blockId, userId);
    }

    public async Task<bool> CanViewCourseAsync(int courseId, ClaimsPrincipal user)
    {
        var courseInfo = await _db.Courses
                                    .AsNoTracking()
                                    .Where(c => c.Id == courseId)
                                    .Select(c => new { c.Status })
                                    .FirstOrDefaultAsync();

        if (courseInfo is null)
        {
            return false;
        }

        //un curs approved e vizibil de toata lumea
        if (courseInfo.Status == Status.Approved)
        {
            return true;
        }

        // Pending sau Rejected: vizibil doar pentru Admin sau proprietarul cursului
        return await CanManageCourseAsync(courseId, user);
    }

    public async Task<bool> CanViewLessonAsync(int lessonId, ClaimsPrincipal user)
    {
        var courseId = await _db.Lessons
            .AsNoTracking()
            .Where(l => l.Id == lessonId)
            .Select(l => l.CourseId)
            .FirstOrDefaultAsync();

        if (!courseId.HasValue)
        {
            return false;
        }

        return await CanViewCourseContentAsync(courseId.Value, user);
    }

    public async Task<bool> CanViewBlockAsync(int blockId, ClaimsPrincipal user)
    {
        var courseId = await _db.LessonBlocks
            .AsNoTracking()
            .Where(b => b.Id == blockId && b.Lesson != null)
            .Select(b => b.Lesson!.CourseId)
            .FirstOrDefaultAsync();

        if (!courseId.HasValue)
        {
            return false;
        }

        return await CanViewCourseContentAsync(courseId.Value, user);
    }

    public async Task<bool> CanViewCourseContentAsync(int courseId, ClaimsPrincipal user)
    {
        var userId = _userManager.GetUserId(user);
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        // Admin ai instructorul cursului au acces
        if (user.IsInRole("Admin") || await CanManageCourseAsync(courseId, user))
        {
            return true;
        }

        // Studentii au acces doar daca sunt inscrisi la un curs aprobat
        return await _db.Courses
                        .AsNoTracking()
                        .Where(c => c.Id == courseId && c.Status == Status.Approved)
                        .AnyAsync(c => _db.Enrollments.Any(e => e.CourseId == courseId && e.UserId == userId));
    }
}