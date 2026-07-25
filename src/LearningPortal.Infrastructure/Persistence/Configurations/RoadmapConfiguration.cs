#pragma warning disable CS1591
using LearningPortal.Domain.Courses;
using LearningPortal.Domain.Roadmaps;
using LearningPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LearningPortal.Infrastructure.Persistence.Configurations;

public sealed class RoadmapConfiguration : IEntityTypeConfiguration<Roadmap>
{
    public const string SlugIndex = "UX_Roadmaps_Slug";
    public void Configure(EntityTypeBuilder<Roadmap> builder)
    {
        builder.ToTable("Roadmaps"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(5000).IsRequired();
        builder.Property(x => x.TargetRole).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Difficulty).HasMaxLength(80).IsRequired();
        builder.Property(x => x.EstimatedHours).HasPrecision(8, 2);
        builder.Property(x => x.ThumbnailUrl).HasMaxLength(2048);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        builder.HasIndex(x => x.Slug).IsUnique().HasDatabaseName(SlugIndex);
        builder.HasIndex(x => new { x.Status, x.TargetRole });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Stages).WithOne().HasForeignKey(x => x.RoadmapId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.RoadmapId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Stages).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class RoadmapStageConfiguration : IEntityTypeConfiguration<RoadmapStage>
{
    public void Configure(EntityTypeBuilder<RoadmapStage> builder)
    {
        builder.ToTable("RoadmapStages"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => new { x.RoadmapId, x.Sequence }).IsUnique()
            .HasDatabaseName("UX_RoadmapStages_RoadmapId_Sequence");
    }
}

public sealed class RoadmapItemConfiguration : IEntityTypeConfiguration<RoadmapItem>
{
    public void Configure(EntityTypeBuilder<RoadmapItem> builder)
    {
        builder.ToTable("RoadmapItems"); builder.HasKey(x => x.Id);
        builder.Property(x => x.EstimatedHoursOverride).HasPrecision(8, 2);
        builder.HasOne<RoadmapStage>().WithMany().HasForeignKey(x => x.RoadmapStageId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.RoadmapId, x.CourseId }).IsUnique()
            .HasDatabaseName("UX_RoadmapItems_RoadmapId_CourseId");
        builder.HasIndex(x => new { x.RoadmapStageId, x.Sequence }).IsUnique()
            .HasDatabaseName("UX_RoadmapItems_StageId_Sequence");
    }
}

public sealed class RoadmapEnrollmentConfiguration : IEntityTypeConfiguration<RoadmapEnrollment>
{
    public void Configure(EntityTypeBuilder<RoadmapEnrollment> builder)
    {
        builder.ToTable("RoadmapEnrollments"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        builder.HasOne<Roadmap>().WithMany().HasForeignKey(x => x.RoadmapId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.RoadmapId, x.UserId }).IsUnique()
            .HasDatabaseName("UX_RoadmapEnrollments_RoadmapId_UserId");
        builder.HasIndex(x => new { x.UserId, x.Status });
    }
}
