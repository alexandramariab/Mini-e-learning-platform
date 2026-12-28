namespace MiniELearning.Models
{
    // D1-16: the link between a student and a course (many-to-many)
    public class Enrollment
    {
        public string UserId { get; set; } = string.Empty;

        public int CourseId { get; set; }

        public DateTime EnrollmentDate { get; set; }

        //prop de navigare
        public virtual ApplicationUser? User { get; set; }
        public virtual Course? Course { get; set; }
    }
}