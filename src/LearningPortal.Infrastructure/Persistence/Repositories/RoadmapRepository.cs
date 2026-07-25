#pragma warning disable CS1591
using LearningPortal.Domain.Enrollments;
using LearningPortal.Domain.Learning;
using LearningPortal.Domain.Lessons;
using LearningPortal.Domain.Repositories;
using LearningPortal.Domain.Roadmaps;
using Microsoft.EntityFrameworkCore;

namespace LearningPortal.Infrastructure.Persistence.Repositories;

public sealed class RoadmapRepository(ApplicationDbContext db) : IRoadmapRepository
{
    public Task<Roadmap?> GetAsync(Guid id, bool tracking = true, CancellationToken cancellationToken = default)
    {
        var query = db.Roadmaps.Include(x => x.Stages).Include(x => x.Items).AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    }
    public Task<Roadmap?> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        db.Roadmaps.AsNoTracking().Include(x => x.Stages).Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Slug == slug && x.Status == RoadmapStatus.Published, cancellationToken);
    public async Task<IReadOnlyList<Roadmap>> ListAsync(bool publishedOnly, CancellationToken cancellationToken = default) =>
        await db.Roadmaps.AsNoTracking().Include(x => x.Stages).Include(x => x.Items)
            .Where(x => !publishedOnly || x.Status == RoadmapStatus.Published)
            .OrderBy(x => x.Title).ToListAsync(cancellationToken);
    public Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default) =>
        db.Roadmaps.AnyAsync(x => x.Slug == slug && (!exceptId.HasValue || x.Id != exceptId), cancellationToken);
    public Task<bool> CourseExistsAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        db.Courses.AnyAsync(x => x.Id == courseId, cancellationToken);
    public async Task AddAsync(Roadmap roadmap, CancellationToken cancellationToken = default) =>
        await db.Roadmaps.AddAsync(roadmap, cancellationToken);
    public async Task AddStageAsync(RoadmapStage stage, CancellationToken cancellationToken = default) =>
        await db.RoadmapStages.AddAsync(stage, cancellationToken);
    public async Task AddItemAsync(RoadmapItem item, CancellationToken cancellationToken = default) =>
        await db.RoadmapItems.AddAsync(item, cancellationToken);
    public Task<RoadmapEnrollment?> GetEnrollmentAsync(Guid roadmapId, Guid userId, bool tracking = true,
        CancellationToken cancellationToken = default)
    {
        var query = db.RoadmapEnrollments.AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.RoadmapId == roadmapId && x.UserId == userId, cancellationToken);
    }
    public async Task<IReadOnlyList<RoadmapEnrollment>> GetUserEnrollmentsAsync(Guid userId,
        CancellationToken cancellationToken = default) =>
        await db.RoadmapEnrollments.AsNoTracking().Where(x => x.UserId == userId)
            .OrderByDescending(x => x.EnrolledAtUtc).ToListAsync(cancellationToken);
    public async Task<IReadOnlyList<RoadmapEnrollment>> GetRoadmapEnrollmentsAsync(Guid roadmapId,
        CancellationToken cancellationToken = default) =>
        await db.RoadmapEnrollments.AsNoTracking().Where(x => x.RoadmapId == roadmapId)
            .OrderByDescending(x => x.EnrolledAtUtc).ToListAsync(cancellationToken);
    public Task<int> CountEnrollmentsAsync(Guid roadmapId, CancellationToken cancellationToken = default) =>
        db.RoadmapEnrollments.CountAsync(x => x.RoadmapId == roadmapId, cancellationToken);
    public async Task AddEnrollmentAsync(RoadmapEnrollment enrollment, CancellationToken cancellationToken = default) =>
        await db.RoadmapEnrollments.AddAsync(enrollment, cancellationToken);
    public async Task<IReadOnlyList<RoadmapEnrollment>> GetActiveEnrollmentsContainingCourseAsync(
        Guid userId, Guid courseId, CancellationToken cancellationToken = default)
    {
        var roadmapIds = db.RoadmapItems.Where(x => x.CourseId == courseId).Select(x => x.RoadmapId);
        return await db.RoadmapEnrollments
            .Where(x => x.UserId == userId && x.Status == RoadmapEnrollmentStatus.Active
                && roadmapIds.Contains(x.RoadmapId))
            .ToListAsync(cancellationToken);
    }
    public async Task<IReadOnlySet<Guid>> GetCompletedCourseIdsAsync(Guid userId, IReadOnlyCollection<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var completed = await db.Enrollments.AsNoTracking()
            .Where(x => x.StudentId == userId && courseIds.Contains(x.CourseId) && x.Status == EnrollmentStatus.Completed)
            .Select(x => x.CourseId).Distinct().ToListAsync(cancellationToken);
        return completed.ToHashSet();
    }
}
