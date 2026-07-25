#pragma warning disable CS1591
namespace LearningPortal.Shared.InstructorEligibility;

public sealed record SkillResponse(Guid Id, string Name, string Slug, string? Description, bool IsActive);
public sealed record CreateSkillRequest(string Name, string? Description);
public sealed record AssignUserSkillRequest(Guid UserId, Guid SkillId);
public sealed record InstructorEligibilityResponse(
    Guid UserId,
    Guid SkillId,
    string SkillName,
    bool IsEligible,
    decimal BestPercentage,
    DateTimeOffset QualifiedAtUtc,
    Guid? QualifyingQuizId,
    Guid? QualifyingCourseId);
public sealed record EligibleInstructorResponse(
    Guid UserId, string DisplayName, Guid SkillId, decimal BestPercentage, DateTimeOffset QualifiedAtUtc);
public sealed record AssignCourseInstructorRequest(Guid InstructorId, string? RowVersion = null);
