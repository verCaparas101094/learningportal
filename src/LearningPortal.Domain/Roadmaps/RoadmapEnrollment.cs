#pragma warning disable CS1591
using LearningPortal.Domain.Common;

namespace LearningPortal.Domain.Roadmaps;

public sealed class RoadmapEnrollment : AuditableEntity
{
    private RoadmapEnrollment() { }
    private RoadmapEnrollment(Guid roadmapId, Guid userId, DateTimeOffset now)
    { RoadmapId = roadmapId; UserId = userId; EnrolledAtUtc = now; Status = RoadmapEnrollmentStatus.Active; }
    public Guid RoadmapId { get; private set; }
    public Guid UserId { get; private set; }
    public RoadmapEnrollmentStatus Status { get; private set; }
    public DateTimeOffset EnrolledAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public static RoadmapEnrollment Create(Guid roadmapId, Guid userId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(roadmapId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        return new(roadmapId, userId, now);
    }
    public void SynchronizeCompletion(bool completed, DateTimeOffset now)
    {
        if (Status == RoadmapEnrollmentStatus.Withdrawn || !completed) return;
        Status = RoadmapEnrollmentStatus.Completed; CompletedAtUtc ??= now;
    }
    public bool Withdraw()
    {
        if (Status != RoadmapEnrollmentStatus.Active) return false;
        Status = RoadmapEnrollmentStatus.Withdrawn; return true;
    }
}
