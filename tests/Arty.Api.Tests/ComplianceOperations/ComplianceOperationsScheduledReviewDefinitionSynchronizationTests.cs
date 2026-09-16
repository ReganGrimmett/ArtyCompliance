using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

using Arty.Application.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewDefinitionSynchronizationTests
{
    [Fact]
    public async Task Synchronize_creates_versions_and_cursor()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var templateId =
            Guid.NewGuid();

        var scheduleId =
            Guid.NewGuid();

        var anchor =
            Utc(
                2026,
                9,
                1,
                13);

        await SeedAsync(
            db,
            organizationId,
            Template(
                templateId,
                anchor),
            Schedule(
                scheduleId,
                templateId,
                anchor),
            version:
                4);

        var result =
            await new
                ComplianceOperationsScheduledReviewDefinitionSynchronizationService()
                .SynchronizeAsync(
                    db,
                    organizationId,
                    Utc(
                        2026,
                        9,
                        16,
                        16));

        Assert.Equal(
            1,
            result.TemplateVersionsCreated);

        Assert.Equal(
            1,
            result.ScheduleVersionsCreated);

        Assert.Equal(
            1,
            result.CursorsCreated);

        var templateVersion =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReviewTemplateVersion>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            4,
            templateVersion.SourceSettingsVersion);

        Assert.Equal(
            7,
            templateVersion.DueAfterDays);

        var scheduleVersion =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReviewScheduleVersion>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            7,
            scheduleVersion.DueAfterDays);

        Assert.Equal(
            "{\"userTypes\":[\"Guest\"]}",
            scheduleVersion.ScopeFilterJson);

        var cursor =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReviewScheduleCursor>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            anchor,
            cursor.NextOccurrenceAtUtc);

        Assert.Equal(
            scheduleVersion.Id,
            cursor.CurrentScheduleVersionId);
    }

    [Fact]
    public async Task Repeated_synchronization_is_idempotent()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var templateId =
            Guid.NewGuid();

        var scheduleId =
            Guid.NewGuid();

        var anchor =
            Utc(
                2026,
                9,
                1,
                13);

        await SeedAsync(
            db,
            organizationId,
            Template(
                templateId,
                anchor),
            Schedule(
                scheduleId,
                templateId,
                anchor),
            version:
                1);

        var service =
            new ComplianceOperationsScheduledReviewDefinitionSynchronizationService();

        _ =
            await service.SynchronizeAsync(
                db,
                organizationId,
                Utc(
                    2026,
                    9,
                    16,
                    16));

        db.ChangeTracker.Clear();

        var second =
            await service.SynchronizeAsync(
                db,
                organizationId,
                Utc(
                    2026,
                    9,
                    16,
                    17));

        Assert.Equal(
            0,
            second.TemplateVersionsCreated);

        Assert.Equal(
            0,
            second.ScheduleVersionsCreated);

        Assert.Equal(
            0,
            second.CursorsCreated);

        Assert.Single(
            await db.Set<
                    ComplianceScheduledReviewTemplateVersion>()
                .ToArrayAsync());

        Assert.Single(
            await db.Set<
                    ComplianceScheduledReviewScheduleVersion>()
                .ToArrayAsync());

        Assert.Single(
            await db.Set<
                    ComplianceScheduledReviewScheduleCursor>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task Schedule_change_creates_new_version_and_repoints_cursor()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var templateId =
            Guid.NewGuid();

        var scheduleId =
            Guid.NewGuid();

        var anchor =
            Utc(
                2026,
                9,
                1,
                13);

        await SeedAsync(
            db,
            organizationId,
            Template(
                templateId,
                anchor),
            Schedule(
                scheduleId,
                templateId,
                anchor),
            version:
                1);

        var service =
            new ComplianceOperationsScheduledReviewDefinitionSynchronizationService();

        _ =
            await service.SynchronizeAsync(
                db,
                organizationId,
                Utc(
                    2026,
                    9,
                    16,
                    16));

        db.ChangeTracker.Clear();

        var schedulesSection =
            await db.Set<
                    ComplianceOperationsSettingsSection>()
                .SingleAsync(
                    value =>
                        value.SectionKey ==
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewSchedules);

        var changed =
            Schedule(
                scheduleId,
                templateId,
                anchor);

        changed.DueAfterDays =
            14;

        schedulesSection.ConfigurationJson =
            JsonSerializer.Serialize(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules =
                    [
                        changed
                    ]
                },
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        schedulesSection.Version =
            2;

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        var result =
            await service.SynchronizeAsync(
                db,
                organizationId,
                Utc(
                    2026,
                    9,
                    16,
                    18));

        Assert.Equal(
            1,
            result.ScheduleVersionsCreated);

        Assert.Equal(
            1,
            result.CursorsUpdated);

        var versions =
            await db.Set<
                    ComplianceScheduledReviewScheduleVersion>()
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.VersionNumber)
                .ToArrayAsync();

        Assert.Equal(
            2,
            versions.Length);

        Assert.Equal(
            14,
            versions[1].DueAfterDays);

        var cursor =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReviewScheduleCursor>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            versions[1].Id,
            cursor.CurrentScheduleVersionId);

        Assert.True(
            cursor.NextOccurrenceAtUtc >=
            Utc(
                2026,
                9,
                16,
                18));
    }

    [Fact]
    public async Task Disabled_schedule_stops_future_occurrences_without_deleting_history()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var templateId =
            Guid.NewGuid();

        var scheduleId =
            Guid.NewGuid();

        var anchor =
            Utc(
                2026,
                9,
                1,
                13);

        await SeedAsync(
            db,
            organizationId,
            Template(
                templateId,
                anchor),
            Schedule(
                scheduleId,
                templateId,
                anchor),
            version:
                1);

        var service =
            new ComplianceOperationsScheduledReviewDefinitionSynchronizationService();

        _ =
            await service.SynchronizeAsync(
                db,
                organizationId,
                Utc(
                    2026,
                    9,
                    16,
                    16));

        db.ChangeTracker.Clear();

        var section =
            await db.Set<
                    ComplianceOperationsSettingsSection>()
                .SingleAsync(
                    value =>
                        value.SectionKey ==
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewSchedules);

        var disabled =
            Schedule(
                scheduleId,
                templateId,
                anchor);

        disabled.IsEnabled =
            false;

        section.ConfigurationJson =
            JsonSerializer.Serialize(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules =
                    [
                        disabled
                    ]
                },
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        section.Version =
            2;

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        _ =
            await service.SynchronizeAsync(
                db,
                organizationId,
                Utc(
                    2026,
                    9,
                    16,
                    18));

        var cursor =
            Assert.Single(
                await db.Set<
                        ComplianceScheduledReviewScheduleCursor>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Null(
            cursor.NextOccurrenceAtUtc);

        Assert.Equal(
            2,
            await db.Set<
                    ComplianceScheduledReviewScheduleVersion>()
                .CountAsync());
    }

    [Fact]
    public async Task Removed_schedule_stops_cursor_and_preserves_versions()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var templateId =
            Guid.NewGuid();

        var scheduleId =
            Guid.NewGuid();

        var anchor =
            Utc(
                2026,
                9,
                1,
                13);

        await SeedAsync(
            db,
            organizationId,
            Template(
                templateId,
                anchor),
            Schedule(
                scheduleId,
                templateId,
                anchor),
            version:
                1);

        var service =
            new ComplianceOperationsScheduledReviewDefinitionSynchronizationService();

        _ =
            await service.SynchronizeAsync(
                db,
                organizationId,
                Utc(
                    2026,
                    9,
                    16,
                    16));

        db.ChangeTracker.Clear();

        var section =
            await db.Set<
                    ComplianceOperationsSettingsSection>()
                .SingleAsync(
                    value =>
                        value.SectionKey ==
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewSchedules);

        section.ConfigurationJson =
            JsonSerializer.Serialize(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules = []
                },
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        section.Version =
            2;

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        _ =
            await service.SynchronizeAsync(
                db,
                organizationId,
                Utc(
                    2026,
                    9,
                    16,
                    18));

        Assert.Null(
            Assert.Single(
                    await db.Set<
                            ComplianceScheduledReviewScheduleCursor>()
                        .AsNoTracking()
                        .ToArrayAsync())
                .NextOccurrenceAtUtc);

        Assert.Single(
            await db.Set<
                    ComplianceScheduledReviewScheduleVersion>()
                .AsNoTracking()
                .ToArrayAsync());
    }

    private static ComplianceReviewTemplateDefinition
        Template(
            Guid id,
            DateTime anchor) =>
        new()
        {
            Id = id,
            Name = "User Certification",
            ScopeKey = "Users",
            ResponsibilityArea = "Users",
            RecurrenceRule =
                "FREQ=WEEKLY",
            RecurrenceAnchorUtc =
                anchor,
            TimeZoneId =
                "UTC",
            DueAfterDays =
                7,
            ScopeFilterJson =
                "{\"userTypes\":[\"Guest\"]}",
            ReminderOffsetsDays =
                [3, 1],
            IsEnabled =
                true
        };

    private static ComplianceReviewScheduleDefinition
        Schedule(
            Guid id,
            Guid templateId,
            DateTime anchor) =>
        new()
        {
            Id = id,
            Name = "Weekly User Certification",
            ScopeKey = "Users",
            ResponsibilityArea = "Users",
            ReviewTemplateId =
                templateId,
            RecurrenceRule =
                "FREQ=WEEKLY",
            RecurrenceAnchorUtc =
                anchor,
            TimeZoneId =
                "UTC",
            DueAfterDays =
                7,
            ScopeFilterJson =
                "{\"userTypes\":[\"Guest\"]}",
            IsEnabled =
                true
        };

    private static async Task SeedAsync(
        TenantDbContext db,
        Guid organizationId,
        ComplianceReviewTemplateDefinition template,
        ComplianceReviewScheduleDefinition schedule,
        int version)
    {
        var userId =
            Guid.NewGuid();

        db.Set<
                ComplianceOperationsSettingsSection>()
            .AddRange(
                new ComplianceOperationsSettingsSection
                {
                    TargetOrganizationId =
                        organizationId,

                    SectionKey =
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewTemplates,

                    SchemaVersion =
                        1,

                    ConfigurationJson =
                        JsonSerializer.Serialize(
                            new ComplianceReviewTemplatesConfiguration
                            {
                                Templates =
                                [
                                    template
                                ]
                            },
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions),

                    Version =
                        version,

                    CreatedByUserId =
                        userId,

                    UpdatedByUserId =
                        userId,

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    UpdatedAtUtc =
                        DateTime.UtcNow,

                    ConcurrencyToken =
                        Guid.NewGuid()
                },

                new ComplianceOperationsSettingsSection
                {
                    TargetOrganizationId =
                        organizationId,

                    SectionKey =
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewSchedules,

                    SchemaVersion =
                        1,

                    ConfigurationJson =
                        JsonSerializer.Serialize(
                            new ComplianceReviewSchedulesConfiguration
                            {
                                Schedules =
                                [
                                    schedule
                                ]
                            },
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions),

                    Version =
                        version,

                    CreatedByUserId =
                        userId,

                    UpdatedByUserId =
                        userId,

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    UpdatedAtUtc =
                        DateTime.UtcNow,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "scheduled-review-definition-sync-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static DateTime Utc(
        int year,
        int month,
        int day,
        int hour) =>
        new(
            year,
            month,
            day,
            hour,
            0,
            0,
            DateTimeKind.Utc);
}