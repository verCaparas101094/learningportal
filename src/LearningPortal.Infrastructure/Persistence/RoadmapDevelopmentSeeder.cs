#pragma warning disable CS1591
using LearningPortal.Domain.Roadmaps;
using LearningPortal.Domain.Courses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LearningPortal.Infrastructure.Persistence;

public static class RoadmapDevelopmentSeeder
{
    public static async Task SeedDevelopmentRoadmapAsync(this IHost host, CancellationToken cancellationToken = default)
    {
        if (!host.Services.GetRequiredService<IHostEnvironment>().IsDevelopment()) return;
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContext>>();
        const string slug = "dotnet-developer-roadmap";
        if (await db.Roadmaps.AnyAsync(x => x.Slug == slug, cancellationToken)) return;

        var administratorId = await (
            from user in db.Users
            join userRole in db.UserRoles on user.Id equals userRole.UserId
            join role in db.Roles on userRole.RoleId equals role.Id
            where role.Name == "Administrator"
            select user.Id).FirstOrDefaultAsync(cancellationToken);
        if (administratorId == Guid.Empty)
        {
            logger.LogInformation("Skipping development roadmap seed because no administrator exists.");
            return;
        }

        var roadmap = Roadmap.Create(
            ".NET Developer Roadmap", slug,
            "A structured path from C# fundamentals through ASP.NET Core, data access, software architecture and deployment.",
            ".NET Developer", "Beginner to Advanced", 80, null, administratorId);
        var stageDefinitions = new[]
        {
            ("Foundation", new[] { "C# Fundamentals", "Object-Oriented Programming", "LINQ Fundamentals" }),
            ("Web Development", new[] { "ASP.NET Core Fundamentals", "Minimal APIs", "Authentication and Authorisation" }),
            ("Data Access", new[] { "Entity Framework Core", "SQL Server Fundamentals" }),
            ("Architecture", new[] { "Clean Architecture", "CQRS" }),
            ("Deployment", new[] { "Azure Fundamentals", "Docker Fundamentals" })
        };
        var existingCourses = await db.Courses.ToListAsync(cancellationToken);
        for (var stageIndex = 0; stageIndex < stageDefinitions.Length; stageIndex++)
        {
            var definition = stageDefinitions[stageIndex];
            var stage = roadmap.AddStage(definition.Item1, string.Empty, stageIndex + 1)!;
            var sequence = 1;
            foreach (var title in definition.Item2)
            {
                var course = existingCourses.FirstOrDefault(x => x.Title.Equals(title, StringComparison.OrdinalIgnoreCase));
                if (course is null)
                {
                    var slugValue = $"roadmap-{SlugNormalizer.Normalize(title)}";
                    course = Course.Create(
                        title,
                        slugValue,
                        $"Development learning content for the {title} step of the .NET Developer Roadmap.",
                        ".NET Development",
                        null,
                        administratorId);
                    course.TryPublish();
                    existingCourses.Add(course);
                    await db.Courses.AddAsync(course, cancellationToken);
                }
                roadmap.AddCourse(stage.Id, course.Id, sequence++, true, null);
            }
        }
        roadmap.TryPublish(DateTimeOffset.UtcNow);
        await db.Roadmaps.AddAsync(roadmap, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded development roadmap {RoadmapTitle} with {CourseCount} existing courses.",
            roadmap.Title, roadmap.Items.Count);
    }
}
