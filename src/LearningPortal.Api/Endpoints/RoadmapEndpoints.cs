#pragma warning disable CS1591
using LearningPortal.Api.Extensions;
using LearningPortal.Application.Abstractions.Messaging;
using LearningPortal.Application.Roadmaps;
using LearningPortal.Shared.Results;
using LearningPortal.Shared.Roadmaps;

namespace LearningPortal.Api.Endpoints;

public static class RoadmapEndpoints
{
    public static IEndpointRouteBuilder MapRoadmapEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin/roadmaps").WithTags("Roadmap Administration").RequireAdministrator();
        admin.MapGet("/", async (IQueryHandler<GetRoadmaps, Result<IReadOnlyList<RoadmapResponse>>> h, CancellationToken ct) => (await h.HandleAsync(new(), ct)).ToHttpResult());
        admin.MapGet("/{id:guid}", async (Guid id, IQueryHandler<GetRoadmapById, Result<RoadmapResponse>> h, CancellationToken ct) => (await h.HandleAsync(new(id), ct)).ToHttpResult());
        admin.MapGet("/{id:guid}/enrolments", async (Guid id, IQueryHandler<GetRoadmapEnrolments, Result<IReadOnlyList<RoadmapEnrollmentResponse>>> h, CancellationToken ct) => (await h.HandleAsync(new(id), ct)).ToHttpResult());
        admin.MapPost("/", Create);
        admin.MapPut("/{id:guid}", async (Guid id, SaveRoadmapRequest request, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<UpdateRoadmap, RoadmapResponse>(new(id, request), ct)).ToHttpResult());
        admin.MapPost("/{id:guid}/publish", async (Guid id, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<PublishRoadmap, RoadmapResponse>(new(id), ct)).ToHttpResult());
        admin.MapPost("/{id:guid}/archive", async (Guid id, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<ArchiveRoadmap, RoadmapResponse>(new(id), ct)).ToHttpResult());
        admin.MapPost("/{id:guid}/stages", async (Guid id, SaveRoadmapStageRequest request, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<AddRoadmapStage, RoadmapResponse>(new(id, request), ct)).ToHttpResult());
        admin.MapPut("/{id:guid}/stages/{stageId:guid}", async (Guid id, Guid stageId, SaveRoadmapStageRequest request, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<UpdateRoadmapStage, RoadmapResponse>(new(id, stageId, request), ct)).ToHttpResult());
        admin.MapDelete("/{id:guid}/stages/{stageId:guid}", async (Guid id, Guid stageId, ICommandDispatcher d, CancellationToken ct) => ToNoContent(await d.SendAsync<DeleteRoadmapStage, bool>(new(id, stageId), ct)));
        admin.MapPost("/{id:guid}/stages/reorder", async (Guid id, ReorderRoadmapStagesRequest request, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<ReorderRoadmapStages, RoadmapResponse>(new(id, request), ct)).ToHttpResult());
        admin.MapPost("/{id:guid}/courses", async (Guid id, AddRoadmapCourseRequest request, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<AddCourseToRoadmap, RoadmapResponse>(new(id, request), ct)).ToHttpResult());
        admin.MapDelete("/{id:guid}/courses/{courseId:guid}", async (Guid id, Guid courseId, ICommandDispatcher d, CancellationToken ct) => ToNoContent(await d.SendAsync<RemoveCourseFromRoadmap, bool>(new(id, courseId), ct)));
        admin.MapPost("/{id:guid}/courses/reorder", async (Guid id, ReorderRoadmapCoursesRequest request, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<ReorderRoadmapCourses, RoadmapResponse>(new(id, request), ct)).ToHttpResult());
        admin.MapPut("/{id:guid}/courses/{courseId:guid}/requirement", async (Guid id, Guid courseId, SetRoadmapCourseRequirementRequest request, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<MarkRoadmapCourseRequired, RoadmapResponse>(new(id, courseId, request.IsRequired), ct)).ToHttpResult());

        var student = endpoints.MapGroup("/api/roadmaps").WithTags("Learning Roadmaps").RequireStudent();
        student.MapGet("/", async (IQueryHandler<BrowsePublishedRoadmaps, Result<IReadOnlyList<RoadmapResponse>>> h, CancellationToken ct) => (await h.HandleAsync(new(), ct)).ToHttpResult());
        student.MapGet("/{slug}", async (string slug, IQueryHandler<GetPublishedRoadmapDetails, Result<RoadmapResponse>> h, CancellationToken ct) => (await h.HandleAsync(new(slug), ct)).ToHttpResult());
        student.MapPost("/{id:guid}/enrol", async (Guid id, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<EnrolInRoadmap, RoadmapResponse>(new(id), ct)).ToHttpResult());
        student.MapPost("/{id:guid}/withdraw", async (Guid id, ICommandDispatcher d, CancellationToken ct) => (await d.SendAsync<WithdrawFromRoadmap, RoadmapResponse>(new(id), ct)).ToHttpResult());
        var me = endpoints.MapGroup("/api/me/roadmaps").WithTags("My Roadmaps").RequireStudent();
        me.MapGet("/", async (IQueryHandler<GetMyRoadmaps, Result<IReadOnlyList<RoadmapResponse>>> h, CancellationToken ct) => (await h.HandleAsync(new(), ct)).ToHttpResult());
        me.MapGet("/{id:guid}", async (Guid id, IQueryHandler<GetMyRoadmapProgress, Result<RoadmapResponse>> h, CancellationToken ct) => (await h.HandleAsync(new(id), ct)).ToHttpResult());
        me.MapGet("/{id:guid}/next-course", async (Guid id, IQueryHandler<GetRecommendedNextRoadmapCourse, Result<RoadmapItemResponse?>> h, CancellationToken ct) => (await h.HandleAsync(new(id), ct)).ToHttpResult());
        return endpoints;
    }
    private static async Task<IResult> Create(SaveRoadmapRequest request, ICommandDispatcher d, CancellationToken ct)
    {
        var result = await d.SendAsync<CreateRoadmap, RoadmapResponse>(new(request), ct);
        return result.IsSuccess ? Results.Created($"/api/admin/roadmaps/{result.Value!.Id}", result.Value) : result.Error!.ToProblem();
    }
    private static IResult ToNoContent(Result<bool> result) => result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();
}
