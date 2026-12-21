using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniELearning.Models
{
    public enum LessonBlockType
    {
        Text = 0,
        Image = 1,
        Video = 2
    }

    public class Lesson
    {
        [Key]
        public int Id { get; set;  }

        [Required(ErrorMessage = "The 'Title' field is Required.")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "The 'Title' field must be at least 5 characters long. Please avoid using acronyms.")]
        public string Title { get; set; } = string.Empty;


        [Required(ErrorMessage ="Please add the order number of the lesson.")]
        [Range(1, int.MaxValue, ErrorMessage ="Order number must be at least 1.")]
        public int OrdNum { get; set; }


        [Required]
        public int? CourseId { get; set; }


        //navigare
        public virtual Course? Course { get; set; } = null!;


        //pt content
        public virtual ICollection<LessonBlock> Blocks { get; set; } = new List<LessonBlock>();

    }

    public class LessonBlock
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int LessonId { get; set; }
        public virtual Lesson? Lesson { get; set; } = null!;


        [Range(1, int.MaxValue, ErrorMessage = "Order number must be at least 1.")]
        public int Order {  get; set; } //pozitia blocului in lectie 

        [Required]
        public LessonBlockType Type{  get; set; } //tipul de bloc

        [StringLength(5000, ErrorMessage = "This section is a bit too long (maximum 5000 characters). Try splitting the text into two smaller blocks to continue.")]
        public string? TextContent {  get; set; }//text simplu sau html

        public string? MediaPath {  get; set; } //imagine sau video uploadat direct in app

        public string? EmbedURL {  get; set; } //video de tip embed (yt)
    }
}
