#pragma warning disable CS1591
using LearningPortal.Domain.Roadmaps;

namespace LearningPortal.Domain.Repositories;

public interface IRoadmapRepository
{
    Task<Roadmap?> GetAsync(Guid id, bool tracking = true, CancellationToken cancellationToken = default);
    Task<Roadmap?> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Roadmap>> ListAsync(bool publishedOnly, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default);
    Task<bool> CourseExistsAsync(Guid courseId, CancellationToken cancellationToken = default);
    Task AddAsync(Roadmap roadmap, CancellationToken cancellationToken = default);
    Task AddStageAsync(RoadmapStage stage, CancellationToken cancellationToken = default);
    Task AddItemAsync(RoadmapItem item, CancellationToken cancellationToken = default);
    Task<RoadmapEnrollment?> GetEnrollmentAsync(Guid roadmapId, Guid userId, bool tracking = true, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoadmapEnrollment>> GetUserEnrollmentsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoadmapEnrollment>> GetRoadmapEnrollmentsAsync(Guid roadmapId, CancellationToken cancellationToken = default);
    Task<int> CountEnrollmentsAsync(Guid roadmapId, CancellationToken cancellationToken = default);
    Task AddEnrollmentAsync(RoadmapEnrollment enrollment, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoadmapEnrollment>> GetActiveEnrollmentsContainingCourseAsync(
        Guid userId, Guid courseId, CancellationToken cancellationToken = default);
    Task<IReadOnlySet<Guid>> GetCompletedCourseIdsAsync(Guid userId, IReadOnlyCollection<Guid> courseIds, CancellationToken cancellationToken = default);
}
