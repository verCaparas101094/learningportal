#pragma warning disable CS1591
using LearningPortal.Domain.Common;
using LearningPortal.Domain.Courses;

namespace LearningPortal.Domain.Roadmaps;

public sealed class Roadmap : AuditableEntity
{
    private readonly List<RoadmapStage> _stages = [];
    private readonly List<RoadmapItem> _items = [];
    private Roadmap() { }
    private Roadmap(string title, string slug, string description, string targetRole, string difficulty,
        decimal estimatedHours, string? thumbnailUrl, Guid createdByUserId)
    {
        Title = title; Slug = slug; Description = description; TargetRole = targetRole;
        Difficulty = difficulty; EstimatedHours = estimatedHours; ThumbnailUrl = thumbnailUrl;
        CreatedByUserId = createdByUserId; Status = RoadmapStatus.Draft;
    }

    public string Title { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string TargetRole { get; private set; } = string.Empty;
    public string Difficulty { get; private set; } = string.Empty;
    public decimal EstimatedHours { get; private set; }
    public RoadmapStatus Status { get; private set; }
    public string? ThumbnailUrl { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public IReadOnlyCollection<RoadmapStage> Stages => _stages;
    public IReadOnlyCollection<RoadmapItem> Items => _items;

    public static Roadmap Create(string title, string slug, string description, string targetRole,
        string difficulty, decimal estimatedHours, string? thumbnailUrl, Guid createdByUserId)
    {
        Validate(title, description, targetRole, difficulty, estimatedHours, createdByUserId);
        var normalizedSlug = SlugNormalizer.Normalize(slug);
        if (string.IsNullOrWhiteSpace(normalizedSlug) || normalizedSlug.Length > 200)
            throw new ArgumentException("A valid roadmap slug is required.", nameof(slug));
        return new(title.Trim(), normalizedSlug, description.Trim(), targetRole.Trim(), difficulty.Trim(),
            estimatedHours, Normalize(thumbnailUrl), createdByUserId);
    }

    public bool TryUpdate(string title, string slug, string description, string targetRole,
        string difficulty, decimal estimatedHours, string? thumbnailUrl)
    {
        if (Status != RoadmapStatus.Draft) return false;
        try
        {
            Validate(title, description, targetRole, difficulty, estimatedHours, CreatedByUserId);
            var normalized = SlugNormalizer.Normalize(slug);
            if (normalized.Length is 0 or > 200) return false;
            Title = title.Trim(); Slug = normalized; Description = description.Trim();
            TargetRole = targetRole.Trim(); Difficulty = difficulty.Trim();
            EstimatedHours = estimatedHours; ThumbnailUrl = Normalize(thumbnailUrl);
            return true;
        }
        catch (ArgumentException) { return false; }
    }

    public RoadmapStage? AddStage(string name, string description, int sequence)
    {
        if (Status != RoadmapStatus.Draft || string.IsNullOrWhiteSpace(name) || sequence < 1
            || _stages.Any(stage => stage.Sequence == sequence)) return null;
        var stage = RoadmapStage.Create(Id, name, description, sequence);
        _stages.Add(stage); return stage;
    }

    public bool UpdateStage(Guid stageId, string name, string description)
    {
        var stage = _stages.SingleOrDefault(value => value.Id == stageId);
        return Status == RoadmapStatus.Draft && stage is not null && stage.TryUpdate(name, description);
    }

    public bool RemoveStage(Guid stageId)
    {
        var stage = _stages.SingleOrDefault(value => value.Id == stageId);
        if (Status != RoadmapStatus.Draft || stage is null) return false;
        _items.RemoveAll(item => item.RoadmapStageId == stageId);
        _stages.Remove(stage); ResequenceStages(); return true;
    }

    public bool ReorderStages(IReadOnlyList<Guid> stageIds)
    {
        if (Status != RoadmapStatus.Draft || stageIds.Count != _stages.Count
            || stageIds.Distinct().Count() != stageIds.Count
            || stageIds.Any(id => _stages.All(stage => stage.Id != id))) return false;
        for (var index = 0; index < stageIds.Count; index++)
            _stages.Single(stage => stage.Id == stageIds[index]).SetSequence(index + 1);
        return true;
    }

    public void PrepareStageSequenceUpdate()
    {
        foreach (var stage in _stages) stage.SetSequence(-Math.Abs(stage.Sequence));
    }

    public RoadmapItem? AddCourse(Guid stageId, Guid courseId, int sequence, bool isRequired,
        decimal? estimatedHoursOverride)
    {
        if (Status != RoadmapStatus.Draft || courseId == Guid.Empty || estimatedHoursOverride < 0
            || _stages.All(stage => stage.Id != stageId) || _items.Any(item => item.CourseId == courseId)
            || _items.Any(item => item.RoadmapStageId == stageId && item.Sequence == sequence)) return null;
        var item = RoadmapItem.Create(Id, stageId, courseId, sequence, isRequired, estimatedHoursOverride);
        _items.Add(item); return item;
    }

    public bool RemoveCourse(Guid courseId)
    {
        var item = _items.SingleOrDefault(value => value.CourseId == courseId);
        if (Status != RoadmapStatus.Draft || item is null) return false;
        _items.Remove(item); ResequenceItems(item.RoadmapStageId); return true;
    }

    public bool SetCourseRequirement(Guid courseId, bool required)
    {
        var item = _items.SingleOrDefault(value => value.CourseId == courseId);
        if (Status != RoadmapStatus.Draft || item is null) return false;
        item.SetRequired(required); return true;
    }

    public bool ReorderCourses(Guid stageId, IReadOnlyList<Guid> courseIds)
    {
        var items = _items.Where(item => item.RoadmapStageId == stageId).ToArray();
        if (Status != RoadmapStatus.Draft || courseIds.Count != items.Length
            || courseIds.Distinct().Count() != courseIds.Count
            || courseIds.Any(id => items.All(item => item.CourseId != id))) return false;
        for (var index = 0; index < courseIds.Count; index++)
            items.Single(item => item.CourseId == courseIds[index]).SetSequence(index + 1);
        return true;
    }

    public void PrepareCourseSequenceUpdate(Guid stageId)
    {
        foreach (var item in _items.Where(value => value.RoadmapStageId == stageId))
            item.SetSequence(-Math.Abs(item.Sequence));
    }

    public bool TryPublish(DateTimeOffset now)
    {
        if (Status == RoadmapStatus.Published) return true;
        if (Status != RoadmapStatus.Draft || !_items.Any(item => item.IsRequired)) return false;
        Status = RoadmapStatus.Published; PublishedAtUtc = now; return true;
    }

    public bool TryArchive()
    {
        if (Status == RoadmapStatus.Archived) return true;
        if (Status != RoadmapStatus.Published) return false;
        Status = RoadmapStatus.Archived; return true;
    }

    private void ResequenceStages()
    {
        var index = 1;
        foreach (var stage in _stages.OrderBy(value => value.Sequence)) stage.SetSequence(index++);
    }
    private void ResequenceItems(Guid stageId)
    {
        var index = 1;
        foreach (var item in _items.Where(value => value.RoadmapStageId == stageId).OrderBy(value => value.Sequence))
            item.SetSequence(index++);
    }
    private static void Validate(string title, string description, string role, string difficulty,
        decimal hours, Guid userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(role);
        ArgumentException.ThrowIfNullOrWhiteSpace(difficulty);
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        if (title.Trim().Length > 200 || description.Length > 5000 || role.Trim().Length > 120
            || difficulty.Trim().Length > 80 || hours is < 0 or > 10000) throw new ArgumentException("Invalid roadmap values.");
    }
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class RoadmapStage : Entity
{
    private RoadmapStage() { }
    private RoadmapStage(Guid roadmapId, string name, string description, int sequence)
    { RoadmapId = roadmapId; Name = name; Description = description; Sequence = sequence; }
    public Guid RoadmapId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int Sequence { get; private set; }
    internal static RoadmapStage Create(Guid roadmapId, string name, string description, int sequence) =>
        new(roadmapId, name.Trim(), description.Trim(), sequence);
    internal bool TryUpdate(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 160 || description.Length > 2000) return false;
        Name = name.Trim(); Description = description.Trim(); return true;
    }
    internal void SetSequence(int sequence) => Sequence = sequence;
}

public sealed class RoadmapItem : Entity
{
    private RoadmapItem() { }
    private RoadmapItem(Guid roadmapId, Guid stageId, Guid courseId, int sequence, bool required, decimal? hours)
    { RoadmapId = roadmapId; RoadmapStageId = stageId; CourseId = courseId; Sequence = sequence; IsRequired = required; EstimatedHoursOverride = hours; }
    public Guid RoadmapId { get; private set; }
    public Guid RoadmapStageId { get; private set; }
    public Guid CourseId { get; private set; }
    public int Sequence { get; private set; }
    public bool IsRequired { get; private set; }
    public decimal? EstimatedHoursOverride { get; private set; }
    internal static RoadmapItem Create(Guid roadmapId, Guid stageId, Guid courseId, int sequence, bool required, decimal? hours) =>
        new(roadmapId, stageId, courseId, sequence, required, hours);
    internal void SetSequence(int sequence) => Sequence = sequence;
    internal void SetRequired(bool required) => IsRequired = required;
}
