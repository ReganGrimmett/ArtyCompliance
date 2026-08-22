using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.OperatingCalendar;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step183;

public sealed class Step183AssessmentSchedulingServiceTests
{
    [Fact]
    public async Task Wrong_target_organization_fails_closed()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                CalendarSchedulingTenantException>(
                () =>
                    service.GetSettingsAsync(
                        db,
                        Guid.NewGuid()));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task Assessment_scoped_context_cannot_cross_assessment()
    {
        var organizationId =
            Guid.NewGuid();

        var authorizedAssessmentId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId,
                authorizedAssessmentId);

        var exception =
            await Assert.ThrowsAsync<
                CalendarSchedulingTenantException>(
                () =>
                    service.GetScheduleAsync(
                        db,
                        organizationId,
                        Guid.NewGuid()));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task Schedule_creation_synchronizes_projection_and_history()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "CMMC Assessment");

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var originalToken =
            assessment.ConcurrencyToken;

        var service =
            CreateService(
                organizationId);

        var start =
            Utc(2026, 9, 14, 13);

        var result =
            await service.SetScheduleAsync(
                db,
                organizationId,
                assessment.Id,
                NewRequest(
                    originalToken,
                    start,
                    start.AddHours(8)));

        Assert.Equal(
            start,
            assessment.AssessmentDate);

        Assert.NotEqual(
            originalToken,
            result.AssessmentConcurrencyToken);

        var item =
            Assert.Single(
                await db
                    .Set<ComplianceCalendarItem>()
                    .ToListAsync());

        Assert.Equal(
            CalendarSourceTypes.Assessment,
            item.SourceType);

        Assert.Equal(
            assessment.Id,
            item.SourceId);

        Assert.Equal(
            CalendarSchedulingRules
                .AssessmentStableKey(
                    assessment.Id),
            item.SourceStableKey);

        Assert.Single(
            await db
                .Set<CalendarSchedulingAuditEvent>()
                .ToListAsync());

        Assert.Single(
            await db
                .Set<ComplianceCalendarHistory>()
                .ToListAsync());

        Assert.Single(
            await db
                .Set<AssessmentRevision>()
                .ToListAsync());
    }

    [Fact]
    public async Task Finalized_assessment_cannot_be_scheduled()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Finalized");

        assessment.IsFinalized =
            true;

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var start =
            Utc(2026, 9, 14, 13);

        var exception =
            await Assert.ThrowsAsync<
                CalendarSchedulingTenantException>(
                () =>
                    service.SetScheduleAsync(
                        db,
                        organizationId,
                        assessment.Id,
                        NewRequest(
                            assessment.ConcurrencyToken,
                            start,
                            start.AddHours(8))));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task Duplicate_canonical_schedule_fails_closed()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Ambiguous");

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        var start =
            Utc(2026, 9, 14, 13);

        db.Set<ComplianceCalendarItem>()
            .AddRange(
                CanonicalItem(
                    assessment,
                    start),
                CanonicalItem(
                    assessment,
                    start.AddHours(1)));

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                CalendarSchedulingTenantException>(
                () =>
                    service.GetScheduleAsync(
                        db,
                        organizationId,
                        assessment.Id));

        Assert.Equal(
            "scheduling.authority.ambiguous",
            exception.Code);
    }

    [Fact]
    public async Task Daily_capacity_conflict_blocks_preview()
    {
        var organizationId =
            Guid.NewGuid();

        var target =
            NewAssessment(
                "Target");

        var other =
            NewAssessment(
                "Other");

        await using var db =
            CreateDb();

        db.Assessments.AddRange(
            target,
            other);

        db.Set<CalendarSchedulingSettings>()
            .Add(
                new CalendarSchedulingSettings
                {
                    TargetOrganizationId =
                        organizationId,

                    MaximumAssessmentsPerDay =
                        1,

                    TimeZoneId =
                        "UTC",

                    BlockResourceConflicts =
                        true,

                    CreatedByUserId =
                        Guid.NewGuid()
                });

        var start =
            Utc(2026, 9, 14, 13);

        db.Set<ComplianceCalendarItem>()
            .Add(
                CanonicalItem(
                    other,
                    start));

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var preview =
            await service.PreviewAsync(
                db,
                organizationId,
                target.Id,
                new PreviewAssessmentScheduleRequest(
                    start,
                    start.AddHours(8)));

        Assert.True(
            preview.HasBlockingConflicts);

        Assert.Single(
            preview.CapacityConflicts);
    }

    [Fact]
    public async Task Resource_conflict_is_detected()
    {
        var organizationId =
            Guid.NewGuid();

        var target =
            NewAssessment(
                "Target");

        var other =
            NewAssessment(
                "Other");

        var userId =
            Guid.NewGuid();

        var roleId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        db.Assessments.AddRange(
            target,
            other);

        var start =
            Utc(2026, 9, 14, 13);

        db.Set<ComplianceCalendarItem>()
            .Add(
                CanonicalItem(
                    other,
                    start));

        db.Set<AssessmentResourceAssignment>()
            .AddRange(
                new AssessmentResourceAssignment
                {
                    AssessmentId =
                        target.Id,

                    ResourceRoleDefinitionId =
                        roleId,

                    AssignedUserId =
                        userId,

                    EffectiveFromUtc =
                        start.AddDays(-1),

                    IsActive =
                        true,

                    AssignedByUserId =
                        Guid.NewGuid()
                },
                new AssessmentResourceAssignment
                {
                    AssessmentId =
                        other.Id,

                    ResourceRoleDefinitionId =
                        roleId,

                    AssignedUserId =
                        userId,

                    EffectiveFromUtc =
                        start.AddDays(-1),

                    IsActive =
                        true,

                    AssignedByUserId =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var preview =
            await service.PreviewAsync(
                db,
                organizationId,
                target.Id,
                new PreviewAssessmentScheduleRequest(
                    start,
                    start.AddHours(8)));

        Assert.True(
            preview.HasBlockingConflicts);

        Assert.Single(
            preview.ResourceConflicts);

        Assert.Equal(
            userId,
            preview.ResourceConflicts[0].UserId);
    }

    [Fact]
    public async Task Conflict_override_requires_reason()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Override");

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var start =
            Utc(2026, 9, 14, 13);

        var exception =
            await Assert.ThrowsAsync<
                CalendarSchedulingTenantException>(
                () =>
                    service.SetScheduleAsync(
                        db,
                        organizationId,
                        assessment.Id,
                        NewRequest(
                            assessment.ConcurrencyToken,
                            start,
                            start.AddHours(8))
                        with
                        {
                            AllowConflictOverride =
                                true,

                            OverrideReason =
                                null
                        }));

        Assert.Equal(
            400,
            exception.StatusCode);

        Assert.Equal(
            "scheduling.override.reason_required",
            exception.Code);
    }

    [Fact]
    public async Task Cancel_preserves_canonical_row_and_clears_projection()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Cancel");

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var start =
            Utc(2026, 9, 14, 13);

        var created =
            await service.SetScheduleAsync(
                db,
                organizationId,
                assessment.Id,
                NewRequest(
                    assessment.ConcurrencyToken,
                    start,
                    start.AddHours(8)));

        var cancelled =
            await service.CancelScheduleAsync(
                db,
                organizationId,
                assessment.Id,
                new CancelAssessmentScheduleRequest(
                    created.AssessmentConcurrencyToken,
                    created.CalendarConcurrencyToken,
                    "Customer requested reschedule."));

        Assert.Equal(
            CalendarItemStatuses.Cancelled,
            cancelled.Status);

        Assert.Null(
            assessment.AssessmentDate);

        Assert.Single(
            await db
                .Set<ComplianceCalendarItem>()
                .ToListAsync());

        Assert.Equal(
            2,
            await db
                .Set<CalendarSchedulingAuditEvent>()
                .CountAsync());

        Assert.Equal(
            2,
            await db
                .Set<AssessmentRevision>()
                .CountAsync());
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step183-service-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }

    private static AssessmentSchedulingTenantService
        CreateService(
            Guid organizationId,
            Guid? assessmentId = null)
    {
        var permissions =
            new HashSet<string>(
                StringComparer.Ordinal)
            {
                ArtyPermissions.Calendar.View,
                ArtyPermissions.Calendar.Manage
            };

        var current =
            new ActiveSecurityContext(
                Guid.NewGuid(),
                organizationId,
                organizationId,
                assessmentId,
                AccessPath.DirectMember,
                null,
                null,
                permissions);

        return new AssessmentSchedulingTenantService(
            new FakeSecurityContext(
                current));
    }

    private static Assessment NewAssessment(
        string name)
    {
        return new Assessment
        {
            Name =
                name,

            Framework =
                "CMMC",

            Level =
                "Level 2",

            Revision =
                "2.0",

            AssessmentType =
                "Readiness"
        };
    }

    private static ComplianceCalendarItem
        CanonicalItem(
            Assessment assessment,
            DateTime start)
    {
        return new ComplianceCalendarItem
        {
            AssessmentId =
                assessment.Id,

            Title =
                assessment.Name,

            KindKey =
                CalendarSchedulingRules
                    .AssessmentKind,

            Status =
                CalendarItemStatuses.Scheduled,

            PriorityKey =
                CalendarPriorityKeys.Normal,

            SourceType =
                CalendarSourceTypes.Assessment,

            SourceId =
                assessment.Id,

            SourceStableKey =
                CalendarSchedulingRules
                    .AssessmentStableKey(
                        assessment.Id),

            StartAtUtc =
                start,

            DueAtUtc =
                start.AddHours(8),

            TimeZoneId =
                "UTC",

            CreatedByUserId =
                Guid.NewGuid()
        };
    }

    private static SetAssessmentScheduleRequest
        NewRequest(
            Guid assessmentToken,
            DateTime start,
            DateTime end)
    {
        return new SetAssessmentScheduleRequest(
            assessmentToken,
            null,
            start,
            end,
            "UTC",
            false,
            false,
            null);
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

    private sealed class FakeSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public FakeSecurityContext(
            ActiveSecurityContext current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default)
        {
            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }
}