using System.ComponentModel.DataAnnotations;

namespace MiniELearning.Models
{
    // D1-23: a student asks to become an instructor
    public class InstructorRequest
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Please write a message.")]
        [StringLength(1000, MinimumLength = 20, ErrorMessage = "The message must have between 20 and 1000 characters.")]
        public string Message { get; set; } = string.Empty;

        public DateTime RequestDate { get; set; }

        public Status Status { get; set; } = Status.Pending;

        public string UserId { get; set; } = string.Empty;
        public virtual ApplicationUser? User { get; set; }
    }
}