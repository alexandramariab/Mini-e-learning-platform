using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Data;

namespace MiniELearning.Services;

public class CourseAiContextBuilder
{
    private readonly ApplicationDbContext _db;

    public CourseAiContextBuilder(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<string> BuildCourseContextAsync(int courseId)
    {
        var course = await _db.Courses
            .AsNoTracking()
            .Include(c => c.Category)
            .Include(c => c.FaqItems
                .OrderBy(f => f.SortOrder)
                .ThenBy(f => f.Id))
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Course: {course.Title}");
        if (course.Category != null)
        {
            sb.AppendLine($"Category: {course.Category.Name}");
        }
        if (!string.IsNullOrWhiteSpace(course.Description))
        {
            sb.AppendLine($"Description: {course.Description.Trim()}");
        }

        sb.AppendLine();
        sb.AppendLine("Frequently Asked Questions (FAQ):");

        if (course.FaqItems.Count == 0)
        {
            sb.AppendLine("- No FAQ items available for this course.");
        }
        else
        {
            foreach (var faq in course.FaqItems)
            {
                sb.AppendLine($"Q: {faq.Question.Trim()}");
                sb.AppendLine($"A: {faq.Answer.Trim()}");
                sb.AppendLine();
            }
        }

        return sb.ToString().Trim();
    }
}