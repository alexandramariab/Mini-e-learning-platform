using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Models;

namespace MiniELearning.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Category> Categories { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<LessonBlock> LessonBlocks {  get; set; }
        public DbSet<Enrollment> Enrollments { get; set; } // D1-16
        public DbSet<Wishlist> Wishlists { get; set; } // D1-20
        public DbSet<Review> Reviews { get; set; } // D2-23
        public DbSet<InstructorRequest> InstructorRequests { get; set; } // D1-23
        public DbSet<FaqItem> FaqItems { get; set; } // D2-29

        public DbSet<LessonCompletion> LessonCompletions => Set<LessonCompletion>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); 
            modelBuilder.Entity<Enrollment>()
                .HasKey(e => new { e.UserId, e.CourseId });
            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.User)
                .WithMany(u => u.Enrollments)
                .HasForeignKey(e => e.UserId);

            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId);
            // D1-20: composite primary key = unique index (student, course)
            modelBuilder.Entity<Wishlist>()
                .HasKey(w => new { w.UserId, w.CourseId });

            modelBuilder.Entity<Wishlist>()
                .HasOne(w => w.User)
                .WithMany(u => u.Wishlists)
                .HasForeignKey(w => w.UserId);

            modelBuilder.Entity<Wishlist>()
                .HasOne(w => w.Course)
                .WithMany(c => c.Wishlists)
                .HasForeignKey(w => w.CourseId);

            // D2-23
            modelBuilder.Entity<Review>() //unique (CourseId, UserId) for Reviews
                .HasIndex(r => new { r.CourseId, r.UserId })
                .IsUnique();

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Course)
                .WithMany(c => c.Reviews) //colectia de Reviews e pusa si pe Course
                .HasForeignKey(r => r.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // D1-23: one user can send many requests
            modelBuilder.Entity<InstructorRequest>()
                .HasOne(r => r.User)
                .WithMany(u => u.InstructorRequests)
                .HasForeignKey(r => r.UserId);

            // D1-23: only one Pending (0) request for each user
            modelBuilder.Entity<InstructorRequest>()
                .HasIndex(r => r.UserId)
                .IsUnique()
                .HasFilter("[Status] = 0");

            // D2-29: FAQ per course
            modelBuilder.Entity<FaqItem>()
                .HasOne(f => f.Course)
                .WithMany(c => c.FaqItems)
                .HasForeignKey(f => f.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<FaqItem>()
                .HasIndex(f => new { f.CourseId, f.SortOrder });

            modelBuilder.Entity<LessonCompletion>()
                .HasIndex(lc => new { lc.UserId, lc.LessonId })
                .IsUnique();

        }
    }
}
