#pragma warning disable CS1591
using FluentValidation;
using LearningPortal.Application.Abstractions.Identity;
using LearningPortal.Application.Abstractions.Messaging;
using LearningPortal.Application.Abstractions.Time;
using LearningPortal.Application.Authorization;
using LearningPortal.Domain.Repositories;
using LearningPortal.Domain.Roadmaps;
using LearningPortal.Shared.Results;
using LearningPortal.Shared.Roadmaps;

namespace LearningPortal.Application.Roadmaps;

public sealed record CreateRoadmap(SaveRoadmapRequest Request) : ICommand<Result<RoadmapResponse>>;
public sealed record UpdateRoadmap(Guid RoadmapId, SaveRoadmapRequest Request) : ICommand<Result<RoadmapResponse>>;
public sealed record PublishRoadmap(Guid RoadmapId) : ICommand<Result<RoadmapResponse>>;
public sealed record ArchiveRoadmap(Guid RoadmapId) : ICommand<Result<RoadmapResponse>>;
public sealed record AddRoadmapStage(Guid RoadmapId, SaveRoadmapStageRequest Request) : ICommand<Result<RoadmapResponse>>;
public sealed record UpdateRoadmapStage(Guid RoadmapId, Guid StageId, SaveRoadmapStageRequest Request) : ICommand<Result<RoadmapResponse>>;
public sealed record DeleteRoadmapStage(Guid RoadmapId, Guid StageId) : ICommand<Result<bool>>;
public sealed record ReorderRoadmapStages(Guid RoadmapId, ReorderRoadmapStagesRequest Request) : ICommand<Result<RoadmapResponse>>;
public sealed record AddCourseToRoadmap(Guid RoadmapId, AddRoadmapCourseRequest Request) : ICommand<Result<RoadmapResponse>>;
public sealed record RemoveCourseFromRoadmap(Guid RoadmapId, Guid CourseId) : ICommand<Result<bool>>;
public sealed record ReorderRoadmapCourses(Guid RoadmapId, ReorderRoadmapCoursesRequest Request) : ICommand<Result<RoadmapResponse>>;
public sealed record MarkRoadmapCourseRequired(Guid RoadmapId, Guid CourseId, bool Required) : ICommand<Result<RoadmapResponse>>;
public sealed record EnrolInRoadmap(Guid RoadmapId) : ICommand<Result<RoadmapResponse>>;
public sealed record WithdrawFromRoadmap(Guid RoadmapId) : ICommand<Result<RoadmapResponse>>;
public sealed record GetRoadmaps : IQuery<Result<IReadOnlyList<RoadmapResponse>>>;
public sealed record GetRoadmapById(Guid RoadmapId) : IQuery<Result<RoadmapResponse>>;
public sealed record GetRoadmapEnrolments(Guid RoadmapId) : IQuery<Result<IReadOnlyList<RoadmapEnrollmentResponse>>>;
public sealed record BrowsePublishedRoadmaps : IQuery<Result<IReadOnlyList<RoadmapResponse>>>;
public sealed record GetPublishedRoadmapDetails(string Slug) : IQuery<Result<RoadmapResponse>>;
public sealed record GetMyRoadmaps : IQuery<Result<IReadOnlyList<RoadmapResponse>>>;
public sealed record GetMyRoadmapProgress(Guid RoadmapId) : IQuery<Result<RoadmapResponse>>;
public sealed record GetRecommendedNextRoadmapCourse(Guid RoadmapId) : IQuery<Result<RoadmapItemResponse?>>;

public sealed class SaveRoadmapRequestValidator : AbstractValidator<SaveRoadmapRequest>
{
    public SaveRoadmapRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(5000);
        RuleFor(x => x.TargetRole).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Difficulty).NotEmpty().MaximumLength(80);
        RuleFor(x => x.EstimatedHours).InclusiveBetween(0, 10000);
        RuleFor(x => x.ThumbnailUrl).MaximumLength(2048);
    }
}
public sealed class CreateRoadmapValidator : AbstractValidator<CreateRoadmap>
{ public CreateRoadmapValidator() => RuleFor(x => x.Request).SetValidator(new SaveRoadmapRequestValidator()); }
public sealed class UpdateRoadmapValidator : AbstractValidator<UpdateRoadmap>
{ public UpdateRoadmapValidator() { RuleFor(x => x.RoadmapId).NotEmpty(); RuleFor(x => x.Request).SetValidator(new SaveRoadmapRequestValidator()); } }
public sealed class AddRoadmapStageValidator : AbstractValidator<AddRoadmapStage>
{
    public AddRoadmapStageValidator()
    { RuleFor(x => x.RoadmapId).NotEmpty(); RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(160); RuleFor(x => x.Request.Sequence).GreaterThan(0); }
}
public sealed class AddCourseToRoadmapValidator : AbstractValidator<AddCourseToRoadmap>
{
    public AddCourseToRoadmapValidator()
    { RuleFor(x => x.RoadmapId).NotEmpty(); RuleFor(x => x.Request.StageId).NotEmpty(); RuleFor(x => x.Request.CourseId).NotEmpty(); RuleFor(x => x.Request.Sequence).GreaterThan(0); }
}

public sealed class RoadmapHandler(IRoadmapRepository repository, ICourseRepository courses, IUnitOfWork unit,
    ICurrentUserService user, ISystemClock clock) :
    ICommandHandler<CreateRoadmap, Result<RoadmapResponse>>,
    ICommandHandler<UpdateRoadmap, Result<RoadmapResponse>>,
    ICommandHandler<PublishRoadmap, Result<RoadmapResponse>>,
    ICommandHandler<ArchiveRoadmap, Result<RoadmapResponse>>,
    ICommandHandler<AddRoadmapStage, Result<RoadmapResponse>>,
    ICommandHandler<UpdateRoadmapStage, Result<RoadmapResponse>>,
    ICommandHandler<DeleteRoadmapStage, Result<bool>>,
    ICommandHandler<ReorderRoadmapStages, Result<RoadmapResponse>>,
    ICommandHandler<AddCourseToRoadmap, Result<RoadmapResponse>>,
    ICommandHandler<RemoveCourseFromRoadmap, Result<bool>>,
    ICommandHandler<ReorderRoadmapCourses, Result<RoadmapResponse>>,
    ICommandHandler<MarkRoadmapCourseRequired, Result<RoadmapResponse>>,
    ICommandHandler<EnrolInRoadmap, Result<RoadmapResponse>>,
    ICommandHandler<WithdrawFromRoadmap, Result<RoadmapResponse>>,
    IQueryHandler<GetRoadmaps, Result<IReadOnlyList<RoadmapResponse>>>,
    IQueryHandler<GetRoadmapById, Result<RoadmapResponse>>,
    IQueryHandler<GetRoadmapEnrolments, Result<IReadOnlyList<RoadmapEnrollmentResponse>>>,
    IQueryHandler<BrowsePublishedRoadmaps, Result<IReadOnlyList<RoadmapResponse>>>,
    IQueryHandler<GetPublishedRoadmapDetails, Result<RoadmapResponse>>,
    IQueryHandler<GetMyRoadmaps, Result<IReadOnlyList<RoadmapResponse>>>,
    IQueryHandler<GetMyRoadmapProgress, Result<RoadmapResponse>>,
    IQueryHandler<GetRecommendedNextRoadmapCourse, Result<RoadmapItemResponse?>>
{
    public async Task<Result<RoadmapResponse>> HandleAsync(CreateRoadmap command, CancellationToken ct = default)
    {
        var denied = RequireAdmin<RoadmapResponse>(); if (denied is not null) return denied;
        if (await repository.SlugExistsAsync(command.Request.Slug, cancellationToken: ct)) return Conflict<RoadmapResponse>("Roadmap.DuplicateSlug", "A roadmap with this slug already exists.");
        var r = command.Request;
        var roadmap = Roadmap.Create(r.Title, r.Slug, r.Description, r.TargetRole, r.Difficulty, r.EstimatedHours, r.ThumbnailUrl, user.UserId!.Value);
        await repository.AddAsync(roadmap, ct); await unit.SaveChangesAsync(ct);
        return Result<RoadmapResponse>.Success(await MapAsync(roadmap, null, ct));
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(UpdateRoadmap command, CancellationToken ct = default)
    {
        var denied = RequireAdmin<RoadmapResponse>(); if (denied is not null) return denied;
        var roadmap = await repository.GetAsync(command.RoadmapId, cancellationToken: ct); if (roadmap is null) return NotFound<RoadmapResponse>(command.RoadmapId);
        if (await repository.SlugExistsAsync(command.Request.Slug, command.RoadmapId, ct)) return Conflict<RoadmapResponse>("Roadmap.DuplicateSlug", "A roadmap with this slug already exists.");
        var r = command.Request;
        if (!roadmap.TryUpdate(r.Title, r.Slug, r.Description, r.TargetRole, r.Difficulty, r.EstimatedHours, r.ThumbnailUrl)) return Invalid<RoadmapResponse>("Only a draft roadmap can be updated.");
        await unit.SaveChangesAsync(ct); return Result<RoadmapResponse>.Success(await MapAsync(roadmap, null, ct));
    }
    public Task<Result<RoadmapResponse>> HandleAsync(PublishRoadmap command, CancellationToken ct = default) =>
        Transition(command.RoadmapId, r => r.TryPublish(clock.UtcNow), "A roadmap requires at least one required course before publishing.", ct);
    public Task<Result<RoadmapResponse>> HandleAsync(ArchiveRoadmap command, CancellationToken ct = default) =>
        Transition(command.RoadmapId, r => r.TryArchive(), "Only a published roadmap can be archived.", ct);
    public async Task<Result<RoadmapResponse>> HandleAsync(AddRoadmapStage command, CancellationToken ct = default)
    {
        var loaded = await AdminRoadmap(command.RoadmapId, ct); if (!loaded.IsSuccess) return Result<RoadmapResponse>.Failure(loaded.Error!);
        var r = command.Request;
        var stage = loaded.Value!.AddStage(r.Name, r.Description, r.Sequence);
        if (stage is null) return Conflict<RoadmapResponse>("Roadmap.StageInvalid", "The stage is invalid or its order is already used.");
        await repository.AddStageAsync(stage, ct);
        await unit.SaveChangesAsync(ct); return Result<RoadmapResponse>.Success(await MapAsync(loaded.Value, null, ct));
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(UpdateRoadmapStage command, CancellationToken ct = default)
    {
        var loaded = await AdminRoadmap(command.RoadmapId, ct); if (!loaded.IsSuccess) return Result<RoadmapResponse>.Failure(loaded.Error!);
        if (!loaded.Value!.UpdateStage(command.StageId, command.Request.Name, command.Request.Description)) return Invalid<RoadmapResponse>("The stage could not be updated.");
        await unit.SaveChangesAsync(ct); return Result<RoadmapResponse>.Success(await MapAsync(loaded.Value, null, ct));
    }
    public async Task<Result<bool>> HandleAsync(DeleteRoadmapStage command, CancellationToken ct = default)
    {
        var loaded = await AdminRoadmap(command.RoadmapId, ct); if (!loaded.IsSuccess) return Result<bool>.Failure(loaded.Error!);
        if (!loaded.Value!.RemoveStage(command.StageId)) return Invalid<bool>("The stage could not be removed.");
        await unit.SaveChangesAsync(ct); return Result<bool>.Success(true);
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(ReorderRoadmapStages command, CancellationToken ct = default)
    {
        var loaded = await AdminRoadmap(command.RoadmapId, ct); if (!loaded.IsSuccess) return Result<RoadmapResponse>.Failure(loaded.Error!);
        if (!loaded.Value!.ReorderStages(command.Request.StageIds)) return Invalid<RoadmapResponse>("The stage order must contain every stage exactly once.");
        loaded.Value.PrepareStageSequenceUpdate();
        await unit.SaveChangesAsync(ct);
        loaded.Value.ReorderStages(command.Request.StageIds);
        await unit.SaveChangesAsync(ct); return Result<RoadmapResponse>.Success(await MapAsync(loaded.Value, null, ct));
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(AddCourseToRoadmap command, CancellationToken ct = default)
    {
        var loaded = await AdminRoadmap(command.RoadmapId, ct); if (!loaded.IsSuccess) return Result<RoadmapResponse>.Failure(loaded.Error!);
        if (!await repository.CourseExistsAsync(command.Request.CourseId, ct)) return NotFound<RoadmapResponse>(command.Request.CourseId, "Course");
        var r = command.Request;
        var item = loaded.Value!.AddCourse(r.StageId, r.CourseId, r.Sequence, r.IsRequired, r.EstimatedHoursOverride);
        if (item is null)
            return Conflict<RoadmapResponse>("Roadmap.CourseInvalid", "The course already exists in this roadmap or its order is already used.");
        await repository.AddItemAsync(item, ct);
        await unit.SaveChangesAsync(ct); return Result<RoadmapResponse>.Success(await MapAsync(loaded.Value, null, ct));
    }
    public async Task<Result<bool>> HandleAsync(RemoveCourseFromRoadmap command, CancellationToken ct = default)
    {
        var loaded = await AdminRoadmap(command.RoadmapId, ct); if (!loaded.IsSuccess) return Result<bool>.Failure(loaded.Error!);
        if (!loaded.Value!.RemoveCourse(command.CourseId)) return Invalid<bool>("The course could not be removed.");
        await unit.SaveChangesAsync(ct); return Result<bool>.Success(true);
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(ReorderRoadmapCourses command, CancellationToken ct = default)
    {
        var loaded = await AdminRoadmap(command.RoadmapId, ct); if (!loaded.IsSuccess) return Result<RoadmapResponse>.Failure(loaded.Error!);
        if (!loaded.Value!.ReorderCourses(command.Request.StageId, command.Request.CourseIds)) return Invalid<RoadmapResponse>("The course order must contain every course in the stage exactly once.");
        loaded.Value.PrepareCourseSequenceUpdate(command.Request.StageId);
        await unit.SaveChangesAsync(ct);
        loaded.Value.ReorderCourses(command.Request.StageId, command.Request.CourseIds);
        await unit.SaveChangesAsync(ct); return Result<RoadmapResponse>.Success(await MapAsync(loaded.Value, null, ct));
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(MarkRoadmapCourseRequired command, CancellationToken ct = default)
    {
        var loaded = await AdminRoadmap(command.RoadmapId, ct); if (!loaded.IsSuccess) return Result<RoadmapResponse>.Failure(loaded.Error!);
        if (!loaded.Value!.SetCourseRequirement(command.CourseId, command.Required)) return Invalid<RoadmapResponse>("The course requirement could not be changed.");
        await unit.SaveChangesAsync(ct); return Result<RoadmapResponse>.Success(await MapAsync(loaded.Value, null, ct));
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(EnrolInRoadmap command, CancellationToken ct = default)
    {
        var denied = RequireStudent<RoadmapResponse>(); if (denied is not null) return denied;
        var roadmap = await repository.GetAsync(command.RoadmapId, false, ct);
        if (roadmap is null) return NotFound<RoadmapResponse>(command.RoadmapId);
        if (roadmap.Status != RoadmapStatus.Published) return Conflict<RoadmapResponse>("Roadmap.NotAvailable", "Only published roadmaps accept enrolments.");
        var existing = await repository.GetEnrollmentAsync(roadmap.Id, user.UserId!.Value, cancellationToken: ct);
        if (existing is not null)
        {
            if (existing.Status != RoadmapEnrollmentStatus.Withdrawn) return Result<RoadmapResponse>.Success(await MapAsync(roadmap, existing, ct));
            return Conflict<RoadmapResponse>("Roadmap.EnrollmentWithdrawn", "A withdrawn roadmap enrolment cannot be reactivated.");
        }
        var enrollment = RoadmapEnrollment.Create(roadmap.Id, user.UserId.Value, clock.UtcNow);
        await repository.AddEnrollmentAsync(enrollment, ct); await unit.SaveChangesAsync(ct);
        return Result<RoadmapResponse>.Success(await MapAsync(roadmap, enrollment, ct));
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(WithdrawFromRoadmap command, CancellationToken ct = default)
    {
        var denied = RequireStudent<RoadmapResponse>(); if (denied is not null) return denied;
        var enrollment = await repository.GetEnrollmentAsync(command.RoadmapId, user.UserId!.Value, cancellationToken: ct);
        if (enrollment is null) return NotFound<RoadmapResponse>(command.RoadmapId, "RoadmapEnrollment");
        if (!enrollment.Withdraw()) return Conflict<RoadmapResponse>("Roadmap.EnrollmentInvalidState", "Only an active enrolment can be withdrawn.");
        await unit.SaveChangesAsync(ct);
        var roadmap = await repository.GetAsync(command.RoadmapId, false, ct);
        return Result<RoadmapResponse>.Success(await MapAsync(roadmap!, enrollment, ct));
    }
    public async Task<Result<IReadOnlyList<RoadmapResponse>>> HandleAsync(GetRoadmaps query, CancellationToken ct = default)
    {
        var denied = RequireAdmin<IReadOnlyList<RoadmapResponse>>(); if (denied is not null) return denied;
        var values = await repository.ListAsync(false, ct);
        return Result<IReadOnlyList<RoadmapResponse>>.Success(await MapMany(values, null, ct));
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(GetRoadmapById query, CancellationToken ct = default)
    {
        var denied = RequireAdmin<RoadmapResponse>(); if (denied is not null) return denied;
        var roadmap = await repository.GetAsync(query.RoadmapId, false, ct);
        return roadmap is null ? NotFound<RoadmapResponse>(query.RoadmapId) : Result<RoadmapResponse>.Success(await MapAsync(roadmap, null, ct));
    }
    public async Task<Result<IReadOnlyList<RoadmapEnrollmentResponse>>> HandleAsync(GetRoadmapEnrolments query, CancellationToken ct = default)
    {
        var denied = RequireAdmin<IReadOnlyList<RoadmapEnrollmentResponse>>(); if (denied is not null) return denied;
        var roadmap = await repository.GetAsync(query.RoadmapId, false, ct);
        if (roadmap is null) return NotFound<IReadOnlyList<RoadmapEnrollmentResponse>>(query.RoadmapId);
        var values = await repository.GetRoadmapEnrollmentsAsync(query.RoadmapId, ct);
        var result = new List<RoadmapEnrollmentResponse>();
        foreach (var enrollment in values)
        {
            var mapped = await MapAsync(roadmap, enrollment, ct);
            result.Add(new(enrollment.Id, enrollment.UserId, enrollment.Status.ToString(),
                enrollment.EnrolledAtUtc, enrollment.CompletedAtUtc, mapped.ProgressPercentage));
        }
        return Result<IReadOnlyList<RoadmapEnrollmentResponse>>.Success(result);
    }
    public async Task<Result<IReadOnlyList<RoadmapResponse>>> HandleAsync(BrowsePublishedRoadmaps query, CancellationToken ct = default)
    {
        var denied = RequireStudent<IReadOnlyList<RoadmapResponse>>(); if (denied is not null) return denied;
        var values = await repository.ListAsync(true, ct); return Result<IReadOnlyList<RoadmapResponse>>.Success(await MapMany(values, user.UserId, ct));
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(GetPublishedRoadmapDetails query, CancellationToken ct = default)
    {
        var denied = RequireStudent<RoadmapResponse>(); if (denied is not null) return denied;
        var roadmap = await repository.GetPublishedBySlugAsync(query.Slug, ct);
        if (roadmap is null) return NotFound<RoadmapResponse>(query.Slug);
        var enrollment = await repository.GetEnrollmentAsync(roadmap.Id, user.UserId!.Value, false, ct);
        return Result<RoadmapResponse>.Success(await MapAsync(roadmap, enrollment, ct));
    }
    public async Task<Result<IReadOnlyList<RoadmapResponse>>> HandleAsync(GetMyRoadmaps query, CancellationToken ct = default)
    {
        var denied = RequireStudent<IReadOnlyList<RoadmapResponse>>(); if (denied is not null) return denied;
        var enrollments = await repository.GetUserEnrollmentsAsync(user.UserId!.Value, ct);
        var result = new List<RoadmapResponse>();
        foreach (var enrollment in enrollments)
        {
            var roadmap = await repository.GetAsync(enrollment.RoadmapId, false, ct);
            if (roadmap is not null) result.Add(await MapAsync(roadmap, enrollment, ct));
        }
        return Result<IReadOnlyList<RoadmapResponse>>.Success(result);
    }
    public async Task<Result<RoadmapResponse>> HandleAsync(GetMyRoadmapProgress query, CancellationToken ct = default)
    {
        var denied = RequireStudent<RoadmapResponse>(); if (denied is not null) return denied;
        var enrollment = await repository.GetEnrollmentAsync(query.RoadmapId, user.UserId!.Value, cancellationToken: ct);
        if (enrollment is null) return NotFound<RoadmapResponse>(query.RoadmapId, "RoadmapEnrollment");
        var roadmap = await repository.GetAsync(query.RoadmapId, false, ct);
        if (roadmap is null) return NotFound<RoadmapResponse>(query.RoadmapId);
        var response = await MapAsync(roadmap, enrollment, ct);
        if (response.ProgressPercentage == 100 && enrollment.Status == RoadmapEnrollmentStatus.Active)
        { enrollment.SynchronizeCompletion(true, clock.UtcNow); await unit.SaveChangesAsync(ct); response = await MapAsync(roadmap, enrollment, ct); }
        return Result<RoadmapResponse>.Success(response);
    }
    public async Task<Result<RoadmapItemResponse?>> HandleAsync(GetRecommendedNextRoadmapCourse query, CancellationToken ct = default)
    {
        var result = await HandleAsync(new GetMyRoadmapProgress(query.RoadmapId), ct);
        return result.IsSuccess ? Result<RoadmapItemResponse?>.Success(result.Value!.NextCourse) : Result<RoadmapItemResponse?>.Failure(result.Error!);
    }
    private async Task<Result<RoadmapResponse>> Transition(Guid id, Func<Roadmap, bool> action, string message, CancellationToken ct)
    {
        var loaded = await AdminRoadmap(id, ct); if (!loaded.IsSuccess) return Result<RoadmapResponse>.Failure(loaded.Error!);
        if (!action(loaded.Value!)) return Conflict<RoadmapResponse>("Roadmap.InvalidState", message);
        await unit.SaveChangesAsync(ct); return Result<RoadmapResponse>.Success(await MapAsync(loaded.Value!, null, ct));
    }
    private async Task<Result<Roadmap>> AdminRoadmap(Guid id, CancellationToken ct)
    {
        var denied = RequireAdmin<Roadmap>(); if (denied is not null) return denied;
        var roadmap = await repository.GetAsync(id, cancellationToken: ct);
        return roadmap is null ? NotFound<Roadmap>(id) : Result<Roadmap>.Success(roadmap);
    }
    private async Task<IReadOnlyList<RoadmapResponse>> MapMany(IReadOnlyList<Roadmap> values, Guid? learner, CancellationToken ct)
    {
        var result = new List<RoadmapResponse>();
        foreach (var roadmap in values)
        {
            var enrollment = learner.HasValue ? await repository.GetEnrollmentAsync(roadmap.Id, learner.Value, false, ct) : null;
            result.Add(await MapAsync(roadmap, enrollment, ct));
        }
        return result;
    }
    private async Task<RoadmapResponse> MapAsync(Roadmap roadmap, RoadmapEnrollment? enrollment, CancellationToken ct)
    {
        var courseIds = roadmap.Items.Select(x => x.CourseId).ToArray();
        var courseValues = await courses.GetByIdsReadOnlyAsync(courseIds, ct);
        IReadOnlySet<Guid> completed = enrollment is null ? new HashSet<Guid>() :
            await repository.GetCompletedCourseIdsAsync(enrollment.UserId, courseIds, ct);
        var stages = roadmap.Stages.OrderBy(x => x.Sequence).Select(stage =>
        {
            var items = roadmap.Items.Where(x => x.RoadmapStageId == stage.Id).OrderBy(x => x.Sequence)
                .Select(item =>
                {
                    var course = courseValues.SingleOrDefault(x => x.Id == item.CourseId);
                    return new RoadmapItemResponse(item.Id, item.CourseId, course?.Title ?? "Unavailable course",
                        course?.Slug ?? string.Empty, item.Sequence, item.IsRequired, item.EstimatedHoursOverride,
                        completed.Contains(item.CourseId));
                }).ToArray();
            return new RoadmapStageResponse(stage.Id, stage.Name, stage.Description, stage.Sequence, items,
                items.Where(x => x.IsRequired).All(x => x.IsCompleted));
        }).ToArray();
        var required = stages.SelectMany(x => x.Courses).Where(x => x.IsRequired).ToArray();
        var completedRequired = required.Count(x => x.IsCompleted);
        var percent = required.Length == 0 ? 0 : (int)Math.Round(completedRequired * 100m / required.Length);
        var next = stages.SelectMany(x => x.Courses).FirstOrDefault(x => x.IsRequired && !x.IsCompleted)
            ?? stages.SelectMany(x => x.Courses).FirstOrDefault(x => !x.IsCompleted);
        var currentStage = next is null ? stages.LastOrDefault()?.Name :
            stages.FirstOrDefault(x => x.Courses.Any(c => c.Id == next.Id))?.Name;
        var enrollmentCount = await repository.CountEnrollmentsAsync(roadmap.Id, ct);
        return new(roadmap.Id, roadmap.Title, roadmap.Slug, roadmap.Description, roadmap.TargetRole,
            roadmap.Difficulty, roadmap.EstimatedHours, roadmap.Status.ToString(), roadmap.ThumbnailUrl,
            roadmap.PublishedAtUtc, stages.Length, courseIds.Length, required.Length, enrollmentCount, percent,
            completedRequired, currentStage, next, stages, enrollment?.Status.ToString());
    }
    private Result<T>? RequireAdmin<T>() => user.IsAuthenticated && user.HasRole(ApplicationRoles.Administrator)
        ? null : Result<T>.Failure(user.IsAuthenticated ? Errors.Authorization.Forbidden() : Errors.Authentication.Unauthorized());
    private Result<T>? RequireStudent<T>() => user.IsAuthenticated && (user.HasRole(ApplicationRoles.Student) || user.HasRole(ApplicationRoles.Administrator))
        ? null : Result<T>.Failure(user.IsAuthenticated ? Errors.Authorization.Forbidden() : Errors.Authentication.Unauthorized());
    private static Result<T> NotFound<T>(object id, string entity = "Roadmap") => Result<T>.Failure(Errors.Common.NotFound(entity, id));
    private static Result<T> Invalid<T>(string message) => Result<T>.Failure(new Error("Roadmap.Invalid", message, ErrorType.Validation));
    private static Result<T> Conflict<T>(string code, string message) => Result<T>.Failure(new Error(code, message, ErrorType.Conflict));
}
