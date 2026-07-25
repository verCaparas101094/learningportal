#pragma warning disable CS1591
namespace LearningPortal.Shared.Roadmaps;

public sealed record SaveRoadmapRequest(string Title, string Slug, string Description, string TargetRole,
    string Difficulty, decimal EstimatedHours, string? ThumbnailUrl);
public sealed record SaveRoadmapStageRequest(string Name, string Description, int Sequence);
public sealed record ReorderRoadmapStagesRequest(IReadOnlyList<Guid> StageIds);
public sealed record AddRoadmapCourseRequest(Guid StageId, Guid CourseId, int Sequence, bool IsRequired,
    decimal? EstimatedHoursOverride);
public sealed record ReorderRoadmapCoursesRequest(Guid StageId, IReadOnlyList<Guid> CourseIds);
public sealed record SetRoadmapCourseRequirementRequest(bool IsRequired);
public sealed record RoadmapEnrollmentResponse(Guid Id, Guid UserId, string Status,
    DateTimeOffset EnrolledAtUtc, DateTimeOffset? CompletedAtUtc, int ProgressPercentage);

public sealed record RoadmapItemResponse(Guid Id, Guid CourseId, string CourseTitle, string CourseSlug,
    int Sequence, bool IsRequired, decimal? EstimatedHours, bool IsCompleted);
public sealed record RoadmapStageResponse(Guid Id, string Name, string Description, int Sequence,
    IReadOnlyList<RoadmapItemResponse> Courses, bool IsCompleted);
public sealed record RoadmapResponse(Guid Id, string Title, string Slug, string Description, string TargetRole,
    string Difficulty, decimal EstimatedHours, string Status, string? ThumbnailUrl, DateTimeOffset? PublishedAtUtc,
    int StageCount, int CourseCount, int RequiredCourseCount, int EnrollmentCount,
    int ProgressPercentage, int CompletedRequiredCourses, string? CurrentStage, RoadmapItemResponse? NextCourse,
    IReadOnlyList<RoadmapStageResponse> Stages, string? EnrollmentStatus);
