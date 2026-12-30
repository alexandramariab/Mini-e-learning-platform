namespace MiniELearning.Models;
using System.ComponentModel.DataAnnotations;

public class Review : IValidatableObject
{
    [Key]
    public int Id {  get; set; }

    [StringLength(1000, ErrorMessage ="The review cannot exceed 1000 characters.")]
    public string? Text {  get; set; }

    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public int? Rating {  get; set; }

    public DateTime CreatedAt { get; set; } =  DateTime.Now;

    public DateTime? LastEditedAt {  get; set; } 

    //FK's
    public int CourseId { get; set; }
    public Course? Course { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Text) && !Rating.HasValue)
        {
            yield return new ValidationResult(
                "Please provide a rating (1–5), a review text, or both.",
                [nameof(Text), nameof(Rating)]);
        }
    }
}
