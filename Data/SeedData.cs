using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Models;

namespace MiniELearning.Data
{
    // D1-10
    public static class SeedData
    {
        // D1-11: fixed Ids
        private const string AdminRoleId = "3f1c2a9e-6b7d-4e21-9c84-0a5d7e3b1f10";
        private const string InstructorRoleId = "3f1c2a9e-6b7d-4e21-9c84-0a5d7e3b1f11";
        private const string StudentRoleId = "3f1c2a9e-6b7d-4e21-9c84-0a5d7e3b1f12";

        private const string AdminUserId = "7a8d4c21-5e3f-4b9a-8d16-2c7e9f0a4b20";
        public const string InstructorUserId = "7a8d4c21-5e3f-4b9a-8d16-2c7e9f0a4b21";
        private const string StudentUserId = "7a8d4c21-5e3f-4b9a-8d16-2c7e9f0a4b22";

        // rolurile+ un cont pt fiecare rol
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using (var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>()))
            {
               
                if (context.Roles.Any())
                {
                    return;
                }

                // creare roluri
                context.Roles.AddRange(
                    new IdentityRole { Id = AdminRoleId, Name = "Admin", NormalizedName = "Admin".ToUpper() },
                    new IdentityRole { Id = InstructorRoleId, Name = "Instructor", NormalizedName = "Instructor".ToUpper() },
                    new IdentityRole { Id = StudentRoleId, Name = "Student", NormalizedName = "Student".ToUpper() }
                );

                // parolele ca hash
                var hasher = new PasswordHasher<ApplicationUser>();

                // un cont for each role
                context.Users.AddRange(
                    new ApplicationUser
                    {
                        Id = AdminUserId,
                        FirstName = "Admin",
                        LastName = "MiniELearning",
                        UserName = "admin@minielearning.com",
                        NormalizedUserName = "ADMIN@MINIELEARNING.COM",
                        Email = "admin@minielearning.com",
                        NormalizedEmail = "ADMIN@MINIELEARNING.COM",
                        EmailConfirmed = true,
                        LockoutEnabled = true, // D1-13
                        SecurityStamp = Guid.NewGuid().ToString(),
                        PasswordHash = hasher.HashPassword(null!, "Admin1!")
                    },
                    new ApplicationUser
                    {
                        Id = InstructorUserId,
                        FirstName = "Ana",
                        LastName = "Popescu",
                        UserName = "instructor@minielearning.com",
                        NormalizedUserName = "INSTRUCTOR@MINIELEARNING.COM",
                        Email = "instructor@minielearning.com",
                        NormalizedEmail = "INSTRUCTOR@MINIELEARNING.COM",
                        EmailConfirmed = true,
                        LockoutEnabled = true, // D1-13
                        SecurityStamp = Guid.NewGuid().ToString(),
                        PasswordHash = hasher.HashPassword(null!, "Instructor1!")
                    },
                    new ApplicationUser
                    {
                        Id = StudentUserId,
                        FirstName = "Mihai",
                        LastName = "Ionescu",
                        UserName = "student@minielearning.com",
                        NormalizedUserName = "STUDENT@MINIELEARNING.COM",
                        Email = "student@minielearning.com",
                        NormalizedEmail = "STUDENT@MINIELEARNING.COM",
                        EmailConfirmed = true,
                        LockoutEnabled = true, // D1-13
                        SecurityStamp = Guid.NewGuid().ToString(),
                        PasswordHash = hasher.HashPassword(null!, "Student1!")
                    }
                );

                
                context.UserRoles.AddRange(
                    new IdentityUserRole<string> { RoleId = AdminRoleId, UserId = AdminUserId },
                    new IdentityUserRole<string> { RoleId = InstructorRoleId, UserId = InstructorUserId },
                    new IdentityUserRole<string> { RoleId = StudentRoleId, UserId = StudentUserId }
                );

                context.SaveChanges();
            }
        }

        public static async Task InitializeAsync(ApplicationDbContext db)
        {
            if (await db.Categories.AnyAsync())
            {
                return;
            }

            var programming = new Category { Name = "Programming" };
            var design = new Category { Name = "Design" };
            var marketing = new Category { Name = "Marketing" };

            var csharpCourse = new Course
            {
                Title = "C# for Beginners",
                Description = "Learn the basics of C#: variables, conditions, loops and your first classes, step by step.",
                ImagePath = "/images/espresso.jpg",
                MaxEnrollments = 30,
                Level = Level.Beginner,
                Status = Status.Approved,
                Category = programming,
                UserId = InstructorUserId,
                Lessons = new List<Lesson>
                {
                    NewLesson(1, "Variables and data types",
                        "<p>A variable stores a value that the program can use and change. In C# every variable has a type, for example <strong>int</strong> for whole numbers and <strong>string</strong> for text.</p>"),
                    NewLesson(2, "Conditions and loops",
                        "<p>With <strong>if</strong> the program chooses what to do, and with <strong>for</strong> and <strong>while</strong> it repeats the same steps many times.</p>"),
                    NewLesson(3, "Your first class",
                        "<p>A class groups data and the methods that work with that data. An object is one concrete copy of a class.</p>")
                }
            };

            var designCourse = new Course
            {
                Title = "UI Design Fundamentals",
                Description = "Discover the basic rules of a clear interface: layout, colors, typography and spacing.",
                ImagePath = "/images/espresso.jpg",
                MaxEnrollments = 25,
                Level = Level.Beginner,
                Status = Status.Approved,
                Category = design,
                UserId = InstructorUserId,
                Lessons = new List<Lesson>
                {
                    NewLesson(1, "Layout and alignment",
                        "<p>A good layout guides the eye. Align the elements on a grid and keep related things close together.</p>"),
                    NewLesson(2, "Colors and contrast",
                        "<p>Use a small palette and enough contrast between text and background, so everyone can read the page easily.</p>"),
                    NewLesson(3, "Typography and spacing",
                        "<p>Choose one or two fonts, clear sizes for titles and text, and enough white space between sections.</p>")
                }
            };

            db.Categories.AddRange(programming, design, marketing);
            db.Courses.AddRange(csharpCourse, designCourse);

            await db.SaveChangesAsync();
        }

        // Creates a lesson with one text block
        private static Lesson NewLesson(int ordNum, string title, string text)
        {
            return new Lesson
            {
                OrdNum = ordNum,
                Title = title,
                Blocks = new List<LessonBlock>
                {
                    new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = text }
                }
            };
        }
    }
}