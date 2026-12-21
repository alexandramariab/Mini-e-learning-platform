using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using MiniELearning.Data;
using MiniELearning.Models;
namespace MiniELearning.Controllers;

//primeste un LessonId si gestioneaza ordonarea, adaugarea si stergerea blocurilor
public class LessonBlocksController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly IWebHostEnvironment _env;

    public LessonBlocksController(ApplicationDbContext context, IWebHostEnvironment env)
    {
        db = context;
        _env = env;
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBlock(int id)
    {
        var block = await db.LessonBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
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
    public async Task<IActionResult> MoveUp(int id)
    {
        var block = await db.LessonBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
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

