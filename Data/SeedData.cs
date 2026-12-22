using Microsoft.EntityFrameworkCore;
using MiniELearning.Models;

namespace MiniELearning.Data
{
    // D1-10
    public static class SeedData
    {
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