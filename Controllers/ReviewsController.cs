using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using System.Security.Claims;

namespace MiniELearning.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;
    public ReviewsController(ApplicationDbContext context,
                                UserManager<ApplicationUser> userManager)
    {
        db = context;
        _userManager = userManager;
    }

    [HttpGet]
    [Authorize(Roles ="Student")]
    public async Task<IActionResult> Create(int courseId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var courseExists = await db.Courses.AnyAsync(c => c.Id == courseId);
        if (!courseExists)
        {
            return NotFound();
        }

        // Doar studentii inscrisi pot adauga review
        var isEnrolled = await db.Enrollments
                            .AnyAsync(e => e.CourseId == courseId && e.UserId == userId);

        if (!isEnrolled)
        {
            return Forbid();
        }

        // Un singur review per student / curs
        var alreadyReviewed = await db.Reviews
                            .AnyAsync(r => r.CourseId == courseId && r.UserId == userId);

        if (alreadyReviewed)
        {
            TempData["ErrorMessage"] = "You have already submitted a review for this course.";
            return RedirectToAction("Show", "Courses", new { id = courseId });
        }

        var model = new Review
        {
            CourseId = courseId
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Create(Review review)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        review.UserId = userId;
        review.CreatedAt = DateTime.Now;
        review.LastEditedAt = null;

        // pt ModelState
        ModelState.Remove(nameof(Review.UserId));
        ModelState.Remove(nameof(Review.User));
        ModelState.Remove(nameof(Review.Course));

        var courseExists = await db.Courses.AnyAsync(c => c.Id == review.CourseId);
        if (!courseExists)
        {
            return NotFound();
        }

        var isEnrolled = await db.Enrollments
                        .AnyAsync(e => e.CourseId == review.CourseId && e.UserId == userId);
            
        if (!isEnrolled)
        {
            return Forbid();
        }

        var alreadyReviewed = await db.Reviews
                        .AnyAsync(r => r.CourseId == review.CourseId && r.UserId == userId);

        if (alreadyReviewed)
        {
            ModelState.AddModelError(string.Empty, "You have already submitted a review for this course.");
        }

        if (!ModelState.IsValid)
        {
            return View(review);
        }

        db.Reviews.Add(review);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "You have already submitted a review for this course.");
            return View(review);
        }

        TempData["SuccessMessage"] = "Your review has been published.";
        return RedirectToAction("Show", "Courses", new { id = review.CourseId });
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index()
    {
        var reviews = await db.Reviews
            .AsNoTracking()
            .Include(r => r.Course)
            .Include(r => r.User)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(reviews);
    }


    [HttpGet]
    [Authorize(Roles ="Admin,Student")]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var review = await db.Reviews
            .Include(r => r.Course)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (review is null)
        {
            return NotFound();
        }

        if (review.UserId != userId)
        {
            return Forbid();
        }

        return View(review);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Student")]
    public async Task<IActionResult> Edit(int id, Review model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var review = await db.Reviews
            .Include(r => r.Course)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (review is null)
        {
            return NotFound();
        }

        if (review.UserId != userId)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(model.Text) && !model.Rating.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Please provide either a rating (1-5) or a review text.");
        }

        ModelState.Remove(nameof(Review.UserId));
        ModelState.Remove(nameof(Review.Course));
        ModelState.Remove(nameof(Review.User));

        if (!ModelState.IsValid)
        {
            model.Course = review.Course;
            model.CourseId = review.CourseId;
            return View(model);
        }
        string? newText = string.IsNullOrWhiteSpace(model.Text) ? null : model.Text.Trim();
        string? oldText = string.IsNullOrWhiteSpace(review.Text) ? null : review.Text.Trim();

        bool hasChanges = review.Rating != model.Rating || oldText != newText;

        if (!hasChanges)
        {
            model.Course = review.Course;
            model.CourseId = review.CourseId;
            return View(model);
        }

        review.Rating = model.Rating;
        review.Text = string.IsNullOrWhiteSpace(model.Text) ? null : model.Text.Trim();
        review.LastEditedAt = DateTime.Now;

        await db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Your review has been updated.";
        return RedirectToAction("Show", "Courses", new { id = review.CourseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Student")]
    public async Task<IActionResult> Delete(int id, string? returnUrl = null)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var review = await db.Reviews
            .FirstOrDefaultAsync(r => r.Id == id);

        if (review is null)
        {
            return NotFound();
        }

        bool isAdmin = User.IsInRole("Admin");
        bool isOwner = review.UserId == userId;

        if (!isOwner && !isAdmin)
        {
            return Forbid();
        }

        int courseId = review.CourseId;
        string targetUserId = review.UserId;

        db.Reviews.Remove(review);
        await db.SaveChangesAsync();

        if (isAdmin && !isOwner)
        {
            TempData[$"DeletedReviewNotice_{targetUserId}"] =
                "Your review has been deleted because it violated the platform guidelines.";
        }

        TempData["SuccessMessage"] = "Review deleted successfully.";

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        if (isAdmin && !isOwner)
        {
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction("Show", "Courses", new { id = courseId });
    }
}
