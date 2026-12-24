using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MiniELearning.Models
{
    // D1-11
    public class ApplicationUser : IdentityUser
    {
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        //un user posteaza mai multe cursuri
        public virtual ICollection<Course> Courses { get; set; } = new List<Course>();
        // D1-16: a student can enroll in many courses
        public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    }
}