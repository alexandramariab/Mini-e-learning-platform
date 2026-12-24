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
    }
}