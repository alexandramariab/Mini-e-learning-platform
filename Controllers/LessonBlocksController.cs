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
using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Authorization;
namespace MiniELearning.Controllers;

//primeste un LessonId si gestioneaza ordonarea, adaugarea si stergerea blocurilor
[Authorize] // D1-14: visitors are sent to Login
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

    [HttpGet]
    [Authorize(Roles="Admin,Instructor")]
    public async Task<IActionResult> AddBlock(int lessonId, LessonBlockType? type = null)
    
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

        var model = new LessonBlock
        {
            LessonId = lessonId,
            Type = type ?? LessonBlockType.Text
        };

        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Instructor")]
    public async Task<IActionResult> AddBlock(
                                                int lessonId,
                                                string blockType,
                                                string? textContent,
                                                IFormFile? imageFile,
                                                string? videoUrl)
    {
        ModelState.Remove(nameof(LessonBlock.Lesson));

        var lesson = await db.Lessons
            .Include(l => l.Blocks)
            .FirstOrDefaultAsync(l => l.Id == input.LessonId);

        if (lesson == null)
        {
            return NotFound();
        }

        var block = new LessonBlock
        {
            LessonId = input.LessonId,
            Type = blockType,
            TextContent = input.TextContent
        };

        switch (blockType)
        {
            case LessonBlockType.Text:
                if (string.IsNullOrWhiteSpace(input.TextContent) || input.TextContent.Trim() == "<p><br></p>")
                {
                    ModelState.AddModelError(nameof(LessonBlock.TextContent), "Please enter text in the editor before submitting.");
                    return View(block);
                }

                if (input.TextContent.Length > 5000)
                {
                    ModelState.AddModelError(nameof(LessonBlock.TextContent), "Text content is too long, please consider splitting into multiple paragraphs.");
                    return View(block);
                }

                block.TextContent = input.TextContent.Trim();
                break;

            case LessonBlockType.Image:
                if (imageFile == null || imageFile.Length == 0)
                {
                    ModelState.AddModelError(nameof(LessonBlock.MediaPath), "Please select an image file (jpg, jpeg, png, gif).");
                    return View(block);
                }

                var imageError = ValidateImageFile(imageFile);
                if (imageError != null)
                {
                    ModelState.AddModelError(nameof(LessonBlock.MediaPath), imageError);
                    return View(block);
                }

                block.MediaPath = await SaveImageAsync(imageFile);
                break;

            case LessonBlockType.Video:
                if (string.IsNullOrWhiteSpace(videoUrl))
                {
                    ModelState.AddModelError(nameof(LessonBlock.EmbedURL), "Please enter a valid video URL.");
                    return View(block);
                }

                var youtubeId = ExtractYouTubeId(videoUrl);
                if (string.IsNullOrWhiteSpace(youtubeId))
                {
                    ModelState.AddModelError(nameof(LessonBlock.EmbedURL), "Please enter a valid YouTube URL.");
                    return View(block);
                }

                block.EmbedURL = youtubeId;
                break;

            default:
                ModelState.AddModelError(nameof(LessonBlock.Type), "Unsupported block type.");
                return View(block);
        }

        block.Order = (lesson.Blocks?.Any() == true) ? lesson.Blocks.Max(b => b.Order) + 1 : 1;

        db.LessonBlocks.Add(block);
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
        DeletePhysicalImageIfExists(block.MediaPath);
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

    private void DeletePhysicalImageIfExists(string? mediaPath)
    {
        if (string.IsNullOrWhiteSpace(mediaPath) || string.IsNullOrWhiteSpace(_env.WebRootPath))
        {
            return;
        }

        if (Uri.TryCreate(mediaPath, UriKind.Absolute, out _))
        {
            return;
        }

        var relativePath = mediaPath
            .TrimStart('~')
            .TrimStart('/', '\\')
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);

        var webRootFullPath = Path.GetFullPath(_env.WebRootPath);
        var fullFilePath = Path.GetFullPath(Path.Combine(webRootFullPath, relativePath));

        if (!fullFilePath.StartsWith(webRootFullPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (System.IO.File.Exists(fullFilePath))
        {
            System.IO.File.Delete(fullFilePath);
        }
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


    [HttpGet]
    public async Task<IActionResult> EditBlock(int id)
    {
        var block = await db.LessonBlocks.FirstOrDefaultAsync(b => b.Id == id);
        if (block == null)
        {
            return NotFound();
        }

        if (block.Type == LessonBlockType.Text && !string.IsNullOrWhiteSpace(block.TextContent))
        {
            block.TextContent = StripHtmlTags(block.TextContent);
        }

        return View(block);
    }

    private static string StripHtmlTags(string html)
    {
        var withoutTags = Regex.Replace(html, "<.*?>", string.Empty);
        return WebUtility.HtmlDecode(withoutTags).Trim();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditBlock(int id, LessonBlock input, IFormFile? imageFile, string? videoUrl)
    {
        if (id != input.Id)
        {
            return BadRequest();
        }

        var block = await db.LessonBlocks.FirstOrDefaultAsync(b => b.Id == id);
        if (block == null)
        {
            return NotFound();
        }

        switch (block.Type)
        {
            case LessonBlockType.Text:
                if (string.IsNullOrWhiteSpace(input.TextContent))
                {
                    block.TextContent = input.TextContent;
                    ModelState.AddModelError(nameof(LessonBlock.TextContent), "Please enter text content.");
                    return View(block);
                }

                block.TextContent = input.TextContent.Trim();
                break;

            case LessonBlockType.Image:
                if (imageFile != null && imageFile.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                    if (!allowedExtensions.Contains(ext))
                    {
                        ModelState.AddModelError(nameof(LessonBlock.MediaPath), "Allowed formats: jpg, jpeg, png, gif.");
                        return View(block);
                    }

                    var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "lessons");
                    Directory.CreateDirectory(uploadsFolder);

                    var fileName = $"{Guid.NewGuid()}{ext}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(stream);
                    }

                    DeletePhysicalImageIfExists(block.MediaPath);

                    block.MediaPath = $"/uploads/lessons/{fileName}";
                }
                break;

            case LessonBlockType.Video:
                if (string.IsNullOrWhiteSpace(videoUrl))
                {
                    ModelState.AddModelError(nameof(LessonBlock.EmbedURL), "Please enter a valid video URL.");
                    return View(block);
                }

                block.EmbedURL = ExtractYouTubeId(videoUrl) ?? videoUrl.Trim();
                break;
        }

        await db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Content block updated successfully.";

        return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
    }

}

