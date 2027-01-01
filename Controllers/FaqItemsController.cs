using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using MiniELearning.Services;

namespace MiniELearning.Controllers;

[Authorize]
public class FaqItemsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly ICourseAccessService _courseAccess;

    public FaqItemsController(
        ApplicationDbContext context,
        ICourseAccessService courseAccess)
    {
        db = context;
        _courseAccess = courseAccess;
    }

    public async Task<IActionResult> Index(int courseId)
    {
        var course = await db.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageCourseAsync(courseId, User))
        {
            return Forbid();
        }

        var items = await db.FaqItems
            .AsNoTracking()
            .Where(f => f.CourseId == courseId)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Id)
            .ToListAsync();

        ViewBag.Course = course;
        return View(items);
    }

    // GET: FaqItems/Create?courseId=5
    public async Task<IActionResult> Create(int courseId)
    {
        var course = await db.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageCourseAsync(courseId, User))
        {
            return Forbid();
        }

        ViewBag.Course = course;
        return View(new FaqItem { CourseId = courseId });
    }

    // POST: FaqItems/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FaqItem model)
    {
        var course = await db.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == model.CourseId);

        if (course == null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageCourseAsync(course.Id, User))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Course = course;
            return View(model);
        }

        model.Question = model.Question.Trim();
        model.Answer = model.Answer.Trim();
        model.UpdatedAt = DateTime.UtcNow;

        db.FaqItems.Add(model);
        await db.SaveChangesAsync();

        TempData["message"] = "FAQ item added successfully.";
        return RedirectToAction("Show", "Courses", new { id = model.CourseId });
    }

    // GET: FaqItems/Edit/10
    public async Task<IActionResult> Edit(int id)
    {
        var faqItem = await db.FaqItems
            .Include(f => f.Course)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (faqItem == null || faqItem.Course == null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageCourseAsync(faqItem.CourseId, User))
        {
            return Forbid();
        }

        ViewBag.Course = faqItem.Course;
        return View(faqItem);
    }

    // POST: FaqItems/Edit/10
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FaqItem model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existingItem = await db.FaqItems
            .Include(f => f.Course)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (existingItem == null || existingItem.Course == null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageCourseAsync(existingItem.CourseId, User))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Course = existingItem.Course;
            return View(model);
        }

        var newQuestion = model.Question.Trim();
        var newAnswer = model.Answer.Trim();

        bool hasChanges =
            !string.Equals(existingItem.Question?.Trim(), newQuestion, StringComparison.Ordinal) ||
            !string.Equals(existingItem.Answer?.Trim(), newAnswer, StringComparison.Ordinal);

        if (!hasChanges)
        {
            TempData["message"] = "No changes were made to the FAQ item.";
            ViewBag.Course = existingItem.Course;
            model.UpdatedAt = existingItem.UpdatedAt;
            return View(model);
        }

        existingItem.Question = newQuestion;
        existingItem.Answer = newAnswer;
        existingItem.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        TempData["message"] = "FAQ item updated successfully.";
        return RedirectToAction("Show", "Courses", new { id = existingItem.CourseId });
    }

    // GET: FaqItems/Delete/10
    public async Task<IActionResult> Delete(int id)
    {
        var faqItem = await db.FaqItems
            .Include(f => f.Course)
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id);

        if (faqItem == null || faqItem.Course == null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageCourseAsync(faqItem.CourseId, User))
        {
            return Forbid();
        }

        return View(faqItem);
    }

    // POST: FaqItems/Delete/10
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var faqItem = await db.FaqItems
            .Include(f => f.Course)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (faqItem == null || faqItem.Course == null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageCourseAsync(faqItem.CourseId, User))
        {
            return Forbid();
        }

        var courseId = faqItem.CourseId;
        db.FaqItems.Remove(faqItem);
        await db.SaveChangesAsync();

        TempData["message"] = "FAQ item deleted successfully.";
        return RedirectToAction("Show", "Courses", new { id = courseId });
    }
}