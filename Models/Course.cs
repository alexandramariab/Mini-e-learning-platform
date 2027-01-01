using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniELearning.Models
{
    public enum Level {Beginner, Intermediate, Advanced}

    public enum Status { Pending, Approved, Rejected }
    public class Course
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "The 'Title' field is Required.")]
        [StringLength(100, ErrorMessage = "The 'Title' field cannot exceed 100 characters.")]
        [MinLength(4, ErrorMessage ="The 'Title' field must be at least 5 characters long. Please avoid using acronyms.")]
        public string Title { get; set; } = string.Empty;


        [Required(ErrorMessage = "The 'Description' field is Required.")]
        [MinLength(30, ErrorMessage = "Please write at least 30 characters to help students understand what they will learn.")]
        public string Description { get; set; } = string.Empty;


        public string? ImagePath {  get; set; } = string.Empty;
        public const string DefaultImagePath = "/images/espresso.jpg"; //calea catre imaginea default


        [Display(Name = "Maximum Enrollments")]
        [Required(ErrorMessage = "Please enter the maximum number of students.")]
        [Range(1,1000, ErrorMessage = "Please enter a number between 1 and 1,000.")]
        public int? MaxEnrollments { get; set; }



        [NotMapped] //nu vrem sa stocam informatia asta in tabel
        public int CurrentEnrollments => Enrollments.Count; // D1-16: needs Include(c => c.Enrollments)

         // D1-18: how many places are left, never below 0
        [NotMapped]
        public int AvailableSeats => Math.Max(0, (MaxEnrollments ?? 0) - CurrentEnrollments);


        // D1-18: concurrency token, SQL Server changes it at every UPDATE of the course
        [Timestamp]
        public byte[]? RowVersion { get; set; }


        [Required(ErrorMessage = "Please select the level of the course.")]
        public Level? Level { get; set; }


        public Status Status { get; set; } = Status.Pending;


        public string? AdminFeedback { get; set; } = string.Empty;


        [NotMapped]
        public decimal AvgRating { get; set; }

        //cheia straina
        [Required(ErrorMessage = "Please select the category of the course.")]
        public int? CategoryId {  get; set; }

        //prop de navigare
        public virtual Category? Category { get; set; } = null!;

        //pt dropdown din forms
        [NotMapped]
        public IEnumerable<SelectListItem> CategoryList { get; set; } = Enumerable.Empty<SelectListItem>();

        // D1-11 the owner of the course 
        public string? UserId { get; set; }

        // un curs apartine unui user
        //prop de navigatie
        public virtual ApplicationUser? User { get; set; }

        //lista de lectii corespunzatoare
        public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();

        // D1-16: the students enrolled in this course
        public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        // D1-20: the students who saved this course in their wishlist
        public virtual ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();

        //D2-23
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

        //D2-29
        public ICollection<FaqItem> FaqItems { get; set; } = new List<FaqItem>();
    }
}
