using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client.NativeInterop;
using MiniELearning.Data;
using MiniELearning.Models;
using MiniELearning.Services;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
namespace MiniELearning.Controllers;

//primeste un LessonId si gestioneaza ordonarea, adaugarea si stergerea blocurilor
[Authorize]
public class LessonBlocksController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly IWebHostEnvironment _env;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ICourseAccessService _courseAccess;

    public LessonBlocksController(ApplicationDbContext context, 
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
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles ="Admin,Instructor")]
    public async Task<IActionResult> AddBlock(
                                                int lessonId,
                                                string blockType,
                                                string? textContent,
                                                IFormFile? imageFile,
                                                string? videoUrl)
    {
        var lessonExists = await db.Lessons.AnyAsync(l => l.Id == lessonId);
        if (!lessonExists)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageLessonAsync(lessonId, User);
        if (!canManage)
        {
            return Forbid();
        }

        if (!Enum.TryParse<LessonBlockType>(blockType?.Trim(), ignoreCase: true, out var parsedType) ||
            !Enum.IsDefined(typeof(LessonBlockType), parsedType))
        {
            return RedirectToAction("Show", "Lessons", new { id = lessonId });
        }

        int nextOrder = (await db.LessonBlocks
                                            .Where(b => b.LessonId == lessonId)
                                            .MaxAsync(b => (int?)b.Order) ?? 0) + 1;

        var block = new LessonBlock
        {
            LessonId = lessonId,
            Order = nextOrder,
            Type = parsedType
        };

        switch (parsedType)
        {
            case LessonBlockType.Text:
                var sanitizer = new Ganss.Xss.HtmlSanitizer();
                sanitizer.AllowedTags.Remove("script");

                string sanitizedHtml = sanitizer.Sanitize(textContent!).Trim();
                string plainText = Regex.Replace(sanitizedHtml ?? string.Empty, "<.*?>", string.Empty).Trim();
                bool hasImage = sanitizedHtml.Contains("<img", StringComparison.OrdinalIgnoreCase);

                if (string.IsNullOrWhiteSpace(plainText) && !hasImage)
                {
                    TempData["TextBlockError"] = "The text block cannot be empty or contain only removed markup.";
                    return RedirectToAction("Show", "Lessons", new { id = lessonId });
                }

                block.TextContent = sanitizedHtml;

                var validationResults = new List<ValidationResult>();
                var context = new ValidationContext(block);

                if (!Validator.TryValidateObject(block, context, validationResults, validateAllProperties: true))
                {
                    TempData["TextLengthError"] = validationResults.First().ErrorMessage;
                    return RedirectToAction("Show", "Lessons", new { id = lessonId });
                }
                break;

            case LessonBlockType.Image:
                if (imageFile == null || imageFile.Length == 0)
                {
                    TempData["ImageBlockError"] = "Please select an image file to upload.";
                    return RedirectToAction("Show", "Lessons", new { id = lessonId });
                }

                var validationError = ValidateImageFile(imageFile);
                if (validationError != null)
                {
                    TempData["ImageBlockError"] = validationError;
                    return RedirectToAction("Show", "Lessons", new { id = lessonId });
                }

                block.MediaPath = await SaveImageAsync(imageFile);
                break;

            case LessonBlockType.Video:
                if (string.IsNullOrWhiteSpace(videoUrl))
                {
                    TempData["VideoBlockError"] = "Please enter a valid YouTube URL.";
                    return RedirectToAction("Show", "Lessons", new { id = lessonId });
                }

                var extractedVideoId = ExtractYouTubeId(videoUrl);
                if (string.IsNullOrWhiteSpace(extractedVideoId))
                {
                    TempData["VideoBlockError"] = "Could not extract a valid YouTube video ID from the provided URL.";
                    return RedirectToAction("Show", "Lessons", new { id = lessonId });
                }

                block.EmbedURL = extractedVideoId;
                break;
        }

        db.LessonBlocks.Add(block);
        await db.SaveChangesAsync();

        return RedirectToAction("Show", "Lessons", new { id = lessonId });
    }

    [HttpGet]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> EditBlock(int id)
    {
        var block = await db.LessonBlocks.FirstOrDefaultAsync(b => b.Id == id);
        if (block is null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageBlockAsync(id, User))
        {
            return Forbid();
        }

        ViewBag.InitialVideoUrl = block.Type == LessonBlockType.Video && !string.IsNullOrWhiteSpace(block.EmbedURL)
            ? $"https://www.youtube.com/watch?v={block.EmbedURL}"
            : string.Empty;

        return View(block);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> EditBlock(
        int id,
        string? textContent,
        IFormFile? imageFile,
        string? videoUrl)
    {
        var block = await db.LessonBlocks.FirstOrDefaultAsync(b => b.Id == id);
        if (block is null)
        {
            return NotFound();
        }

        if (!await _courseAccess.CanManageBlockAsync(id, User))
        {
            return Forbid();
        }

        ViewBag.InitialVideoUrl = videoUrl ?? (block.Type == LessonBlockType.Video && !string.IsNullOrWhiteSpace(block.EmbedURL)
            ? $"https://www.youtube.com/watch?v={block.EmbedURL}"
            : string.Empty);

        switch (block.Type)
        {
            case LessonBlockType.Text:
                var sanitizer = new Ganss.Xss.HtmlSanitizer();
                sanitizer.AllowedTags.Remove("script");

                string sanitizedHtml = sanitizer.Sanitize(textContent ?? string.Empty).Trim();
                string plainText = Regex.Replace(sanitizedHtml, "<.*?>", string.Empty).Trim();
                bool hasImage = sanitizedHtml.Contains("<img", StringComparison.OrdinalIgnoreCase);

                if (string.IsNullOrWhiteSpace(plainText) && !hasImage)
                {
                    ModelState.AddModelError(string.Empty, "The text block cannot be empty or contain only removed markup.");
                    block.TextContent = textContent;
                    return View(block);
                }

                block.TextContent = sanitizedHtml;

                var validationResults = new List<ValidationResult>();
                var context = new ValidationContext(block);
                if (!Validator.TryValidateObject(block, context, validationResults, validateAllProperties: true))
                {
                    foreach (var err in validationResults)
                    {
                        ModelState.AddModelError(string.Empty, err.ErrorMessage ?? "Invalid block content.");
                    }
                    return View(block);
                }
                break;

            case LessonBlockType.Image:
                if (imageFile != null && imageFile.Length > 0)
                {
                    var validationError = ValidateImageFile(imageFile);
                    if (validationError != null)
                    {
                        ModelState.AddModelError(string.Empty, validationError);
                        return View(block);
                    }

                    block.MediaPath = await SaveImageAsync(imageFile);
                }
                else if (string.IsNullOrWhiteSpace(block.MediaPath))
                {
                    ModelState.AddModelError(string.Empty, "Please select an image file to upload.");
                    return View(block);
                }
                break;

            case LessonBlockType.Video:
                if (string.IsNullOrWhiteSpace(videoUrl))
                {
                    ModelState.AddModelError(string.Empty, "Please enter a valid YouTube URL.");
                    return View(block);
                }

                var extractedVideoId = ExtractYouTubeId(videoUrl);
                if (string.IsNullOrWhiteSpace(extractedVideoId))
                {
                    ModelState.AddModelError(string.Empty, "Could not extract a valid YouTube video ID from the provided URL.");
                    return View(block);
                }

                block.EmbedURL = extractedVideoId;
                break;
        }

        await db.SaveChangesAsync();

        TempData["message"] = "Block updated successfully.";
        TempData["messageType"] = "alert-success";

        return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles ="Admin,Instructor")]
    public async Task<IActionResult> DeleteBlock(int id)
    {
        var block = await db.LessonBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageBlockAsync(block.Id, User);
        if (!canManage)
        {
            return Forbid();
        }

        int lessonId = block.LessonId;

        switch (block.Type)
        {
            case LessonBlockType.Image:
                DeleteLocalImageIfSafe(block.MediaPath);
                break;

            case LessonBlockType.Text:
                break;

            case LessonBlockType.Video:
                break;
        }

        db.LessonBlocks.Remove(block);
        await db.SaveChangesAsync();

        return RedirectToAction("Show", "Lessons", new { id = lessonId });
    }

    private void DeleteLocalImageIfSafe(string? mediaPath)
    {
        const string defaultImagePath = "/images/espresso.jpg";
        if (string.IsNullOrWhiteSpace(mediaPath)) return;

        var normalizedDbPath = mediaPath.Trim().Replace('\\', '/');
        var normalizedDefaultPath = defaultImagePath.Trim().Replace('\\', '/');

        bool isDefault =
            string.Equals(normalizedDbPath, normalizedDefaultPath, StringComparison.OrdinalIgnoreCase) ||
            normalizedDbPath.EndsWith(normalizedDefaultPath, StringComparison.OrdinalIgnoreCase);

        if (isDefault) return;

        var imagesRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "images"));
        var relativePath = normalizedDbPath.TrimStart('/');
        var candidatePath = Path.GetFullPath(Path.Combine(_env.WebRootPath, relativePath));

        bool isInsideImagesFolder =
            candidatePath.StartsWith(imagesRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(candidatePath, imagesRoot, StringComparison.OrdinalIgnoreCase);

        if (isInsideImagesFolder && System.IO.File.Exists(candidatePath))
        {
            System.IO.File.Delete(candidatePath);
        }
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

    private static string? ExtractYouTubeId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        var match = Regex.Match(
            url.Trim(),
            @"(?:youtube\.com/(?:watch\?v=|embed/|shorts/)|youtu\.be/)([A-Za-z0-9_-]{11})",
            RegexOptions.IgnoreCase);

        return match.Success ? match.Groups[1].Value : null;
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles ="Admin,Instructor")]
    public async Task<IActionResult> MoveUp(int id)
    {
        var block = await db.LessonBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageBlockAsync(id, User);
        if (!canManage)
        {
            return Forbid();
        }

        var previousBlock = await db.LessonBlocks
            .Where(b => b.LessonId == block.LessonId && b.Order < block.Order)
            .OrderByDescending(b => b.Order)
            .FirstOrDefaultAsync();

        if (previousBlock is not null)
        {
            int tempOrder = block.Order;
            block.Order = previousBlock.Order;
            previousBlock.Order = tempOrder;

            await db.SaveChangesAsync();
        }

        return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveDown(int id)
    {
        var block = await db.LessonBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
        }
        var canManage = await _courseAccess.CanManageBlockAsync(id, User);
        if (!canManage)
        {
            return Forbid();
        }

        var nextBlock = await db.LessonBlocks
            .Where(b => b.LessonId == block.LessonId && b.Order > block.Order)
            .OrderBy(b => b.Order)
            .FirstOrDefaultAsync();

        if (nextBlock is not null)
        {
            int tempOrder = block.Order;
            block.Order = nextBlock.Order;
            nextBlock.Order = tempOrder;

            await db.SaveChangesAsync();
        }

        return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
    }
}

