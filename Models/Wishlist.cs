namespace MiniELearning.Models
{
    // D1-20
    public class Wishlist
    {
        public string UserId { get; set; } = string.Empty;

        public int CourseId { get; set; }

        public DateTime AddedDate { get; set; }

        //prop de navigare
        public virtual ApplicationUser? User { get; set; }
        public virtual Course? Course { get; set; }
    }
}