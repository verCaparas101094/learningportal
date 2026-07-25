using LearningPortal.Api.Extensions;
using LearningPortal.Application.Abstractions.Messaging;
using LearningPortal.Application.Authorization;
using LearningPortal.Application.InstructorEligibility;
using LearningPortal.Domain.Repositories;
using LearningPortal.Domain.Skills;
using LearningPortal.Application.Abstractions.Time;
using LearningPortal.Shared.Courses;
using LearningPortal.Shared.InstructorEligibility;
using LearningPortal.Shared.Results;

namespace LearningPortal.Api.Endpoints;

/// <summary>Maps instructor eligibility and skill routes.</summary>
public static class InstructorEligibilityEndpoints
{
    /// <summary>Maps authenticated and administrator eligibility routes.</summary>
    public static IEndpointRouteBuilder MapInstructorEligibilityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/instructor-eligibility/me", GetMineAsync).RequireAuthorization();
        endpoints.MapGet("/api/skills", GetSkillsAsync).RequireAuthorization();
        endpoints.MapPost("/api/skills", CreateSkillAsync).RequireAuthorization(Policies.AdminOnly);
        endpoints.MapPost("/api/skills/assign", AssignSkillAsync).RequireAuthorization(Policies.AdminOnly);
        endpoints.MapGet("/api/users/{userId:guid}/instructor-eligibility", GetUserAsync)
            .RequireAuthorization(Policies.AdminOnly);
        endpoints.MapGet("/api/skills/{skillId:guid}/eligible-instructors", GetEligibleAsync)
            .RequireAuthorization(Policies.AdminOnly);
        endpoints.MapPost("/api/users/{userId:guid}/instructor-eligibility/recalculate", RecalculateAsync)
            .RequireAuthorization(Policies.AdminOnly);
        endpoints.MapPut("/api/courses/{courseId:guid}/instructor", AssignAsync)
            .RequireAuthorization(Policies.AdminOnly);
        return endpoints;
    }

    private static async Task<IResult> GetMineAsync(
        IQueryHandler<GetMyInstructorEligibility, Result<IReadOnlyList<InstructorEligibilityResponse>>> handler,
        CancellationToken ct) => (await handler.HandleAsync(new(), ct)).ToHttpResult();
    private static async Task<IResult> GetUserAsync(
        Guid userId,
        IQueryHandler<GetUserInstructorEligibility, Result<IReadOnlyList<InstructorEligibilityResponse>>> handler,
        CancellationToken ct) => (await handler.HandleAsync(new(userId), ct)).ToHttpResult();
    private static async Task<IResult> GetEligibleAsync(
        Guid skillId,
        IQueryHandler<GetEligibleInstructorsForSkill, Result<IReadOnlyList<EligibleInstructorResponse>>> handler,
        CancellationToken ct) => (await handler.HandleAsync(new(skillId), ct)).ToHttpResult();
    private static async Task<IResult> GetSkillsAsync(
        IQueryHandler<GetSkills, Result<IReadOnlyList<SkillResponse>>> handler,
        CancellationToken ct) => (await handler.HandleAsync(new(), ct)).ToHttpResult();
    private static async Task<IResult> CreateSkillAsync(
        CreateSkillRequest request, ISkillRepository skills, IUnitOfWork unit, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Results.BadRequest();
        if (await skills.GetByNameAsync(request.Name, ct) is not null)
            return Results.Conflict();
        var skill = Skill.Create(request.Name, request.Description);
        await skills.AddAsync(skill, ct);
        await unit.SaveChangesAsync(ct);
        return Results.Created($"/api/skills/{skill.Id:D}",
            new SkillResponse(skill.Id, skill.Name, skill.Slug, skill.Description, skill.IsActive));
    }
    private static async Task<IResult> AssignSkillAsync(
        AssignUserSkillRequest request, IInstructorEligibilityRepository eligibility,
        IUnitOfWork unit, ISystemClock clock, CancellationToken ct)
    {
        if (await eligibility.GetAsync(request.UserId, request.SkillId, ct) is null)
        {
            await eligibility.AddAsync(InstructorEligibility.CreateAssigned(
                request.UserId, request.SkillId, clock.UtcNow), ct);
            await unit.SaveChangesAsync(ct);
        }
        return Results.NoContent();
    }
    private static async Task<IResult> RecalculateAsync(
        Guid userId, ICommandDispatcher dispatcher, CancellationToken ct) =>
        (await dispatcher.SendAsync<RecalculateInstructorEligibility, IReadOnlyList<InstructorEligibilityResponse>>(
            new(userId), ct)).ToHttpResult();
    private static async Task<IResult> AssignAsync(
        Guid courseId, AssignCourseInstructorRequest request, ICommandDispatcher dispatcher, CancellationToken ct) =>
        (await dispatcher.SendAsync<AssignCourseInstructor, CourseResponse>(
            new(courseId, request.InstructorId, request.RowVersion), ct)).ToHttpResult();
}
