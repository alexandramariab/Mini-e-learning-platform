using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;

namespace MiniELearning.Controllers;

[Authorize]
public class InstructorRequestsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;

    public InstructorRequestsController(ApplicationDbContext context,
                                        UserManager<ApplicationUser> userManager)
    {
        db = context;
        _userManager = userManager;
    }

    // D1-24: the current status of the request
    [HttpGet]
    public async Task<IActionResult> MyRequest()
    {
        var lastRequest = await GetLastRequestAsync();
        if (lastRequest == null)
        {
            return RedirectToAction("Create");
        }

        return View(lastRequest);
    }

    // GET: the form
    [HttpGet]
    // D1-23: only the students can ask to become instructors
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Create()
    {
        // D1-24: no form while a request is waiting
        if (await HasPendingRequestAsync())
        {
            TempData["InfoMessage"] = "You already have a request waiting for an answer.";
            return RedirectToAction("MyRequest");
        }

        return View(new InstructorRequest());
    }

    // POST: only the message comes from the form
    [HttpPost]
    [ValidateAntiForgeryToken]
    // D1-23: only the students can ask to become instructors
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Create([Bind("Message")] InstructorRequest request)
    {
        // D1-24: a second pending request is blocked
        if (await HasPendingRequestAsync())
        {
            TempData["InfoMessage"] = "You already have a request waiting for an answer.";
            return RedirectToAction("MyRequest");
        }

        // set here, not in the form
        ModelState.Remove(nameof(InstructorRequest.UserId));
        request.UserId = _userManager.GetUserId(User)!;
        request.RequestDate = DateTime.Now;
        request.Status = Status.Pending;

        // the spaces at the beginning and at the end do not count
        request.Message = request.Message?.Trim() ?? string.Empty;
        if (ModelState.IsValid && request.Message.Length < 20)
        {
            ModelState.AddModelError("Message", "The message must have between 20 and 1000 characters.");
        }

        if (!ModelState.IsValid)
        {
            return View(request);
        }

        db.InstructorRequests.Add(request);

        try
        {
            await db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Your request was sent. An administrator will review it soon.";
        }
        catch (DbUpdateException)
        {
            // double click: the other request has already saved it
            TempData["InfoMessage"] = "You already have a request waiting for an answer.";
        }

        return RedirectToAction("MyRequest"); // D1-24
    }

    // D1-24: true while the logged in student has a request without an answer
    private async Task<bool> HasPendingRequestAsync()
    {
        var userId = _userManager.GetUserId(User);

        return await db.InstructorRequests
                       .AnyAsync(r => r.UserId == userId && r.Status == Status.Pending);
    }

    // the newest request of the logged in student, or null
    private async Task<InstructorRequest?> GetLastRequestAsync()
    {
        var userId = _userManager.GetUserId(User);

        return await db.InstructorRequests
                       .Where(r => r.UserId == userId)
                       .OrderByDescending(r => r.Id)
                       .FirstOrDefaultAsync();
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index(Status? status = null)
    {
        var query = db.InstructorRequests
                                    .Include(r => r.User)
                                    .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var requests = await query
                            .OrderBy(r => r.Status != Status.Pending)
                            .ThenByDescending(r => r.RequestDate)
                            .ToListAsync();

        ViewBag.SelectedStatus = status;
        return View(requests);
    }

}