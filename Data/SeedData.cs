using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniELearning.Models;

namespace MiniELearning.Data;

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

    //placeholder pentru imagini(momentan)
    private const string DefaultImage = "/images/espresso.jpg";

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
        var databases = new Category { Name = "Databases" };

        var csharpCourse = new Course
        {
            Title = "C# for Beginners",
            Description = "Learn the basics of C#: variables, conditions, loops, collections, and your first classes, step by step.",
            ImagePath = DefaultImage,//"/images/courses/csharp-course.jpg",
            MaxEnrollments = 30,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = programming,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
    {
        NewLesson(1, "Variables and data types",
            NewBlock(LessonBlockType.Text,
                "<p>A variable stores a value that the program can use and change. In C# every variable has a type, for example <strong>int</strong> for whole numbers, <strong>double</strong> for decimals, and <strong>string</strong> for text.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage, //"/images/lessons/csharp-types.png",
                textContent: "<p>Overview of common C# value and reference types.</p>")),

        NewLesson(2, "Conditions and loops",
            NewBlock(LessonBlockType.Text,
                "<p>With <strong>if / else</strong> and <strong>switch</strong> the program branches based on conditions, while <strong>for</strong>, <strong>foreach</strong>, and <strong>while</strong> repeat steps cleanly.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=Z5JS36NlJiU",
                textContent: "<p>Guided walkthrough on C# fundamentals and control flow.</p>")),

        NewLesson(3, "Lists, arrays, and LINQ basics",
            NewBlock(LessonBlockType.Text,
                "<p>Arrays have a fixed size, whereas <strong>List&lt;T&gt;</strong> grows dynamically. LINQ methods like <strong>Where</strong> and <strong>Select</strong> make querying collections readable.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/csharp-collections.png",
                textContent: "<p>Comparing fixed arrays and dynamic List&lt;T&gt; collections in memory.</p>")),

        NewLesson(4, "Methods, parameters, and return values",
            NewBlock(LessonBlockType.Text,
                "<p>Methods break complex logic into small, reusable units. Use clear names, explicit return types, and guard clauses for invalid inputs.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=fcvribZN6nc",
                textContent: "<p>Quick refresher on writing clean methods and core C# syntax.</p>")),

        NewLesson(5, "Your first class and encapsulation",
            NewBlock(LessonBlockType.Text,
                "<p>A class groups state (properties) and behavior (methods). Encapsulation protects internal invariants by exposing clean public members.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage, //"/images/lessons/csharp-oop.png",
                textContent: "<p>Class blueprint versus concrete object instances.</p>"))
    }
        };

        var dotnetWebCourse = new Course
        {
            Title = "ASP.NET Core & Web Basics",
            Description = "Understand HTTP requests, routing, controllers, Razor views, and clean separation of concerns in web apps.",
            ImagePath = DefaultImage, //"/images/courses/dotnet-web-course.jpg",
            MaxEnrollments = 25,
            Level = Level.Intermediate,
            Status = Status.Approved,
            Category = programming,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
    {
        NewLesson(1, "How HTTP and web requests work",
            NewBlock(LessonBlockType.Text,
                "<p>Browsers send HTTP requests (GET, POST) with headers and optional bodies, and servers respond with status codes (200, 400, 404, 500) and payloads.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage, //"/images/lessons/http-cycle.png",
                textContent: "<p>Request-response lifecycle between client and server.</p>")),

        NewLesson(2, "Routing and controller actions",
            NewBlock(LessonBlockType.Text,
                "<p>Routing maps incoming URLs to controller actions and binds route, query, or form parameters strongly typed into C# arguments.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=l-VPhEJH1hs",
                textContent: "<p>Broader web development context connecting frontend and backend concepts.</p>")),

        NewLesson(3, "Razor views, layouts, and partials",
            NewBlock(LessonBlockType.Text,
                "<p>Shared layouts keep navigation consistent across pages, while partial views and view components encapsulate reusable UI pieces.</p>"),
            NewBlock(LessonBlockType.Text,
                "<p>Keep HTML rendering focused in views and move business logic into services or view models.</p>")),

        NewLesson(4, "Model validation and PRG pattern",
            NewBlock(LessonBlockType.Text,
                "<p>Validate user input on the server and use Post-Redirect-Get so refreshing after a form submission does not duplicate actions.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage, //"/images/lessons/prg-flow.png",
                textContent: "<p>Post-Redirect-Get flow preventing duplicate form submissions.</p>")),

        NewLesson(5, "Error handling and clean architecture",
            NewBlock(LessonBlockType.Text,
                "<p>Handle missing or unauthorized resources explicitly and keep controllers thin by delegating queries and rules to dedicated services.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=Z5JS36NlJiU",
                textContent: "<p>Additional C# reference for structuring clean application logic.</p>"))
    }
        };

        var designCourse = new Course
        {
            Title = "UI Design Fundamentals",
            Description = "Discover the basic rules of a clear interface: layout, colors, typography, hierarchy, and spacing.",
            ImagePath = DefaultImage, //"/images/courses/ui-course.jpg",
            MaxEnrollments = 25,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = design,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
    {
        NewLesson(1, "Layout and alignment",
            NewBlock(LessonBlockType.Text,
                "<p>A good layout guides the eye. Align the elements on a grid and keep related things close together.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage, //"/images/lessons/ui-layout.png",
                textContent: "<p>Grid alignment and grouping related UI elements.</p>")),

        NewLesson(2, "Colors and contrast",
            NewBlock(LessonBlockType.Text,
                "<p>Use a small palette and enough contrast between text and background, so everyone can read the page easily.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=vD3B6guUI0o",
                textContent: "<p>Core UI design principles including contrast, spacing, and visual balance.</p>")),

        NewLesson(3, "Typography and spacing",
            NewBlock(LessonBlockType.Text,
                "<p>Choose one or two fonts, clear sizes for titles and text, and enough white space between sections.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/ui-typography.png",
                textContent: "<p>Type scale, line height, and comfortable spacing.</p>")),

        NewLesson(4, "Visual hierarchy and calls to action",
            NewBlock(LessonBlockType.Text,
                "<p>Establish clear primary vs. secondary actions so users immediately see the next step without competing visual noise.</p>"),
            NewBlock(LessonBlockType.Text,
                "<p>Use weight, size, and subtle borders rather than heavy shadows everywhere.</p>")),

        NewLesson(5, "Responsive states and accessibility",
            NewBlock(LessonBlockType.Text,
                "<p>Design for mobile and desktop viewports, keep interactive targets easy to tap, and ensure keyboard focus states remain visible.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/ui-responsive.png",
                textContent: "<p>Adapting cards and navigation across desktop and mobile screens.</p>"))
    }
        };

        var uxResearchCourse = new Course
        {
            Title = "UX Flows & Usability Basics",
            Description = "Structure user journeys, wireframes, navigation clarity, and practical usability checks for everyday products.",
            ImagePath = DefaultImage, //"/images/courses/ux-course.jpg",
            MaxEnrollments = 20,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = design,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
    {
        NewLesson(1, "Mapping user goals and flows",
            NewBlock(LessonBlockType.Text,
                "<p>Start every screen from a concrete user goal—such as finding a lesson or submitting a form—and remove unnecessary friction.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/ux-user-flow.png",
                textContent: "<p>Step-by-step user flow from entry point to completion.</p>")),

        NewLesson(2, "Low-fidelity wireframes before styling",
            NewBlock(LessonBlockType.Text,
                "<p>Sketch structure and content priority in grayscale wireframes first so you test layout logic before picking colors or polish.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=vD3B6guUI0o",
                textContent: "<p>Foundational visual rules that support clear structure.</p>")),

        NewLesson(3, "Navigation labels and discoverability",
            NewBlock(LessonBlockType.Text,
                "<p>Use clear, predictable labels in menus and buttons so users never have to guess where an action leads.</p>"),
            NewBlock(LessonBlockType.Text,
                "<p>Keep top-level navigation focused and avoid crowded dropdowns or ambiguous icons.</p>")),

        NewLesson(4, "Feedback, empty states, and error messages",
            NewBlock(LessonBlockType.Text,
                "<p>Confirm completed actions clearly, explain what went wrong in plain language, and guide users on how to fix errors.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/ux-feedback.png",
                textContent: "<p>Clear confirmation, empty, and error state patterns.</p>")),

        NewLesson(5, "Running quick usability tests",
            NewBlock(LessonBlockType.Text,
                "<p>Watch someone complete realistic tasks without hints; where people hesitate or backtrack usually reveals the biggest UX win.</p>"),
            NewBlock(LessonBlockType.Text,
                "<p>Prioritize fixes that unblock core tasks over minor cosmetic tweaks.</p>"))
    }
        };

        var marketingCourse = new Course
        {
            Title = "Digital Marketing & SEO Foundations",
            Description = "Learn how search visibility, content structure, landing pages, and basic campaign metrics fit together.",
            ImagePath = DefaultImage,//"/images/courses/marketing-course.jpg",
            MaxEnrollments = 35,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = marketing,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
    {
        NewLesson(1, "How search engines discover and rank pages",
            NewBlock(LessonBlockType.Text,
                "<p>Search engines crawl accessible pages, index their content, and rank results based on relevance, clarity, and authority.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=56ZRyX9ltyY",
                textContent: "<p>Overview of digital marketing channels and SEO fundamentals.</p>")),

        NewLesson(2, "Search intent and topic planning",
            NewBlock(LessonBlockType.Text,
                "<p>Match each page to what a reader actually wants—quick definitions, step-by-step guides, or comparisons—instead of stuffing keywords.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/seo-intent.png",
                textContent: "<p>Aligning content format with user search intent.</p>")),

        NewLesson(3, "On-page structure, headings, and internal links",
            NewBlock(LessonBlockType.Text,
                "<p>Use descriptive titles and headings, concise paragraphs, and contextual internal links so users and crawlers navigate related topics.</p>"),
            NewBlock(LessonBlockType.Text,
                "<p>Avoid duplicate or thin pages that compete for the exact same query.</p>")),

        NewLesson(4, "Landing pages and clear value propositions",
            NewBlock(LessonBlockType.Text,
                "<p>A focused landing page states who the offer is for, what outcome to expect, and what action to take next without distractions.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/landing-structure.png",
                textContent: "<p>Key sections of a clear, high-clarity landing page.</p>")),

        NewLesson(5, "Tracking conversions and iterating",
            NewBlock(LessonBlockType.Text,
                "<p>Track meaningful actions—such as signups, enrollments, or inquiries—rather than vanity views alone, and test one change at a time.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=yW07l9MBPVw",
                textContent: "<p>Introduction to structuring digital marketing lessons and campaigns.</p>"))
    }
        };

        var sqlCourse = new Course
        {
            Title = "Relational Databases & SQL Basics",
            Description = "Design normalized tables, write clean SELECT/JOIN queries, and understand indexes and transactions.",
            ImagePath = DefaultImage,//"/images/courses/sql-course.jpg",
            MaxEnrollments = 30,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = databases,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
    {
        NewLesson(1, "Tables, primary keys, and relationships",
            NewBlock(LessonBlockType.Text,
                "<p>Relational databases organize data into tables connected by primary and foreign keys—such as courses having many lessons.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/sql-erd.png",
                textContent: "<p>Entity-relationship diagram for courses, lessons, and blocks.</p>")),

        NewLesson(2, "Filtering, sorting, and aggregations with SQL",
            NewBlock(LessonBlockType.Text,
                "<p>Use <strong>SELECT</strong>, <strong>WHERE</strong>, <strong>ORDER BY</strong>, and <strong>GROUP BY</strong> with aggregates like <strong>COUNT</strong> to summarize records.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=p3qvj9hO_Bo",
                textContent: "<p>Practical SQL crash course covering queries, joins, and filtering.</p>")),

        NewLesson(3, "JOINs and combining related data",
            NewBlock(LessonBlockType.Text,
                "<p><strong>INNER JOIN</strong> returns matching rows across tables, while <strong>LEFT JOIN</strong> keeps rows from the left table even when no match exists.</p>"),
            NewBlock(LessonBlockType.Image,
                imagePath: DefaultImage,//"/images/lessons/sql-joins.png",
                textContent: "<p>Visual comparison of INNER JOIN and LEFT JOIN behavior.</p>")),

        NewLesson(4, "Indexes and query performance",
            NewBlock(LessonBlockType.Text,
                "<p>Indexes speed up lookups and joins on frequently filtered or ordered columns, while adding write overhead on inserts and updates.</p>"),
            NewBlock(LessonBlockType.Text,
                "<p>Always inspect actual query plans and avoid selecting unnecessary columns in hot paths.</p>")),

        NewLesson(5, "Transactions and data integrity",
            NewBlock(LessonBlockType.Text,
                "<p>Transactions group operations so either all succeed or none are committed, protecting consistency alongside foreign keys and constraints.</p>"),
            NewBlock(LessonBlockType.Video,
                videoUrl: "https://www.youtube.com/watch?v=l-VPhEJH1hs",
                textContent: "<p>Additional backend and database context for full-stack applications.</p>"))
    }
        };

        db.Categories.AddRange(programming, design, marketing, databases);
        db.Courses.AddRange(
            csharpCourse,
            dotnetWebCourse,
            designCourse,
            uxResearchCourse,
            marketingCourse,
            sqlCourse);

        await db.SaveChangesAsync();
    }

    // Creates a lesson with ordered blocks
    private static Lesson NewLesson(int ordNum, string title, params LessonBlock[] blocks)
    {
        var orderedBlocks = new List<LessonBlock>();
        for (var i = 0; i < blocks.Length; i++)
        {
            blocks[i].Order = i + 1;
            orderedBlocks.Add(blocks[i]);
        }

        return new Lesson
        {
            OrdNum = ordNum,
            Title = title,
            Blocks = orderedBlocks
        };
    }

    // Creates a lesson block based on LessonBlockType
    private static LessonBlock NewBlock(
        LessonBlockType type,
        string? textContent = null,
        string? imagePath = null,
        string? videoUrl = null)
    {
        switch (type)
        {
            case LessonBlockType.Text:
                return new LessonBlock
                {
                    Type = LessonBlockType.Text,
                    TextContent = textContent
                };

            case LessonBlockType.Image:
                return new LessonBlock
                {
                    Type = LessonBlockType.Image,
                    MediaPath = imagePath,
                    TextContent = textContent
                };

            case LessonBlockType.Video:
                return new LessonBlock
                {
                    Type = LessonBlockType.Video,
                    EmbedURL = videoUrl,
                    TextContent = textContent
                };

            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, $"Unsupported lesson block type: {type}");
        }
    }
}