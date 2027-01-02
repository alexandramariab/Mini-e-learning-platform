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

        var now = DateTime.UtcNow;

        var programming = new Category { Name = "Programming" };
        var design = new Category { Name = "Design" };
        var marketing = new Category { Name = "Marketing" };
        var databases = new Category { Name = "Databases" };

        var csharpCourse = new Course
        {
            Title = "C# for Beginners",
            Description = "Learn the basics of C#: variables, conditions, loops, collections, and your first classes, step by step.",
            ImagePath = "/images/courses/csharp-course.png",
            MaxEnrollments = 30,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = programming,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
            {
                new Lesson
                {
                    OrdNum = 1,
                    Title = "Variables and data types",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>A variable is a named storage location that holds a value your program can read and update as it runs.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>C# is statically typed, meaning every variable has a known type at compile time—such as <strong>int</strong>, <strong>double</strong>, <strong>decimal</strong>, <strong>bool</strong>, and <strong>string</strong>.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Value types (like <code>int</code> and <code>bool</code>) typically hold their data directly, whereas reference types (like <code>string</code> and class instances) hold a reference to an object on the heap.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/csharp-types.png", TextContent = "<p>Overview of common C# value and reference types.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>After looking at the diagram, notice how <code>string</code> is immutable in C#: operations that appear to modify a string create a new string instance.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Use <strong>var</strong> when the assigned expression already makes the type unmistakable, such as <code>var maxRetries = 3;</code>.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Choose <strong>decimal</strong> for financial values where exact base-10 precision matters, and <strong>double</strong> for general scientific or floating-point calculations.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p><strong>Common pitfall:</strong> Integer division truncates fractional parts—<code>5 / 2</code> gives <code>2</code>, while <code>5.0 / 2</code> gives <code>2.5</code>.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Use descriptive variable names like <code>studentCount</code> or <code>isEnrolled</code> rather than single letters outside tiny loop counters.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Initialize variables with sensible defaults and keep their scope as narrow as possible so code stays easy to follow.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Declare variables for a course title, seat limit, average score, and enrollment status, then print them cleanly.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 2,
                    Title = "Conditions and loops",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Conditional statements let your program choose different paths based on boolean expressions evaluated at runtime.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Use <strong>if / else if / else</strong> for ranges and multi-step checks, and <strong>switch</strong> statements or switch expressions when matching discrete values or patterns.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Prefer early returns (guard clauses) at the start of a method to avoid deep nested <code>if</code> pyramids.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Text, TextContent = "<p>Loops repeat work without duplicating code: <strong>for</strong> works well with a numeric index, <strong>foreach</strong> iterates cleanly over sequences, and <strong>while</strong> runs while a condition remains true.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Video, EmbedURL = "Z5JS36NlJiU", TextContent = "<p>Guided walkthrough on C# fundamentals and control flow.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>In the video walkthrough, pay attention to how boundary conditions (<code>&lt;</code> vs. <code>&lt;=</code>) prevent off-by-one bugs.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Use <code>break</code> to exit a loop early when a target is found, and <code>continue</code> to skip items that do not match a filter.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Avoid modifying a collection while iterating over it with <code>foreach</code>; collect items to remove or iterate by index when needed.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Combine boolean conditions with <code>&amp;&amp;</code> (logical AND) and <code>||</code> (logical OR), using parentheses to make precedence explicit.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Always verify that <code>while</code> loops have a clear termination condition so they cannot loop infinitely.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Loop through numbers 1 to 20 and print a label for multiples of 3, multiples of 5, or both.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 3,
                    Title = "Lists, arrays, and LINQ basics",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Collections group multiple related items so you can store, search, filter, and transform them together.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>An <strong>array</strong> (<code>T[]</code>) has a fixed length set when created, making it fast and predictable when the size is known upfront.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p><strong>List&lt;T&gt;</strong> resizes dynamically as you call <code>Add</code>, <code>AddRange</code>, or <code>Remove</code>, which fits most everyday application lists.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/csharp-collections.png", TextContent = "<p>Comparing fixed arrays and dynamic List&lt;T&gt; collections in memory.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>As shown in the comparison, <code>List&lt;T&gt;</code> wraps an internal array and grows capacity automatically when needed.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p><strong>LINQ</strong> (Language Integrated Query) lets you express filtering and projection concisely using methods like <code>Where</code>, <code>Select</code>, and <code>OrderBy</code>.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Chaining LINQ steps reads almost like a specification: filter active items, order them, and project the fields you need.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p><strong>Important rule:</strong> Many LINQ methods use deferred execution—the query runs when materialized with <code>ToList()</code>, <code>Count()</code>, or a loop.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Use <code>FirstOrDefault()</code> when an item might not exist, and check for <code>null</code> before accessing properties on the result.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Keep lambda predicates short and side-effect free so queries remain easy to reason about.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Create a list of lesson titles, filter those containing a keyword, and sort them alphabetically.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 4,
                    Title = "Methods, parameters, and return values",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Methods divide larger tasks into focused, reusable building blocks with clear inputs and outputs.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Name methods after the action or result they represent—using verb phrases like <code>CalculateAverage</code> or <code>IsValidInput</code>.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Parameters define what data a method needs, while the return type specifies what it gives back (or <code>void</code> when it performs an action without returning a value).</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "fcvribZN6nc", TextContent = "<p>Quick refresher on writing clean methods and core C# syntax.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Building on the refresher, keep individual methods concise so each one does one cohesive job well.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Optional parameters with default values can simplify callers, provided defaults stay intuitive and stable.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Validate arguments early and fail fast when required inputs are missing or out of range.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Avoid excessive parameter lists; if a method takes too many arguments, consider grouping related values into a small model or record.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Reuse shared logic in helper methods instead of copy-pasting blocks across multiple places.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>XML documentation comments (<code>///</code>) can clarify non-obvious expectations on public methods.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Write a method that takes a score out of 100 and returns a pass/fail summary message.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 5,
                    Title = "Your first class and encapsulation",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Object-oriented design in C# starts with modeling real concepts as classes that combine data and behavior.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>A <strong>class</strong> acts as a blueprint, while an <strong>object</strong> is a concrete instance created with <code>new</code>.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p><strong>Properties</strong> expose state safely with <code>get</code> and <code>set</code> (or <code>init</code>) accessors instead of exposing raw mutable fields everywhere.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/csharp-oop.png", TextContent = "<p>Class blueprint versus concrete object instances.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Notice in the diagram how two instances created from the same class hold their own independent property values.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p><strong>Encapsulation</strong> means protecting internal rules and invariants so callers cannot put an object into an invalid state accidentally.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Constructors initialize required state when an object is created so instances start ready to use.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Use <code>private</code> or <code>protected</code> for internal helpers and expose only the public surface callers genuinely need.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Keep classes focused on a single responsibility rather than turning one class into a catch-all manager.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Override <code>ToString()</code> when a concise text representation helps during debugging or display.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Create a <code>CourseItem</code> class with title and completion properties, instantiate two items, and update one.</p>" }
                    }
                }
            },
            FaqItems = new List<FaqItem>
            {
                new FaqItem
                {
                    Question = "Do I need prior programming experience for C# for Beginners?",
                    Answer = "No prior programming experience is required. We start from basic variables and types and build up gradually to methods and simple classes.",
                    SortOrder = 1,
                    UpdatedAt = now.AddDays(-10)
                },
                new FaqItem
                {
                    Question = "What tools do I need installed to follow the lessons?",
                    Answer = "You can use the .NET SDK with Visual Studio, Visual Studio Code, or Rider on Windows, macOS, or Linux.",
                    SortOrder = 2,
                    UpdatedAt = now.AddDays(-7)
                },
                new FaqItem
                {
                    Question = "When should I use List<T> instead of an array?",
                    Answer = "Use List<T> when the number of items can change at runtime or when you frequently add and filter elements; use arrays for fixed-length buffers or low-level fixed collections.",
                    SortOrder = 3,
                    UpdatedAt = now.AddDays(-3)
                }
            },
            Reviews = new List<Review>
            {
                new Review
                {
                    UserId = StudentUserId,
                    Rating = 5,
                    Text = "Very clear step-by-step explanations. The examples on variables, loops, and List<T> made C# much easier to grasp.",
                    CreatedAt = now.AddDays(-5)
                }
            }
        };

        var dotnetWebCourse = new Course
        {
            Title = "ASP.NET Core & Web Basics",
            Description = "Understand HTTP requests, routing, controllers, Razor views, and clean separation of concerns in web apps.",
            ImagePath = "/images/courses/dotnet-web-course.jpg",
            MaxEnrollments = 25,
            Level = Level.Intermediate,
            Status = Status.Approved,
            Category = programming,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
            {
                new Lesson
                {
                    OrdNum = 1,
                    Title = "How HTTP and web requests work",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Web applications communicate over HTTP using a request-response model between a client (such as a browser) and a server.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Each request includes an HTTP method (<code>GET</code>, <code>POST</code>, <code>PUT</code>, <code>DELETE</code>), a target URL, headers, and an optional body.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p><code>GET</code> requests retrieve data and should not cause unexpected state changes, while <code>POST</code> requests typically submit data or trigger actions.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/http-cycle.jpeg", TextContent = "<p>Request-response lifecycle between client and server.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Following the lifecycle diagram, the server processes headers and route data, runs application logic, and returns a status code plus headers and body.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Status codes group cleanly by meaning: <code>2xx</code> for success, <code>3xx</code> for redirects, <code>4xx</code> for client/request/auth errors, and <code>5xx</code> for server errors.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>HTTP is stateless by default, so authentication and user session state are sent with each request via cookies, tokens, or headers.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Content-Type and Accept headers tell the client and server how payloads are formatted (for example HTML or JSON).</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Browser developer tools (Network tab) let you inspect status codes, headers, payloads, and timing for every request.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Understanding HTTP fundamentals makes debugging routing, forms, and API calls much faster.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Open a page in browser dev tools and inspect the request method, response status code, and response headers.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 2,
                    Title = "Routing and controller actions",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Routing matches an incoming URL path and HTTP method to a specific controller action method.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>In MVC conventions like <code>{controller=Home}/{action=Index}/{id?}</code>, segments map naturally to controllers, actions, and optional parameters.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Model binding automatically converts route values, query string parameters, and posted form fields into action method arguments.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "l-VPhEJH1hs", TextContent = "<p>Broader web development context connecting frontend and backend concepts.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Connecting to the broader web context, controllers coordinate incoming requests and return an <code>IActionResult</code> such as <code>View()</code>, <code>RedirectToAction()</code>, <code>NotFound()</code>, or <code>Forbid()</code>.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Always verify that a requested entity exists before reading or updating it, returning <code>NotFound()</code> when missing.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Enforce authorization checks consistently on actions so users cannot access or modify resources outside their permissions.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Keep action methods focused on request orchestration rather than embedding heavy database or business rules directly in controllers.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Use attribute routing or explicit route names when a URL needs a clear, unambiguous structure.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Return <code>BadRequest()</code> when route/query identifiers do not match expected values.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Trace how a URL like <code>/Courses/Show/3</code> reaches the <code>Show</code> action with <code>id = 3</code>.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 3,
                    Title = "Razor views, layouts, and partials",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Razor views combine HTML markup with C# expressions (<code>@</code>) to render dynamic pages on the server.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>A shared layout (such as <code>_Layout.cshtml</code>) provides consistent navigation, styles, and scripts across multiple pages.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p><strong>Partial views</strong> let you extract repeated UI fragments—like cards or action bars—into reusable files.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Text, TextContent = "<p>Razor automatically HTML-encodes output rendered with <code>@</code>, helping prevent cross-site scripting (XSS) from untrusted text.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Use strongly typed <code>@model</code> declarations whenever possible so you get compile-time checking and IntelliSense in views.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Reserve <code>ViewBag</code> or <code>ViewData</code> for small, view-specific flags or secondary data rather than replacing a clear model.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Keep C# logic inside views minimal—mostly simple conditionals, loops, and formatting—and prepare complex data beforehand.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Use Tag Helpers like <code>asp-controller</code>, <code>asp-action</code>, and <code>asp-route-*</code> to generate accurate links and forms without hardcoding fragile URLs.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Page-specific scripts can be placed in a <code>Scripts</code> section so they load only on the views that need them.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Consistent naming and folder organization (such as <code>Views/&lt;Controller&gt;/</code>) make views easy to locate.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Extract a repeated badge or card snippet into a partial view and pass a strongly typed model to it.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 4,
                    Title = "Model validation and PRG pattern",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Never trust client-side checks alone; always validate submitted data on the server using Data Annotations and <code>ModelState.IsValid</code>.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>When <code>ModelState.IsValid</code> is false on a <code>POST</code>, re-display the form view with the submitted model so the user sees validation messages and keeps their entered text.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Include <code>@Html.AntiForgeryToken()</code> on state-changing forms and pair it with <code>[ValidateAntiForgeryToken]</code> on <code>POST</code> actions to protect against CSRF.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/prg-flow.png", TextContent = "<p>Post-Redirect-Get flow preventing duplicate form submissions.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>As shown in the PRG diagram, a valid <code>POST</code> saves changes and returns a redirect (<code>302</code>) to a <code>GET</code> action.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Redirecting ensures that pressing Refresh in the browser reloads the destination page rather than re-submitting the form.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Use <code>TempData</code> to pass a brief confirmation or status message across that single redirect.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Keep hidden ID fields intact in edit forms and verify IDs on the server so records cannot be spoofed.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Display clear, accessible validation summaries and field messages next to each input.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Test both invalid inputs (empty required fields, overly long text) and valid submissions during development.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Submit an invalid form first to verify validation errors, then submit valid data and confirm the redirect flow.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 5,
                    Title = "Error handling and clean architecture",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Well-structured web apps handle edge cases gracefully and separate concerns so features can grow without becoming tangled.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Use <code>async</code> and <code>await</code> for asynchronous operations like database queries so threads are not blocked waiting on I/O.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Register services in the dependency injection container (such as <code>AddScoped</code>) and inject interfaces or focused services into controllers.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "Z5JS36NlJiU", TextContent = "<p>Additional C# reference for structuring clean application logic.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Just as clean C# methods stay small and focused, service classes should encapsulate clear domain or query responsibilities.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Avoid leaking raw stack traces or internal exception details to end users in production environments.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Check for null references and missing records explicitly instead of letting unexpected exceptions bubble up as unhandled errors.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Use <code>AsNoTracking()</code> on read-only queries when Entity Framework Core does not need to track changes.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Keep authorization logic centralized in a dedicated service or policy rather than scattering duplicate checks everywhere.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Review changes regularly for readability, naming consistency, and edge-case coverage.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Inspect a controller action and check how it handles missing IDs, unauthorized users, and valid updates.</p>" }
                    }
                }
            },
            FaqItems = new List<FaqItem>
            {
                new FaqItem
                {
                    Question = "Why do we use Post-Redirect-Get after a POST form?",
                    Answer = "Redirecting after a successful POST prevents the browser from re-submitting the form if the user refreshes the page or navigates back.",
                    SortOrder = 1,
                    UpdatedAt = now.AddDays(-6)
                },
                new FaqItem
                {
                    Question = "What is the difference between NotFound (404) and Forbid (403)?",
                    Answer = "404 NotFound means the requested resource was not found (or should not be disclosed), while 403 Forbid means the user is authenticated but not allowed to perform that action.",
                    SortOrder = 2,
                    UpdatedAt = now.AddDays(-2)
                }
            },
            Reviews = new List<Review>
            {
                new Review
                {
                    UserId = StudentUserId,
                    Rating = 4,
                    Text = "Great breakdown of routing, validation, and PRG. Connecting the lessons to real MVC patterns helps a lot.",
                    CreatedAt = now.AddDays(-3)
                }
            }
        };

        var designCourse = new Course
        {
            Title = "UI Design Fundamentals",
            Description = "Discover the basic rules of a clear interface: layout, colors, typography, hierarchy, and spacing.",
            ImagePath = "/images/courses/ui-course.jpg",
            MaxEnrollments = 25,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = design,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
            {
                new Lesson
                {
                    OrdNum = 1,
                    Title = "Layout and alignment",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>A strong layout gives structure to a page and helps people find what they need without effort.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Grids and alignment lines create visual order so columns, cards, and labels line up predictably.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Proximity groups related items together—such as a label right above its input or a caption tied to its image.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/ui-layout.png", TextContent = "<p>Grid alignment and grouping related UI elements.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>In the layout example, consistent outer margins and aligned edges keep adjacent sections looking intentional rather than scattered.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Avoid shifting elements by a few pixels across neighboring cards or rows; small misalignments feel noticeable.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Keep containers balanced and avoid cramming unrelated actions into the same corner.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Start from a clear container width so lines of text do not stretch uncomfortably wide on large monitors.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Consistent spacing tokens across sections make a multi-page interface feel like one coherent product.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Always check how a layout holds up when content lengths vary—such as short vs. long titles.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Pick a screen and draw imaginary vertical alignment lines to spot misaligned elements.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 2,
                    Title = "Colors and contrast",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Color sets mood and signals interactive states, but readability always comes first.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Sufficient contrast between text and background ensures everyone—including people in bright rooms or with low vision—can read easily.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Limit your palette to neutral surfaces and text tones plus one or two purposeful accent colors.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "vD3B6guUI0o", TextContent = "<p>Core UI design principles including contrast, spacing, and visual balance.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>As covered in the video, visual balance relies on restraint—when everything is bright or bold, nothing stands out.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Use semantic colors (success, warning, danger, info) consistently for status feedback rather than as random decoration.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Do not rely on color alone to convey meaning; pair color cues with clear text labels or icons.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Check muted/secondary text carefully so helpful hints stay readable instead of fading into the background.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Test color pairs on different screens, since brightness and color profiles vary across displays.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Subtle borders and soft tints often look cleaner and calmer than heavy saturated blocks.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Audit a button and a text label on a page to verify strong contrast against their backgrounds.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 3,
                    Title = "Typography and spacing",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Most interfaces are primarily text, making typography and spacing two of your highest-leverage design tools.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Stick to one or two complementary typefaces rather than mixing many fonts that compete for attention.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Establish a clear type scale so headings, subheadings, body copy, and captions have distinct roles.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/ui-typography.png", TextContent = "<p>Type scale, line height, and comfortable spacing.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Look at how generous line height (leading) in the typography guide separates lines of body text and prevents eye fatigue.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p><strong>Whitespace</strong> (negative space) is active structure, not wasted space—it gives content room to breathe.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Increase spacing between distinct sections more than spacing between elements inside the same group.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Keep paragraphs concise and scannable so learners can spot key ideas quickly.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Use bold weight selectively for key terms rather than bolding entire paragraphs.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Consistent margin and padding rules make forms and cards feel calm and organized.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Adjust spacing around a heading and paragraph block to see how it improves scannability.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 4,
                    Title = "Visual hierarchy and calls to action",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Visual hierarchy tells the user what is most important on a screen and what to do next.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Size, weight, color contrast, and position all contribute to hierarchy when used with intention.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Every screen or card should have a clear primary action so users do not hesitate between competing buttons.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Text, TextContent = "<p>Secondary and cancel actions should look quieter—such as outline or subtle neutral styles—so they do not steal focus.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Prefer clean borders and subtle elevation over heavy drop shadows that make interfaces feel dated or noisy.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Place primary actions near the content they affect, such as at the bottom of a form or card.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Use clear action labels (like <em>Save FAQ</em> or <em>Add Review</em>) instead of vague labels when specificity helps.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Group destructive actions (like <em>Delete</em>) carefully so users do not trigger them by mistake.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Keep badges and status pills restrained so they highlight real state without cluttering titles.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Step back and squint at the page: the main focal point should still be obvious.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Review a card with multiple buttons and check whether the primary action stands out clearly.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 5,
                    Title = "Responsive states and accessibility",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Good UI design works across screen sizes and supports people navigating with touchscreens, keyboards, or assistive tools.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Design responsively so multi-column layouts stack cleanly on narrow mobile viewports without horizontal overflow.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Make sure interactive controls have comfortable tap/click targets and adequate spacing between adjacent buttons.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/ui-responsive.jpeg", TextContent = "<p>Adapting cards and navigation across desktop and mobile screens.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>As shown in the responsive example, adapting flex/grid wrapping and padding keeps content legible on smaller screens.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Never remove keyboard focus outlines without providing a clear, visible focus indicator.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Ensure form inputs have associated <code>&lt;label&gt;</code> elements and clear error messages.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Provide meaningful alternative text (<code>alt</code>) for informative images and keep decorative icons clean.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Account for empty, loading, hover, and disabled states so users always understand what is happening.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Accessibility improvements often benefit every user, especially on mobile or in less-than-ideal lighting.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Resize your browser window to mobile width and check for horizontal scrolling or cramped controls.</p>" }
                    }
                }
            },
            FaqItems = new List<FaqItem>
            {
                new FaqItem
                {
                    Question = "How many colors should I pick for a clean UI?",
                    Answer = "Start with neutral surfaces and dark/muted text tones, plus one primary brand color and semantic states (like success or danger) only where needed.",
                    SortOrder = 1,
                    UpdatedAt = now.AddDays(-8)
                },
                new FaqItem
                {
                    Question = "Why is whitespace important on content pages?",
                    Answer = "Whitespace separates distinct groups of information, prevents dense walls of text, and draws attention to headings and primary actions.",
                    SortOrder = 2,
                    UpdatedAt = now.AddDays(-4)
                }
            }
        };

        var uxResearchCourse = new Course
        {
            Title = "UX Flows & Usability Basics",
            Description = "Structure user journeys, wireframes, navigation clarity, and practical usability checks for everyday products.",
            ImagePath = "/images/courses/ux-course.jpg",
            MaxEnrollments = 20,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = design,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
            {
                new Lesson
                {
                    OrdNum = 1,
                    Title = "Mapping user goals and flows",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Usability starts with understanding what a user is trying to accomplish and how smoothly they can complete that task.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>A <strong>user flow</strong> maps the steps a person takes from an entry point (such as a course list or home page) to a goal.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Identify every decision point and possible detour—such as being logged out, lacking permissions, or hitting a validation error.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/ux-user-flow.png", TextContent = "<p>Step-by-step user flow from entry point to completion.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Looking at the user flow diagram, notice how clear transitions reduce dead ends and unnecessary back-and-forth.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Cut unnecessary steps or extra clicks in core journeys so common tasks feel effortless.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Think about where users start—often from a link, search result, or card—not only from the top menu.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Map edge cases early so a missing item or empty state still guides the user toward a sensible next step.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Keep flows aligned with real mental models rather than internal database table names.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>A good flow feels obvious in retrospect because friction has been removed.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Write down the exact steps for a user to find a course, read a lesson, and leave feedback.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 2,
                    Title = "Low-fidelity wireframes before styling",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Wireframes let you test structure, content order, and navigation before investing time in visual polish.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Low-fidelity wireframes stay intentionally simple—using boxes, placeholder text, and basic structure—so feedback focuses on layout logic.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>When screens look highly polished too early, reviewers tend to comment on colors or fonts instead of missing steps or confusing structure.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "vD3B6guUI0o", TextContent = "<p>Foundational visual rules that support clear structure.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Even when drawing rough wireframes, keep the core spacing and hierarchy principles from the video in mind.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Sketch two or three layout variations quickly before committing to one direction.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Use realistic sample text lengths in wireframes rather than tiny placeholders that hide wrapping issues.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Verify that every element on the wireframe earns its place in supporting the user's task.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Revising a wireframe is cheap; rewriting complex markup and styles later costs much more.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Share wireframes early with teammates or stakeholders to catch misunderstandings before implementation.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Sketch a simple wireframe of a detail page showing header, main content, and secondary actions.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 3,
                    Title = "Navigation labels and discoverability",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>If users cannot find a feature or understand what a link does, even great functionality goes unused.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p><strong>Discoverability</strong> means users can recognize available actions and navigation paths naturally as they explore.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Choose clear, familiar labels over clever jargon or internal acronyms that newcomers have to decode.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Text, TextContent = "<p>Keep top-level navigation focused on primary destinations so the menu stays easy to scan.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Place contextual actions (like editing or adding an item) right where the user is working on that item.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Avoid hiding essential actions behind obscure icons without labels or clear tooltips.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Use consistent terminology across navigation links, page headings, and buttons.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Provide clear ways to return to parent pages or lists so users never feel trapped on a sub-page.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Test label clarity with someone unfamiliar with the project to see if anything surprises them.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Predictable navigation builds trust and lowers cognitive load.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Read five navigation or button labels in your app and check if each one clearly states what happens next.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 4,
                    Title = "Feedback, empty states, and error messages",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Interfaces feel responsive and trustworthy when every action has clear, timely feedback.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Confirm successful actions—such as saving, updating, or deleting—with concise, visible notifications.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Write error messages in plain, polite language that explains what went wrong and how the user can fix it.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/ux-feedback.jpg", TextContent = "<p>Clear confirmation, empty, and error state patterns.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>As shown in the feedback patterns, empty states should explain why a list or section has no items yet.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>When a user has permission to add items to an empty section, give them a clear path to create the first one.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Avoid generic error messages like &quot;Error occurred&quot; when you can give specific, actionable guidance.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Keep alert banners dismissible or well-placed so they inform without blocking the rest of the page.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Preserve user input when a form cannot be saved due to missing or invalid fields.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Thoughtful feedback turns mistakes and empty screens into smooth recovery moments.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Check an empty list view in your app and verify that its message is clear and helpful.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 5,
                    Title = "Running quick usability tests",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>You do not need a large lab or complex budget to spot major usability issues—short, focused observation goes a long way.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Give a participant realistic, goal-oriented tasks instead of asking &quot;Do you like this page?&quot;</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Resist the urge to jump in and guide them immediately; watching where they pause or look first reveals real friction.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Text, TextContent = "<p>Note every moment of hesitation, misclick, backtracking, or confusion about labels and states.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Often, watching just three to five people complete core tasks uncovers the most important structural problems.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Separate genuine usability blockers from personal preferences or minor visual tastes.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Prioritize fixes that unblock core user tasks or prevent costly mistakes first.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Summarize findings in concrete notes tied to specific screens and steps.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Re-test changed flows after fixes to confirm the confusion is actually resolved.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Continuous small improvements keep usability high as new features are added.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Write two realistic task prompts for a new user trying to explore a course and its FAQ.</p>" }
                    }
                }
            },
            FaqItems = new List<FaqItem>
            {
                new FaqItem
                {
                    Question = "When should I test a flow with users?",
                    Answer = "As soon as you have a clear wireframe or working prototype for a core task—waiting until everything is finished often means fixing structural issues late.",
                    SortOrder = 1,
                    UpdatedAt = now.AddDays(-5)
                }
            }
        };

        var marketingCourse = new Course
        {
            Title = "Digital Marketing & SEO Foundations",
            Description = "Learn how search visibility, content structure, landing pages, and basic campaign metrics fit together.",
            ImagePath = "/images/courses/marketing-course.jpg",
            MaxEnrollments = 35,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = marketing,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
            {
                new Lesson
                {
                    OrdNum = 1,
                    Title = "How search engines discover and rank pages",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Search visibility depends on whether search engines can reach, understand, and trust your pages for relevant queries.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p><strong>Crawling</strong> is how search bots follow links to discover public pages across the web.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p><strong>Indexing</strong> is how discovered pages are analyzed and stored so they can be retrieved for matching searches.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "56ZRyX9ltyY", TextContent = "<p>Overview of digital marketing channels and SEO fundamentals.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>As introduced in the overview, SEO works best alongside clear content structure and other channels rather than as a trick.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Pages blocked from crawling or hidden behind login walls will not appear in public search results.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Ranking considers relevance to the query, content clarity and completeness, page experience, and credible references.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Clean, descriptive URLs help both human readers and search systems understand what a page is about.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Duplicate or near-identical pages can split signals and confuse which URL should rank.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Sustainable SEO focuses on genuinely answering user questions clearly.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Pick a topic page and check whether its URL, title, and main topic match cleanly.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 2,
                    Title = "Search intent and topic planning",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>People type queries with a specific goal in mind—understanding that goal is the foundation of good content planning.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p><strong>Search intent</strong> often falls into informational (learning a concept or how-to), navigational (finding a specific page/tool), or transactional/commercial (comparing options or signing up).</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>If a reader wants a quick definition and step-by-step guide, a thin sales pitch will miss the mark.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/seo-intent.png", TextContent = "<p>Aligning content format with user search intent.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Following the intent alignment diagram, match the depth and format of your page to what satisfies the query best.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Plan topics around clusters of related questions rather than chasing isolated keywords out of context.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Avoid unnatural keyword repetition that makes sentences awkward to read.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Give each page a distinct primary focus so pages complement one another instead of competing.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Use real questions learners or customers ask as inspiration for headings and FAQ entries.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Clear intent matching improves both engagement and search relevance.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> List three search queries for a topic and identify the main intent behind each one.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 3,
                    Title = "On-page structure, headings, and internal links",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Once you know the topic and intent, structuring the page well makes it easier to read and index.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Use a clear main heading (<code>H1</code>) that states the core topic, followed by logical subheadings (<code>H2</code>, <code>H3</code>) for each subtopic.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Do not skip heading levels arbitrarily just to change font size; use CSS classes for visual sizing and keep heading hierarchy logical.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Text, TextContent = "<p>Keep paragraphs focused and break long explanations into shorter sections, lists, or examples.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p><strong>Internal links</strong> connect related pages on your site, helping visitors discover next steps and showing how topics relate.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Use descriptive anchor text for links instead of generic &quot;click here&quot; whenever the context benefits from clarity.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Write concise, accurate page titles and meta descriptions that summarize what the page offers.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Ensure images have descriptive alt text and reasonable file sizes for fast loading.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Update outdated information periodically so older pages stay accurate and helpful.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Good on-page structure helps real readers first, which aligns with long-term search quality.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Outline an article or course overview using one main heading, four subheadings, and two internal links.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 4,
                    Title = "Landing pages and clear value propositions",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>A landing page is designed around a specific goal—such as enrolling in a course, subscribing, or requesting more info.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Your <strong>value proposition</strong> should immediately answer who this is for, what problem it solves, and what benefit they get.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Visitors often decide within seconds whether to stay or leave, so keep the top section clear and focused.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/landing-structure.png", TextContent = "<p>Key sections of a clear, high-clarity landing page.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>As shown in the landing structure diagram, supporting proof, curriculum/feature details, and FAQs help answer doubts before the call to action.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Keep calls to action (CTAs) clear and aligned with what happens after clicking.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Remove distracting clutter or conflicting offers when a page has one primary conversion goal.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Address common objections—such as prerequisites, time commitment, or format—transparently.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Make sure the message on the landing page matches the ad, link, or email that brought the visitor there.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Clarity and honesty build much stronger conversions than hype.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Draft a two-sentence value proposition and one primary call to action for a sample course.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 5,
                    Title = "Tracking conversions and iterating",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Measuring outcomes lets you see what actually works instead of guessing from impressions or page views alone.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>A <strong>conversion</strong> is a meaningful action that supports your goal, such as completing a signup, enrolling, or submitting a request.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>High traffic with zero conversions often points to a mismatch in audience, unclear value proposition, or friction in the next step.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "yW07l9MBPVw", TextContent = "<p>Introduction to structuring digital marketing lessons and campaigns.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Building on the campaign structure concepts, define your goal and key metric before launching changes.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Compare channels or pages using conversion rate and quality of outcomes rather than raw clicks alone.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Change one main element at a time when iterating so you know what influenced the result.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Give experiments enough data and time to avoid overreacting to small daily fluctuations.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Combine quantitative numbers with qualitative feedback from real users to understand the <em>why</em>.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Steady, disciplined iteration compounds results over time.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Pick one page goal and write down one primary metric and one improvement idea to test.</p>" }
                    }
                }
            },
            FaqItems = new List<FaqItem>
            {
                new FaqItem
                {
                    Question = "What is search intent in simple terms?",
                    Answer = "Search intent is the underlying goal behind a query—such as learning a concept, comparing options, or completing a specific task.",
                    SortOrder = 1,
                    UpdatedAt = now.AddDays(-9)
                }
            }
        };

        var sqlCourse = new Course
        {
            Title = "Relational Databases & SQL Basics",
            Description = "Design normalized tables, write clean SELECT/JOIN queries, and understand indexes and transactions.",
            ImagePath = "/images/courses/sql-course.jpg",
            MaxEnrollments = 30,
            Level = Level.Beginner,
            Status = Status.Approved,
            Category = databases,
            UserId = InstructorUserId,
            Lessons = new List<Lesson>
            {
                new Lesson
                {
                    OrdNum = 1,
                    Title = "Tables, primary keys, and relationships",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Relational databases store structured data in tables made up of rows (records) and columns (attributes).</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>A <strong>primary key</strong> uniquely identifies each row in a table so every record can be referenced reliably.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>A <strong>foreign key</strong> in one table references the primary key of another table, modeling relationships such as one-to-many.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/sql-erd.jpeg", TextContent = "<p>Entity-relationship diagram for courses, lessons, and blocks.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>In the diagram, each course has many lessons, and each lesson has many blocks—linked via foreign keys and cascade/delete rules.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p><strong>Normalization</strong> reduces duplicate data and update anomalies by separating distinct entities into their own tables.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Use appropriate column types and constraints (<code>NOT NULL</code>, unique constraints, foreign keys) to protect data integrity at the database level.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Avoid duplicating values across tables when they belong to a single parent entity.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Plan relationships carefully before writing queries so joins and cascading deletes behave as expected.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Clear schema design makes every query and feature built on top of it simpler.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Sketch two related tables (for example <code>Courses</code> and <code>FaqItems</code>) and mark their primary and foreign keys.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 2,
                    Title = "Filtering, sorting, and aggregations with SQL",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>SQL lets you query exactly the rows and columns you need and summarize datasets efficiently.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>Use <code>SELECT</code> to choose columns (preferring explicit columns over <code>SELECT *</code> in application code) and <code>FROM</code> to specify the source table.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Filter rows early with <code>WHERE</code> conditions and order results deterministically with <code>ORDER BY</code>.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "p3qvj9hO_Bo", TextContent = "<p>Practical SQL crash course covering queries, joins, and filtering.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>As shown in the SQL crash course, aggregate functions like <code>COUNT</code>, <code>SUM</code>, <code>AVG</code>, <code>MIN</code>, and <code>MAX</code> summarize groups of rows.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>When using <code>GROUP BY</code>, every non-aggregated column in the <code>SELECT</code> list should be part of the grouping.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Remember the difference between <code>WHERE</code> (filters individual rows before grouping) and <code>HAVING</code> (filters grouped aggregate results).</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Always include a tie-breaker column in <code>ORDER BY</code> (such as <code>Id</code>) when sorting by a non-unique column.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Be mindful of <code>NULL</code> values in comparisons and aggregates, since unknown values behave differently from empty strings or zero.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Test queries on realistic sample data to verify edge cases like zero matching rows.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Write a query that counts items per group and orders the groups from highest to lowest count.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 3,
                    Title = "JOINs and combining related data",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>Because normalized data is split across related tables, <code>JOIN</code> clauses combine rows based on matching keys.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>An <strong>INNER JOIN</strong> returns only rows where a match exists in both joined tables.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>A <strong>LEFT JOIN</strong> returns all rows from the left table and matching rows from the right table, filling <code>NULL</code>s when there is no match.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Image, MediaPath = "/images/lessons/sql-joins.png", TextContent = "<p>Visual comparison of INNER JOIN and LEFT JOIN behavior.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>In the visual comparison, a <code>LEFT JOIN</code> is ideal when you still want parent items even if they have zero child records.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Always specify explicit join conditions (<code>ON</code>) and qualify column names with table aliases when joining multiple tables.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Watch out for row multiplication when joining across multiple one-to-many relationships at once.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Be careful when putting a filter on a right-hand table in a <code>WHERE</code> clause—it can turn a <code>LEFT JOIN</code> effectively into an <code>INNER JOIN</code>.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Verify row counts before and after adding a join to confirm the result matches your expectation.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Clear joins keep relational queries accurate and readable.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Compare what an <code>INNER JOIN</code> vs. a <code>LEFT JOIN</code> returns when a course has no FAQ items yet.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 4,
                    Title = "Indexes and query performance",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>As tables grow, finding rows by scanning every record becomes slower—indexes help locate matching entries much faster.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>An <strong>index</strong> acts like a structured lookup index pointing to matching rows, speeding up lookups, joins, and ordered scans.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>Foreign key columns and columns frequently used in <code>WHERE</code> or <code>ORDER BY</code> clauses are common candidates for indexes.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Text, TextContent = "<p>However, indexes are not free: every <code>INSERT</code>, <code>UPDATE</code>, or <code>DELETE</code> must also keep relevant indexes up to date.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>Adding indexes blindly to every column wastes storage and slows down writes without helping every query.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Wrapping an indexed column in a function or expression can prevent the database from using the index efficiently.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Inspect the query execution plan (<code>EXPLAIN</code> / actual execution plan) to see whether the database uses an index seek or a full scan.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Avoid loading huge amounts of unneeded data or triggering accidental N+1 query loops in application code.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Measure performance on realistic data volumes rather than guessing.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Good indexing balances fast reads with healthy write performance.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Identify two columns in your schema that are frequently filtered or joined and explain why an index helps.</p>" }
                    }
                },
                new Lesson
                {
                    OrdNum = 5,
                    Title = "Transactions and data integrity",
                    Blocks = new List<LessonBlock>
                    {
                        new LessonBlock { Order = 1, Type = LessonBlockType.Text, TextContent = "<p>When an operation involves multiple writes, you need guarantees that partial changes do not leave the database inconsistent.</p>" },
                        new LessonBlock { Order = 2, Type = LessonBlockType.Text, TextContent = "<p>A <strong>transaction</strong> groups one or more database operations into a single atomic unit of work.</p>" },
                        new LessonBlock { Order = 3, Type = LessonBlockType.Text, TextContent = "<p>If all statements succeed, the transaction can be committed; if something fails, changes can be rolled back so partial state is not left behind.</p>" },
                        new LessonBlock { Order = 4, Type = LessonBlockType.Video, EmbedURL = "l-VPhEJH1hs", TextContent = "<p>Additional backend and database context for full-stack applications.</p>" },
                        new LessonBlock { Order = 5, Type = LessonBlockType.Text, TextContent = "<p>In full-stack apps, transactions and constraints work together to keep application state reliable even when errors happen mid-flow.</p>" },
                        new LessonBlock { Order = 6, Type = LessonBlockType.Text, TextContent = "<p>Transactions support reliability alongside key ACID properties—atomicity, consistency, isolation, and durability.</p>" },
                        new LessonBlock { Order = 7, Type = LessonBlockType.Text, TextContent = "<p>Keep transactions short and avoid doing slow external network calls while holding database locks open.</p>" },
                        new LessonBlock { Order = 8, Type = LessonBlockType.Text, TextContent = "<p>Use database constraints—like foreign keys and unique indexes—as a strong last line of defense for data integrity.</p>" },
                        new LessonBlock { Order = 9, Type = LessonBlockType.Text, TextContent = "<p>Handle transient failures and validation errors cleanly so users get clear feedback.</p>" },
                        new LessonBlock { Order = 10, Type = LessonBlockType.Text, TextContent = "<p>Combining clean schemas, proper queries, and transactions gives your application a dependable data layer.</p>" },
                        new LessonBlock { Order = 11, Type = LessonBlockType.Text, TextContent = "<p><strong>Practice task:</strong> Describe a multi-step update where rolling back on failure prevents half-saved data.</p>" }
                    }
                }
            },
            FaqItems = new List<FaqItem>
            {
                new FaqItem
                {
                    Question = "When should I use a LEFT JOIN instead of an INNER JOIN?",
                    Answer = "Use a LEFT JOIN when you want to keep all rows from the primary table even if there are no matching rows in the joined table (for example, listing courses even if a course has zero reviews).",
                    SortOrder = 1,
                    UpdatedAt = now.AddDays(-4)
                },
                new FaqItem
                {
                    Question = "Do indexes make every query faster?",
                    Answer = "No—indexes help selective filters, joins, and sorts, but can slow down writes or be skipped by the query planner if a table is tiny or the condition is not sargable.",
                    SortOrder = 2,
                    UpdatedAt = now.AddDays(-1)
                }
            },
            Reviews = new List<Review>
            {
                new Review
                {
                    UserId = StudentUserId,
                    Rating = 5,
                    Text = "The JOIN, index, and transaction lessons are super practical and easy to follow.",
                    CreatedAt = now.AddDays(-2)
                }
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
}