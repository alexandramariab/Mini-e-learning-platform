using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;
using MiniELearning.Models;
using MiniELearning.Services;
using System.Net;
using System.Text.RegularExpressions;

namespace MiniELearning.Controllers;

// Primește un LessonId și gestionează adăugarea, editarea, ordonarea și ștergerea blocurilor
[Authorize] // D1-14: visitors are sent to Login
public class LessonBlocksController : Controller
{
    private const long MaxVideoBytes = 100L * 1024 * 1024;
    private readonly ApplicationDbContext db;
    private readonly IWebHostEnvironment _env;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ICourseAccessService _courseAccess;

    public LessonBlocksController(
        ApplicationDbContext context,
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
    [Authorize(Roles = "Admin,Instructor")]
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
        LessonBlockType? blockType,
        string? textContent,
        IFormFile? imageFile,
        IFormFile? videoFile,
        string? videoUrl)
    {
        ModelState.Remove(nameof(LessonBlock.Lesson));

        var lesson = await db.Lessons
            .Include(l => l.Blocks)
            .FirstOrDefaultAsync(l => l.Id == lessonId);

        if (lesson == null)
        {
            return NotFound();
        }

        var canManage = await _courseAccess.CanManageLessonAsync(lessonId, User);
        if (!canManage)
        {
            return Forbid();
        }

        var resolvedType = blockType ?? LessonBlockType.Text;

        var block = new LessonBlock
        {
            LessonId = lessonId,
            Type = resolvedType,
            TextContent = textContent
        };

        switch (resolvedType)
        {
            case LessonBlockType.Text:
                if (string.IsNullOrWhiteSpace(textContent) || textContent.Trim() == "<p><br></p>")
                {
                    ModelState.AddModelError(nameof(LessonBlock.TextContent), "Please enter text in the editor before submitting.");
                    return View(block);
                }

                if (textContent.Length > 5000)
                {
                    ModelState.AddModelError(nameof(LessonBlock.TextContent), "Text content is too long, please consider splitting into multiple paragraphs.");
                    return View(block);
                }

                block.TextContent = textContent.Trim();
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
                if (videoFile != null && videoFile.Length > 0)
                {
                    var videoError = ValidateVideoFile(videoFile);
                    if (videoError != null)
                    {
                        ModelState.AddModelError(nameof(LessonBlock.MediaPath), videoError);
                        return View(block);
                    }

                    block.MediaPath = await SaveVideoAsync(videoFile);
                    block.EmbedURL = null;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(videoUrl))
                    {
                        ModelState.AddModelError(nameof(LessonBlock.EmbedURL), "Please select a video file (.mp4, .webm) or enter a valid YouTube URL.");
                        return View(block);
                    }

                    var youtubeId = ExtractYouTubeId(videoUrl);
                    if (string.IsNullOrWhiteSpace(youtubeId))
                    {
                        ModelState.AddModelError(nameof(LessonBlock.EmbedURL), "Please enter a valid YouTube URL.");
                        return View(block);
                    }

                    block.EmbedURL = youtubeId;
                    block.MediaPath = null;
                }
                break;

            default:
                ModelState.AddModelError(nameof(LessonBlock.Type), "Unsupported block type.");
                return View(block);
        }

        block.Order = (lesson.Blocks?.Any() == true) ? lesson.Blocks.Max(b => b.Order) + 1 : 1;

        db.LessonBlocks.Add(block);
        await db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Block added successfully.";

        return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Instructor")]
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
                DeletePhysicalImageIfExists(block.MediaPath);
                break;

            case LessonBlockType.Text:
            case LessonBlockType.Video:
                DeletePhysicalImageIfExists(block.MediaPath);
                break;
            default:
                break;
        }

        db.LessonBlocks.Remove(block);
        await db.SaveChangesAsync();

        return RedirectToAction("Show", "Lessons", new { id = lessonId });
    }

    private void DeleteLocalImageIfSafe(string? mediaPath)
    {
        const string defaultImagePath = "/images/espresso.jpg";
        if (string.IsNullOrWhiteSpace(mediaPath) || string.IsNullOrWhiteSpace(_env.WebRootPath)) return;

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

    private static string? ValidateVideoFile(IFormFile video, long maxBytes = MaxVideoBytes)
    {
        var allowedExtensions = new[] { ".mp4", ".webm" };
        var fileExtension = Path.GetExtension(video.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(fileExtension))
        {
            return "The file should be a video (.mp4 or .webm).";
        }

        if (video.Length > maxBytes)
        {
            var maxMb = maxBytes / (1024 * 1024);
            return $"The video file cannot exceed {maxMb} MB.";
        }

        return null;
    }

    private async Task<string> SaveVideoAsync(IFormFile video)
    {
        var folderPath = Path.Combine(_env.WebRootPath, "videos");
        Directory.CreateDirectory(folderPath);

        var fileExtension = Path.GetExtension(video.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{fileExtension}";
        var storagePath = Path.Combine(folderPath, fileName);

        await using var fileStream = new FileStream(storagePath, FileMode.Create);
        await video.CopyToAsync(fileStream);

        return $"/videos/{fileName}";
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
    [Authorize(Roles = "Admin,Instructor")]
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
    [Authorize(Roles = "Admin,Instructor")]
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
    [Authorize(Roles = "Admin,Instructor")]
    public async Task<IActionResult> EditBlock(int id)
    {
        var block = await db.LessonBlocks.FirstOrDefaultAsync(b => b.Id == id);
        if (block == null)
        {
            return NotFound();
        }

        var canManage = await _courseAccess.CanManageBlockAsync(id, User);
        if (!canManage)
        {
            return Forbid();
        }

        if (block.Type == LessonBlockType.Text && !string.IsNullOrWhiteSpace(block.TextContent))
        {
            block.TextContent = StripHtmlTags(block.TextContent);
        }
        else if (block.Type == LessonBlockType.Video && !string.IsNullOrWhiteSpace(block.EmbedURL))
        {
            ViewBag.InitialVideoUrl = $"https://www.youtube.com/watch?v={block.EmbedURL}";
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
    [Authorize(Roles = "Admin,Instructor")]
    public async Task<IActionResult> EditBlock(int id,
                                            LessonBlock input,
                                            IFormFile? imageFile,
                                            IFormFile? videoFile,
                                            string? videoUrl)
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

        var canManage = await _courseAccess.CanManageBlockAsync(id, User);
        if (!canManage)
        {
            return Forbid();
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

                string oldText = block.TextContent?.Trim() ?? string.Empty;
                string newText = input.TextContent.Trim();

                if (string.Equals(oldText, newText, StringComparison.Ordinal))
                {
                    return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
                }

                block.TextContent = newText;
                break;

            case LessonBlockType.Image:
                if (imageFile == null || imageFile.Length == 0)
                {
                    return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
                }

                var imageError = ValidateImageFile(imageFile);
                if (imageError != null)
                {
                    ModelState.AddModelError(nameof(LessonBlock.MediaPath), imageError);
                    return View(block);
                }

                string? oldImagePath = block.MediaPath;
                block.MediaPath = await SaveImageAsync(imageFile);

                if (!string.IsNullOrWhiteSpace(oldImagePath) && oldImagePath != block.MediaPath)
                {
                    DeletePhysicalImageIfExists(oldImagePath);
                }
                break;

            case LessonBlockType.Video:
                bool hasVideoFile = videoFile != null && videoFile.Length > 0;
                bool hasVideoUrl = !string.IsNullOrWhiteSpace(videoUrl);

                if (!hasVideoFile && !hasVideoUrl)
                {
                    if (string.IsNullOrWhiteSpace(block.MediaPath) && string.IsNullOrWhiteSpace(block.EmbedURL))
                    {
                        ModelState.AddModelError(nameof(LessonBlock.EmbedURL), "Please select a video file (.mp4, .webm) or enter a valid YouTube URL.");
                        return View(block);
                    }

                    return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
                }

                if (hasVideoFile)
                {
                    var videoError = ValidateVideoFile(videoFile!);
                    if (videoError != null)
                    {
                        ModelState.AddModelError(nameof(LessonBlock.MediaPath), videoError);
                        return View(block);
                    }

                    string? oldMediaPath = block.MediaPath;
                    block.MediaPath = await SaveVideoAsync(videoFile!);
                    block.EmbedURL = null;

                    if (!string.IsNullOrWhiteSpace(oldMediaPath) && oldMediaPath != block.MediaPath)
                    {
                        DeletePhysicalImageIfExists(oldMediaPath);
                    }
                }
                else
                {
                    var youtubeId = ExtractYouTubeId(videoUrl!);
                    if (string.IsNullOrWhiteSpace(youtubeId))
                    {
                        ModelState.AddModelError(nameof(LessonBlock.EmbedURL), "Please enter a valid YouTube URL.");
                        return View(block);
                    }

                    if (string.IsNullOrWhiteSpace(block.MediaPath) &&
                        string.Equals(block.EmbedURL, youtubeId, StringComparison.Ordinal))
                    {
                        return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
                    }

                    string? oldMediaPath = block.MediaPath;
                    block.EmbedURL = youtubeId;
                    block.MediaPath = null;

                    if (!string.IsNullOrWhiteSpace(oldMediaPath))
                    {
                        DeletePhysicalImageIfExists(oldMediaPath);
                    }
                }
                break;
        }

        await db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Content block updated successfully.";

        return RedirectToAction("Show", "Lessons", new { id = block.LessonId });
    }

}