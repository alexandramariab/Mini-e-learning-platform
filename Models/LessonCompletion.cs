using System.ComponentModel.DataAnnotations;

namespace MiniELearning.Models;

public class LessonCompletion
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;

    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}