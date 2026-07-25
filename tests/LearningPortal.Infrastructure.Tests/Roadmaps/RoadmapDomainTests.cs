#pragma warning disable CS1591
using LearningPortal.Domain.Roadmaps;
using Xunit;

namespace LearningPortal.Infrastructure.Tests.Roadmaps;

public sealed class RoadmapDomainTests
{
    [Fact]
    public void Create_NormalizesSlugAndStartsAsDraft()
    {
        var roadmap = Create();
        Assert.Equal("dotnet-developer", roadmap.Slug);
        Assert.Equal(RoadmapStatus.Draft, roadmap.Status);
    }

    [Fact]
    public void AddCourse_RejectsDuplicateCourseAcrossStages()
    {
        var roadmap = Create();
        var first = roadmap.AddStage("Foundation", "", 1)!;
        var second = roadmap.AddStage("Web", "", 2)!;
        var courseId = Guid.NewGuid();
        Assert.NotNull(roadmap.AddCourse(first.Id, courseId, 1, true, null));
        Assert.Null(roadmap.AddCourse(second.Id, courseId, 1, true, null));
    }

    [Fact]
    public void Publish_RequiresAtLeastOneRequiredCourse()
    {
        var roadmap = Create();
        var stage = roadmap.AddStage("Foundation", "", 1)!;
        roadmap.AddCourse(stage.Id, Guid.NewGuid(), 1, false, null);
        Assert.False(roadmap.TryPublish(DateTimeOffset.UtcNow));
        roadmap.AddCourse(stage.Id, Guid.NewGuid(), 2, true, null);
        Assert.True(roadmap.TryPublish(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ReorderStages_RequiresCompleteDistinctSet()
    {
        var roadmap = Create();
        var first = roadmap.AddStage("One", "", 1)!;
        var second = roadmap.AddStage("Two", "", 2)!;
        Assert.False(roadmap.ReorderStages([first.Id, first.Id]));
        Assert.True(roadmap.ReorderStages([second.Id, first.Id]));
        Assert.Equal(1, second.Sequence);
    }

    [Fact]
    public void Enrollment_CompletesIdempotentlyAndCannotWithdrawAfterCompletion()
    {
        var enrollment = RoadmapEnrollment.Create(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        enrollment.SynchronizeCompletion(true, DateTimeOffset.UtcNow);
        var completedAt = enrollment.CompletedAtUtc;
        enrollment.SynchronizeCompletion(true, DateTimeOffset.UtcNow.AddMinutes(2));
        Assert.Equal(RoadmapEnrollmentStatus.Completed, enrollment.Status);
        Assert.Equal(completedAt, enrollment.CompletedAtUtc);
        Assert.False(enrollment.Withdraw());
    }

    private static Roadmap Create() => Roadmap.Create(
        ".NET Developer", " Dotnet Developer ", "Path", ".NET Developer",
        "Beginner to Advanced", 20, null, Guid.NewGuid());
}
