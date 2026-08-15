using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Arty.Application.OperatingCalendar;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.OperatingCalendar;

public sealed class CalendarTenantServiceTests
{
    [Fact]
    public async Task CrossTargetOrganization_FailsClosed()
    {
        var organizationId =
            Guid.NewGuid();

        var otherOrganizationId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                CalendarTenantException>(
                () =>
                    service.ListAsync(
                        db,
                        otherOrganizationId,
                        DateTime.UtcNow,
                        DateTime.UtcNow.AddDays(30)));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task CalendarItem_RequiresDate()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var service =
            CreateService(
                organizationId);

        var request =
            new CreateCalendarItemRequest(
                AssessmentId:
                    null,
                Title:
                    "Calendar item",
                Description:
                    null,
                KindKey:
                    CalendarItemKinds.Custom,
                PriorityKey:
                    CalendarPriorityKeys.Normal,
                SourceType:
                    CalendarSourceTypes.None,
                SourceId:
                    null,
                SourceVersionId:
                    null,
                SourceStableKey:
                    null,
                StartAtUtc:
                    null,
                DueAtUtc:
                    null,
                IsAllDay:
                    false,
                TimeZoneId:
                    "UTC",
                RecurrenceRule:
                    null,
                RecurrenceAnchorUtc:
                    null,
                OwnerUserId:
                    null,
                OwnerRoleKey:
                    null);

        var exception =
            await Assert.ThrowsAsync<
                CalendarTenantException>(
                () =>
                    service.CreateAsync(
                        db,
                        organizationId,
                        request));

        Assert.Equal(
            400,
            exception.StatusCode);
    }

    [Fact]
    public async Task InvalidRecurrence_FailsClosed()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var service =
            CreateService(
                organizationId);

        var request =
            NewRequest(
                recurrenceRule:
                    "FREQ=HOURLY",
                recurrenceAnchorUtc:
                    DateTime.UtcNow);

        var exception =
            await Assert.ThrowsAsync<
                CalendarTenantException>(
                () =>
                    service.CreateAsync(
                        db,
                        organizationId,
                        request));

        Assert.Equal(
            400,
            exception.StatusCode);
    }

    [Fact]
    public async Task FinalizedAssessmentRejectsCalendarMutation()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id =
                    Guid.NewGuid(),

                IsFinalized =
                    true
            };

        await using var db =
            CreateDbContext();

        db.Add(assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var request =
            NewRequest(
                assessmentId:
                    assessment.Id,
                sourceType:
                    CalendarSourceTypes.Assessment,
                sourceId:
                    assessment.Id);

        var exception =
            await Assert.ThrowsAsync<
                CalendarTenantException>(
                () =>
                    service.CreateAsync(
                        db,
                        organizationId,
                        request));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task HistoryCapturesActorTargetAndGrant()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var actorOrganizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var grantId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var context =
            new ActiveSecurityContext(
                UserId:
                    userId,
                TargetOrganizationId:
                    targetOrganizationId,
                ActorOrganizationId:
                    actorOrganizationId,
                AssessmentId:
                    null,
                AccessPath:
                    AccessPath.ProviderDelegated,
                Designation:
                    null,
                AccessGrantId:
                    grantId,
                Permissions:
                    new HashSet<string>(
                        ArtyPermissions.All,
                        StringComparer.Ordinal));

        var service =
            new CalendarTenantService(
                new TestCurrentSecurityContext(
                    context));

        var created =
            await service.CreateAsync(
                db,
                targetOrganizationId,
                NewRequest());

        var history =
            Assert.Single(
                await db
                    .Set<ComplianceCalendarHistory>()
                    .Where(
                        x =>
                            x.CalendarItemId ==
                            created.ItemId)
                    .ToListAsync());

        Assert.Equal(
            userId,
            history.ActorUserId);

        Assert.Equal(
            actorOrganizationId,
            history.ActorOrganizationId);

        Assert.Equal(
            targetOrganizationId,
            history.TargetOrganizationId);

        Assert.Equal(
            grantId,
            history.AccessGrantId);
    }

    private static CreateCalendarItemRequest
        NewRequest(
            Guid? assessmentId = null,
            string sourceType = CalendarSourceTypes.None,
            Guid? sourceId = null,
            DateTime? startAtUtc = null,
            DateTime? dueAtUtc = null,
            string? recurrenceRule = null,
            DateTime? recurrenceAnchorUtc = null) =>
        new(
            assessmentId,
            "Calendar item",
            null,
            CalendarItemKinds.Custom,
            CalendarPriorityKeys.Normal,
            sourceType,
            sourceId,
            null,
            null,
            startAtUtc,
            dueAtUtc ??
                DateTime.UtcNow.AddDays(7),
            false,
            "UTC",
            recurrenceRule,
            recurrenceAnchorUtc,
            null,
            null);

    private static CalendarTenantService
        CreateService(
            Guid organizationId)
    {
        var context =
            new ActiveSecurityContext(
                UserId:
                    Guid.NewGuid(),
                TargetOrganizationId:
                    organizationId,
                ActorOrganizationId:
                    organizationId,
                AssessmentId:
                    null,
                AccessPath:
                    AccessPath.DirectMember,
                Designation:
                    null,
                AccessGrantId:
                    null,
                Permissions:
                    new HashSet<string>(
                        ArtyPermissions.All,
                        StringComparer.Ordinal));

        return new CalendarTenantService(
            new TestCurrentSecurityContext(
                context));
    }

    private static TenantDbContext
        CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed class
        TestCurrentSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext?
            _context;

        public TestCurrentSecurityContext(
            ActiveSecurityContext? context)
        {
            _context =
                context;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default) =>
            Task.FromResult(_context);
    }
}