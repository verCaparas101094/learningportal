using LearningPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
#pragma warning disable CS1591

namespace LearningPortal.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260725152615_AddLearningRoadmaps")]
public sealed class AddLearningRoadmaps : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE [Roadmaps] (
              [Id] uniqueidentifier NOT NULL, [Title] nvarchar(200) NOT NULL, [Slug] nvarchar(200) NOT NULL,
              [Description] nvarchar(max) NOT NULL, [TargetRole] nvarchar(120) NOT NULL,
              [Difficulty] nvarchar(80) NOT NULL, [EstimatedHours] decimal(8,2) NOT NULL,
              [Status] nvarchar(20) NOT NULL, [ThumbnailUrl] nvarchar(2048) NULL,
              [PublishedAtUtc] datetimeoffset NULL, [CreatedByUserId] uniqueidentifier NOT NULL,
              [CreatedAtUtc] datetimeoffset(0) NOT NULL, [CreatedBy] uniqueidentifier NULL,
              [UpdatedAtUtc] datetimeoffset(0) NULL, [UpdatedBy] uniqueidentifier NULL,
              [RowVersion] rowversion NOT NULL, CONSTRAINT [PK_Roadmaps] PRIMARY KEY ([Id]),
              CONSTRAINT [FK_Roadmaps_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]));
            CREATE TABLE [RoadmapEnrollments] (
              [Id] uniqueidentifier NOT NULL, [RoadmapId] uniqueidentifier NOT NULL, [UserId] uniqueidentifier NOT NULL,
              [Status] nvarchar(20) NOT NULL, [EnrolledAtUtc] datetimeoffset NOT NULL, [CompletedAtUtc] datetimeoffset NULL,
              [CreatedAtUtc] datetimeoffset(0) NOT NULL, [CreatedBy] uniqueidentifier NULL,
              [UpdatedAtUtc] datetimeoffset(0) NULL, [UpdatedBy] uniqueidentifier NULL, [RowVersion] rowversion NOT NULL,
              CONSTRAINT [PK_RoadmapEnrollments] PRIMARY KEY ([Id]),
              CONSTRAINT [FK_RoadmapEnrollments_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
              CONSTRAINT [FK_RoadmapEnrollments_Roadmaps_RoadmapId] FOREIGN KEY ([RoadmapId]) REFERENCES [Roadmaps] ([Id]));
            CREATE TABLE [RoadmapStages] (
              [Id] uniqueidentifier NOT NULL, [RoadmapId] uniqueidentifier NOT NULL, [Name] nvarchar(160) NOT NULL,
              [Description] nvarchar(2000) NOT NULL, [Sequence] int NOT NULL, CONSTRAINT [PK_RoadmapStages] PRIMARY KEY ([Id]),
              CONSTRAINT [FK_RoadmapStages_Roadmaps_RoadmapId] FOREIGN KEY ([RoadmapId]) REFERENCES [Roadmaps] ([Id]) ON DELETE CASCADE);
            CREATE TABLE [RoadmapItems] (
              [Id] uniqueidentifier NOT NULL, [RoadmapId] uniqueidentifier NOT NULL, [RoadmapStageId] uniqueidentifier NOT NULL,
              [CourseId] uniqueidentifier NOT NULL, [Sequence] int NOT NULL, [IsRequired] bit NOT NULL,
              [EstimatedHoursOverride] decimal(8,2) NULL, CONSTRAINT [PK_RoadmapItems] PRIMARY KEY ([Id]),
              CONSTRAINT [FK_RoadmapItems_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([Id]),
              CONSTRAINT [FK_RoadmapItems_RoadmapStages_RoadmapStageId] FOREIGN KEY ([RoadmapStageId]) REFERENCES [RoadmapStages] ([Id]),
              CONSTRAINT [FK_RoadmapItems_Roadmaps_RoadmapId] FOREIGN KEY ([RoadmapId]) REFERENCES [Roadmaps] ([Id]) ON DELETE CASCADE);
            CREATE INDEX [IX_RoadmapEnrollments_UserId_Status] ON [RoadmapEnrollments] ([UserId], [Status]);
            CREATE UNIQUE INDEX [UX_RoadmapEnrollments_RoadmapId_UserId] ON [RoadmapEnrollments] ([RoadmapId], [UserId]);
            CREATE INDEX [IX_RoadmapItems_CourseId] ON [RoadmapItems] ([CourseId]);
            CREATE UNIQUE INDEX [UX_RoadmapItems_RoadmapId_CourseId] ON [RoadmapItems] ([RoadmapId], [CourseId]);
            CREATE UNIQUE INDEX [UX_RoadmapItems_StageId_Sequence] ON [RoadmapItems] ([RoadmapStageId], [Sequence]);
            CREATE INDEX [IX_Roadmaps_CreatedByUserId] ON [Roadmaps] ([CreatedByUserId]);
            CREATE INDEX [IX_Roadmaps_Status_TargetRole] ON [Roadmaps] ([Status], [TargetRole]);
            CREATE UNIQUE INDEX [UX_Roadmaps_Slug] ON [Roadmaps] ([Slug]);
            CREATE UNIQUE INDEX [UX_RoadmapStages_RoadmapId_Sequence] ON [RoadmapStages] ([RoadmapId], [Sequence]);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TABLE [RoadmapItems];
            DROP TABLE [RoadmapEnrollments];
            DROP TABLE [RoadmapStages];
            DROP TABLE [Roadmaps];
            """);
    }
}
