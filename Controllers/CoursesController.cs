using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; // SelectListItem (lista pentru dropdown)
using Microsoft.EntityFrameworkCore; // Include(), ToListAsync(), FirstOrDefaultAsync() etc.
using Microsoft.Identity.Client.NativeInterop;
using MiniELearning.Data;
using MiniELearning.Models;
using MiniELearning.Services;

namespace MiniELearning.Controllers;

[Authorize]
public class CoursesController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly IWebHostEnvironment _env;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ICourseAccessService _courseAccess;


    public CoursesController(ApplicationDbContext context, 
                                IWebHostEnvironment env,
                                UserManager<ApplicationUser> userManager,
                                RoleManager<IdentityRole> roleManager,
                                ICourseAccessService courseAccess)
    {
        db = context;
        _env = env;
        _userManager = userManager;
        _roleManager = roleManager;
        _courseAccess = courseAccess;
    }

    [HttpGet]
    [Authorize(Roles ="Admin")]
    public async Task<IActionResult> Index(int page = 1) //ALL COURSES PAGE (si cele pending/rejected)
    {
        const int pageSize = 1;
        if (page < 1) page = 1;

        var query = db.Courses.Include(c => c.Category)
                              .Include(u => u.User) //instructorul care a creat cursul
                              .Include(c => c.Enrollments) // D1-16
                              .OrderBy(c => c.Title);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        var courses = await query
                                .Skip((page - 1) * pageSize)
                                .Take(pageSize)
                                .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;

        return View(courses);
    }

    [HttpGet]
    [AllowAnonymous] // D1-14: visitors can see the approved courses
    public async Task<IActionResult> Show(int id)
    {
        var userId = _userManager.GetUserId(User); // null for visitors

        if (!await _courseAccess.CanViewCourseAsync(id, User))
        {
            return NotFound();
        }

        Course? c = await db.Courses
            .Include(e => e.Category)
            .Include(u => u.User) // instructorul care a creat cursul
            .Include(c => c.Lessons.OrderBy(l => l.OrdNum))
                .ThenInclude(l => l.Blocks)
            .Include(c => c.Enrollments) // D1-16
            .Include(c => c.Wishlists.Where(w => w.UserId == userId)) // D1-20: only mine
            .Include(c => c.Reviews
                .OrderByDescending(r => r.CreatedAt))
                .ThenInclude(r => r.User)
            .Include(c => c.FaqItems) // D2-29
            .AsSplitQuery() // separate queries for collections
            .FirstOrDefaultAsync(c => c.Id == id);

        if (c is null)
        {
            return NotFound();
        }

        var allReviews = c.Reviews
            .OrderByDescending(r => r.CreatedAt)
            .ToList();

        Review? myReview = !string.IsNullOrEmpty(userId)
            ? allReviews.FirstOrDefault(r => r.UserId == userId)
            : null;

        List<Review> otherReviews = myReview is not null
            ? allReviews.Where(r => r.Id != myReview.Id).ToList()
            : allReviews;

        List<int> ratings = allReviews
            .Where(r => r.Rating.HasValue)
            .Select(r => r.Rating!.Value)
            .ToList();

        bool isEnrolled = !string.IsNullOrEmpty(userId) && c.Enrollments.Any(e => e.UserId == userId);
        bool hasReviewed = myReview is not null;

        ViewBag.IsEnrolled = isEnrolled;
        ViewBag.HasReviewed = hasReviewed;

        ViewBag.AllReviewsCount = allReviews.Count;
        ViewBag.MyReview = myReview;
        ViewBag.OtherReviews = otherReviews;
        ViewBag.RatingsCount = ratings.Count;
        ViewBag.AverageRating = ratings.Count > 0 ? ratings.Average() : 0.0;

        ViewBag.CanManageCourse = await _courseAccess.CanManageCourseAsync(id, User);
        // poate modifica doar cine are acces

        ViewBag.CanViewCourse = await _courseAccess.CanViewCourseContentAsync(id, User);
        // pot vedea tot doar studentii enrolled

        // D2-29
        ViewBag.CourseId = c.Id;
        ViewBag.CourseInstructorId = c.UserId;
        ViewBag.CanManageFaq = ViewBag.CanManageCourse;
        ViewBag.CourseFaqItems = c.FaqItems
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Id)
            .ToList();

        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
        }

        return View(c);
    }

    // D1-16: enroll the student in a course
    // D1-18: with concurrency control, so the last place cannot be taken twice
    [HttpPost]
    [AllowAnonymous] // visitors are sent to Login by CheckStudentActionAsync
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(int id, string? returnUrl)
    {
        var refused = await CheckStudentActionAsync(id);
        if (refused != null)
        {
            return refused;
        }

        var userId = _userManager.GetUserId(User)!;
        const int maxAttempts = 10;

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            // read the course again at every attempt, to see the real number of places
            var course = await db.Courses
                                 .Include(c => c.Enrollments)
                                 .FirstOrDefaultAsync(c => c.Id == id && c.Status == Status.Approved);
            if (course == null)
            {
                return NotFound();
            }

            if (course.Enrollments.Any(e => e.UserId == userId))
            {
                TempData["InfoMessage"] = "You are already enrolled in this course.";
                return BackTo(returnUrl, id); // D1-21
            }

            if (course.AvailableSeats == 0)
            {
                TempData["ErrorMessage"] = "There are no more seats available for this course."; // D1-19
                return BackTo(returnUrl, id); // D1-21
            }

            db.Enrollments.Add(new Enrollment
            {
                UserId = userId,
                CourseId = id,
                EnrollmentDate = DateTime.Now
            });

            db.Entry(course).Property(c => c.MaxEnrollments).IsModified = true;
            // D1-20: an enrolled course leaves the wishlist, in the same transaction
            var wishlistItem = await db.Wishlists.FindAsync(userId, id);
            if (wishlistItem != null)
            {
                db.Wishlists.Remove(wishlistItem);
            }

            try
            {
                await db.SaveChangesAsync();
                TempData["SuccessMessage"] = $"You are now enrolled in \"{course.Title}\".";
                return BackTo(returnUrl, id); // D1-21
            }
            catch (DbUpdateException) 
            {
                db.ChangeTracker.Clear();
                await Task.Delay(Random.Shared.Next(10, 100)); 
            }
        }

        TempData["ErrorMessage"] = "Too many students are enrolling right now. Please try again.";
        return BackTo(returnUrl, id); // D1-21
    }

    // D1-22
    [HttpGet]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> MyCourses()
    {
        var userId = _userManager.GetUserId(User);

        // enrollments
        var enrollments = await db.Enrollments
                                  .Include(e => e.Course)
                                      .ThenInclude(c => c!.Category)
                                  .Include(e => e.Course)
                                      .ThenInclude(c => c!.User)
                                  .Include(e => e.Course)
                                      .ThenInclude(c => c!.Lessons.OrderBy(l => l.OrdNum).ThenBy(l => l.Id))
                                  .Where(e => e.UserId == userId)
                                  .OrderByDescending(e => e.EnrollmentDate)
                                  .ToListAsync();

        // wishlist
        ViewBag.WishlistCourses = await db.Courses
                                          .Include(c => c.Category)
                                          .Include(c => c.User)
                                          .Include(c => c.Enrollments)
                                          .Include(c => c.Wishlists.Where(w => w.UserId == userId))
                                          .Where(c => c.Status == Status.Approved
                                                   && c.Wishlists.Any(w => w.UserId == userId))
                                          .OrderBy(c => c.Title)
                                          .ToListAsync();

        return View(enrollments);
    }

    // D1-22: the wishlist is now a section of "My courses"
    [HttpGet]
    [Authorize(Roles = "Student")]
    public IActionResult Wishlist()
    {
        return RedirectToAction("MyCourses");
    }

    // D1-20: add a course to the wishlist (the button is visible for visitors too)
    [HttpPost]
    [AllowAnonymous] // visitors are sent to Login by CheckStudentActionAsync
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToWishlist(int id, string? returnUrl)
    {
        var refused = await CheckStudentActionAsync(id);
        if (refused != null)
        {
            return refused;
        }

        var userId = _userManager.GetUserId(User)!;

        if (await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == id))
        {
            TempData["ErrorMessage"] = "You are already enrolled in this course, so it cannot be added to your wishlist.";
            return BackTo(returnUrl, id);
        }

        if (await db.Wishlists.AnyAsync(w => w.UserId == userId && w.CourseId == id))
        {
            TempData["InfoMessage"] = "This course is already in your wishlist.";
            return BackTo(returnUrl, id);
        }

        db.Wishlists.Add(new Wishlist
        {
            UserId = userId,
            CourseId = id,
            AddedDate = DateTime.Now
        });

        try
        {
            await db.SaveChangesAsync();
            TempData["SuccessMessage"] = "The course was added to your wishlist.";
        }
        catch (DbUpdateException)
        {
            // double click: the other request has already saved it
            TempData["InfoMessage"] = "This course is already in your wishlist.";
        }

        return BackTo(returnUrl, id);
    }

    // D1-20: remove a course from the wishlist of the logged in student
    [HttpPost]
    [Authorize(Roles = "Student")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFromWishlist(int id, string? returnUrl)
    {
        var userId = _userManager.GetUserId(User)!;

        // the student is part of the key, so nobody can remove from another wishlist
        var deleted = await db.Wishlists
                              .Where(w => w.UserId == userId && w.CourseId == id)
                              .ExecuteDeleteAsync();

        if (deleted > 0)
        {
            TempData["SuccessMessage"] = "The course was removed from your wishlist.";
        }
        else
        {
            TempData["InfoMessage"] = "This course is not in your wishlist.";
        }

        return BackTo(returnUrl, id);
    }

    // D1-20: back to the page where the button was clicked (only pages from our site)
    private IActionResult BackTo(string? returnUrl, int courseId)
    {
        if (Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Show", new { id = courseId });
    }

    // D1-14: the common checks for Enroll and AddToWishlist.
    // Returns null when the user is a student and the course is approved.
    private async Task<IActionResult?> CheckStudentActionAsync(int id)
    {
        bool courseExists = await db.Courses.AnyAsync(c => c.Id == id && c.Status == Status.Approved);
        if (!courseExists)
        {
            return NotFound();
        }

        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToPage("/Account/Login", new
            {
                area = "Identity",
                returnUrl = Url.Action("Show", "Courses", new { id })
            });
        }

        // only the students can enroll or use the wishlist
        if (!User.IsInRole("Student"))
        {
            return Forbid();
        }

        return null;
    }

    [HttpGet]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> InstructorsCourses(int page = 1)
    {
        var userId = _userManager.GetUserId(User);

        const int pageSize = 1;
        if (page < 1) page = 1;

        var query = db.Courses
                    .Include(c => c.Category)
                    .Include(c => c.User)
                    .Include(c => c.Lessons)
                        .ThenInclude(l => l.Blocks)
                    .Include(c => c.Reviews)
                        .ThenInclude(r => r.User)
                    .Where(c => c.UserId == userId) // instructorul care a creat cursul
                    .OrderBy(c => c.Title);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        var courses = await query
                                .Skip((page - 1) * pageSize)
                                .Take(pageSize)
                                .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;

        return View(courses);
    }

    [HttpGet]
    [Authorize(Roles ="Instructor,Admin")]
    public async Task<IActionResult> Create()
    {
        var course = new Course
        {
            CategoryList = await GetAllCategories()
        };
        return View(course);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> Create(Course course, IFormFile? Image)
    {
        course.UserId = _userManager.GetUserId(User); 

        try
        {
            if (Image != null && Image.Length > 0)
            {
                var validationError = ValidateImageFile(Image); //metoda helper

                if (validationError != null)
                {
                    ModelState.AddModelError("ImagePath", validationError);
                    course.CategoryList = await GetAllCategories();
                    return View(course);
                }

                course.ImagePath = await SaveImageAsync(Image); //metoda helper
            }
            else if (string.IsNullOrWhiteSpace(course.ImagePath))
            {
                course.ImagePath = Course.DefaultImagePath;
            }

            ModelState.Remove(nameof(course.ImagePath));

            if (TryValidateModel(course))
            {
                db.Courses.Add(course);
                await db.SaveChangesAsync();
                TempData["SuccessMessage"] = "The course was added successfully.";
                return RedirectToAction("InstructorsCourses", "Courses", new { id = course.Id});
            }
            course.CategoryList = await GetAllCategories();
            return View(course);
        }
        catch(Exception ex)
        {
            ModelState.AddModelError("", "A apărut o eroare la salvarea imaginii: " + ex.Message);
            course.CategoryList = await GetAllCategories();
            return View(course);
        }
    }

    [HttpGet]
    [Authorize(Roles ="Instructor,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        Course? c = await db.Courses
                            .Include(e => e.Category)
                            .FirstOrDefaultAsync(e => e.Id == id);
        if(c is null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageCourseAsync(c.Id, User);
        if (!canManage)
        {
            return Forbid();
        }

        c.CategoryList = await GetAllCategories();
        return View(c);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> Edit(int id, Course requestCourse, IFormFile? Image)
    {
        Course? c = await db.Courses
                            .Include(e => e.Category)
                            .Include(e => e.Enrollments) // D1-18
                            .FirstOrDefaultAsync(e => e.Id == id);
        if (c is null)
        {
            return NotFound();
        }

        // daca userul nu are drepturi de editare
        var canManage = await _courseAccess.CanManageCourseAsync(c.Id, User);
        if (!canManage)
        {
            return Forbid();
        }

        // D1-18: not fewer places than the students already enrolled
        if (requestCourse.MaxEnrollments < c.CurrentEnrollments)
        {
            ModelState.AddModelError("MaxEnrollments",
                $"The maximum cannot be lower than the number of students already enrolled ({c.CurrentEnrollments}).");
        }

        // D1-07: wrong data duce la the form again
        if (!ModelState.IsValid)
        {
            requestCourse.CategoryList = await GetAllCategories();
            return View(requestCourse);
        }

        string? oldTitle = string.IsNullOrWhiteSpace(c.Title) ? null : c.Title.Trim();
        string? newTitle = string.IsNullOrWhiteSpace(requestCourse.Title) ? null : requestCourse.Title.Trim();

        string? oldDescription = string.IsNullOrWhiteSpace(c.Description) ? null : c.Description.Trim();
        string? newDescription = string.IsNullOrWhiteSpace(requestCourse.Description) ? null : requestCourse.Description.Trim();

        bool hasNewImage = Image != null && Image.Length > 0;

        bool hasChanges = hasNewImage
            || oldTitle != newTitle
            || oldDescription != newDescription
            || c.MaxEnrollments != requestCourse.MaxEnrollments
            || c.Level != requestCourse.Level
            || c.CategoryId != requestCourse.CategoryId;

        if (!hasChanges)
        {
            c.CategoryList = await GetAllCategories();
            return View(c);
        }

        try
        {
            c.Title = requestCourse.Title;
            c.Description = requestCourse.Description;
            c.MaxEnrollments = requestCourse.MaxEnrollments;
            c.Level = requestCourse.Level;
            // D1-07: after every edit the course goes back to "Pending"
            // and leaves the catalog until it is approved again.
            c.Status = Status.Pending;
            c.CategoryId = requestCourse.CategoryId;

            ModelState.Clear();

            if (hasNewImage)
            {
                var validationError = ValidateImageFile(Image!); // helper

                if (validationError != null)
                {
                    ModelState.AddModelError("ImagePath", validationError);
                    c.CategoryList = await GetAllCategories();
                    return View(c);
                }

                c.ImagePath = await SaveImageAsync(Image!); // helper
            }
            else if (string.IsNullOrWhiteSpace(c.ImagePath))
            {
                c.ImagePath = Course.DefaultImagePath;
            }

            TryValidateModel(c);

            if (!ModelState.IsValid)
            {
                c.CategoryList = await GetAllCategories();
                return View(c);
            }

            await db.SaveChangesAsync();
            TempData["SuccessMessage"] = "The course was saved and is waiting for approval again.";
            return RedirectToAction("Show", new { id = c.Id });
        }
        catch (DbUpdateConcurrencyException)
        {
            // D1-18: a student enrolled exactly while the course was being saved
            ModelState.AddModelError("", "The course was changed in the meantime. Please open it again and repeat the edit.");
            c.CategoryList = await GetAllCategories();
            return View(c);
        }
        catch (Exception e)
        {
            ModelState.AddModelError("", "An error occured: " + e.Message);
            c.CategoryList = await GetAllCategories();
            return View(c);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles ="Admin,Instructor")]
    public async Task<IActionResult> Delete(int id)
    {

        Course? c = await db.Courses.FindAsync(id);
        if (c is null)
        {
            return NotFound();
        }

        //daca userul nu are drepturi de editare
        var canManage = await _courseAccess.CanManageCourseAsync(c.Id, User);
        if (!canManage)
        {
            return Forbid();
        }

        if (!string.IsNullOrWhiteSpace(c.ImagePath))
        {
            var normalizedDbPath = c.ImagePath.Trim().Replace('\\', '/');
            var normalizedDefaultPath = Course.DefaultImagePath.Trim().Replace('\\', '/');

            bool isDefaultImage =
                string.Equals(normalizedDbPath, normalizedDefaultPath, StringComparison.OrdinalIgnoreCase) || normalizedDbPath
                        .EndsWith(normalizedDefaultPath, StringComparison.OrdinalIgnoreCase);

            if (!isDefaultImage)
            {
                var imagesRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "images"));
                var relativePath = normalizedDbPath.TrimStart('/');
                var candidatePath = Path.GetFullPath(Path.Combine(_env.WebRootPath, relativePath));

                // Verificam ca fișierul se afla efectiv în wwwroot/images inainte de stergere
                bool isInsideImagesFolder =
                    candidatePath.StartsWith(imagesRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(candidatePath, imagesRoot, StringComparison.OrdinalIgnoreCase);

                if (isInsideImagesFolder && System.IO.File.Exists(candidatePath))
                {
                    System.IO.File.Delete(candidatePath);
                }
            }
        }

        db.Courses.Remove(c);
        await db.SaveChangesAsync();

        TempData["SuccessMessage"] = "The course was deleted successfully.";
        return RedirectToAction(User.IsInRole("Admin") ? "Index" : "InstructorsCourses", "Courses");
    }


    [NonAction]
    public async Task<IEnumerable<SelectListItem>> GetAllCategories()
    {
        var selectList = new List<SelectListItem>();

        var categories = await (from cat in db.Categories
                                orderby cat.Name
                                select cat).ToListAsync();
        foreach (var category in categories)
        {
            selectList.Add(new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = category.Name
            });
        }
        return selectList;
    }

    private static string? ValidateImageFile(IFormFile image, long maxBytes = 10 * 1024 * 1024)
    {
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
        var fileExtension = Path.GetExtension(image.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(fileExtension))
        {
            return "The file should be an image (jpg, jpeg, png, gif).";
        }

        if (image.Length > maxBytes)
        {
            var maxMb = maxBytes / (1024 * 1024);
            return $"The file cannot exceed {maxMb} MB.";
        }

        return null;
    }

    private async Task<string> SaveImageAsync(IFormFile image)
    {
        var folderPath = Path.Combine(_env.WebRootPath, "images");
        Directory.CreateDirectory(folderPath);

        var fileExtension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{fileExtension}";
        var storagePath = Path.Combine(folderPath, fileName);

        await using var fileStream = new FileStream(storagePath, FileMode.Create);
        await image.CopyToAsync(fileStream);

        return $"/images/{fileName}";
    }
}
