using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class WorkManagementWorkspaceReadServiceTests
{
    [Fact]
    public async Task MyTasks_UsesOwnerAndActiveAssignmentAuthority()
    {
        var organizationId =
            Guid.NewGuid();

        var currentUserId =
            Guid.NewGuid();

        var otherUserId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var owned =
            WorkItem(
                "TASK-000001",
                "Owned task",
                currentUserId);

        var assigned =
            WorkItem(
                "TASK-000002",
                "Assigned task",
                otherUserId);

        var unrelated =
            WorkItem(
                "TASK-000003",
                "Other task",
                otherUserId);

        db.AddRange(
            owned,
            assigned,
            unrelated);

        db.Add(
            new AssessmentWorkItemAssignment
            {
                WorkItemId =
                    assigned.Id,

                AssignedUserId =
                    currentUserId,

                AssignmentKind =
                    WorkAssignmentKinds.Contributor,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddHours(
                        -1),

                IsActive =
                    true,

                AssignedByUserId =
                    otherUserId
            });

        await db.SaveChangesAsync();

        var result =
            await Service(
                    organizationId,
                    currentUserId)
                .ListAsync(
                    db,
                    organizationId,
                    Query(
                        assignedToMeOnly:
                            true));

        Assert.Equal(
            2,
            result.TotalCount);

        Assert.Equal(
            new[]
            {
                "TASK-000001",
                "TASK-000002"
            },
            result.Items
                .Select(
                    value =>
                        value.WorkItemKey)
                .OrderBy(
                    value =>
                        value)
                .ToArray());

        Assert.All(
            result.Items,
            value =>
                Assert.True(
                    value.IsAssignedToCurrentUser));
    }

    [Fact]
    public async Task SearchAndStatus_AreEvaluatedOnServerProjection()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        db.AddRange(
            WorkItem(
                "TASK-000010",
                "Rotate privileged credentials"),
            WorkItem(
                "TASK-000011",
                "Review evidence package"),
            new AssessmentWorkItem
            {
                WorkItemKey =
                    "TASK-000012",

                Title =
                    "Rotate archived credentials",

                Status =
                    WorkItemStatuses.Complete,

                Priority =
                    WorkItemPriorities.Normal,

                CreatedByUserId =
                    Guid.NewGuid()
            });

        await db.SaveChangesAsync();

        var result =
            await Service(
                    organizationId)
                .ListAsync(
                    db,
                    organizationId,
                    Query(
                        search:
                            "rotate",
                        statuses:
                            WorkItemStatuses.Backlog));

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            "TASK-000010",
            item.WorkItemKey);

        Assert.Equal(
            1,
            result.TotalCount);
    }

    [Fact]
    public async Task AssessmentNarrowedContext_CannotEscapeAssessment()
    {
        var organizationId =
            Guid.NewGuid();

        var allowedAssessmentId =
            Guid.NewGuid();

        var otherAssessmentId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var allowed =
            WorkItem(
                "TASK-000020",
                "Allowed task");

        allowed.AssessmentId =
            allowedAssessmentId;

        var other =
            WorkItem(
                "TASK-000021",
                "Other task");

        other.AssessmentId =
            otherAssessmentId;

        db.AddRange(
            allowed,
            other);

        await db.SaveChangesAsync();

        var service =
            Service(
                organizationId,
                assessmentId:
                    allowedAssessmentId);

        var result =
            await service.ListAsync(
                db,
                organizationId,
                Query());

        Assert.Equal(
            allowedAssessmentId,
            Assert.Single(
                result.Items)
                .AssessmentId);

        var exception =
            await Assert.ThrowsAsync<
                WorkManagementTenantException>(
                () =>
                    service.ListAsync(
                        db,
                        organizationId,
                        Query(
                            assessmentId:
                                otherAssessmentId)));

        Assert.Equal(
            404,
            exception.StatusCode);
    }

    [Fact]
    public async Task WrongTarget_IsRejectedBeforeDataProjection()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var service =
            Service(
                Guid.NewGuid());

        var exception =
            await Assert.ThrowsAsync<
                WorkManagementTenantException>(
                () =>
                    service.ListAsync(
                        db,
                        organizationId,
                        Query()));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task Detail_IsBoundToCurrentAssessmentContext()
    {
        var organizationId =
            Guid.NewGuid();

        var allowedAssessmentId =
            Guid.NewGuid();

        var otherAssessmentId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var allowed =
            WorkItem(
                "TASK-000030",
                "Allowed detail");

        allowed.AssessmentId =
            allowedAssessmentId;

        var other =
            WorkItem(
                "TASK-000031",
                "Denied detail");

        other.AssessmentId =
            otherAssessmentId;

        db.AddRange(
            allowed,
            other);

        await db.SaveChangesAsync();

        var service =
            Service(
                organizationId,
                assessmentId:
                    allowedAssessmentId);

        var detail =
            await service.GetAsync(
                db,
                organizationId,
                allowed.Id);

        Assert.Equal(
            allowed.Id,
            detail.Item.WorkItemId);

        var exception =
            await Assert.ThrowsAsync<
                WorkManagementTenantException>(
                () =>
                    service.GetAsync(
                        db,
                        organizationId,
                        other.Id));

        Assert.Equal(
            404,
            exception.StatusCode);
    }

    [Fact]
    public async Task PaginationAndSummary_UseFilteredCanonicalRows()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        for (
            var index = 1;
            index <= 5;
            index++)
        {
            db.Add(
                new AssessmentWorkItem
                {
                    WorkItemKey =
                        $"TASK-{index:000000}",

                    Title =
                        $"Task {index}",

                    Status =
                        WorkItemStatuses.Backlog,

                    Priority =
                        WorkItemPriorities.Normal,

                    OwnerUserId =
                        index <= 2
                            ? userId
                            : null,

                    DueAtUtc =
                        DateTime.UtcNow.AddDays(
                            index),

                    CreatedByUserId =
                        userId
                });
        }

        await db.SaveChangesAsync();

        var result =
            await Service(
                    organizationId,
                    userId)
                .ListAsync(
                    db,
                    organizationId,
                    Query(
                        page:
                            2,
                        pageSize:
                            2));

        Assert.Equal(
            5,
            result.TotalCount);

        Assert.Equal(
            2,
            result.Items.Count);

        Assert.Equal(
            2,
            result.Summary.MyMatchingCount);
    }

    private static WorkItemWorkspaceQuery Query(
        string? search = null,
        string? statuses = null,
        bool assignedToMeOnly = false,
        Guid? assessmentId = null,
        int page = 1,
        int pageSize = 25) =>
        new(
            Search:
                search,
            Statuses:
                statuses,
            Priorities:
                null,
            AssignedToMeOnly:
                assignedToMeOnly,
            AssessmentId:
                assessmentId,
            IncludeArchived:
                false,
            Page:
                page,
            PageSize:
                pageSize,
            Sort:
                "reference",
            Direction:
                "asc");

    private static AssessmentWorkItem WorkItem(
        string key,
        string title,
        Guid? ownerUserId = null) =>
        new()
        {
            WorkItemKey =
                key,

            Title =
                title,

            Status =
                WorkItemStatuses.Backlog,

            Priority =
                WorkItemPriorities.Normal,

            OwnerUserId =
                ownerUserId,

            CreatedByUserId =
                Guid.NewGuid()
        };

    private static WorkManagementWorkspaceReadService
        Service(
            Guid targetOrganizationId,
            Guid? userId = null,
            Guid? assessmentId = null)
    {
        var actualUserId =
            userId ??
            Guid.NewGuid();

        var context =
            new ActiveSecurityContext(
                UserId:
                    actualUserId,
                TargetOrganizationId:
                    targetOrganizationId,
                ActorOrganizationId:
                    targetOrganizationId,
                AssessmentId:
                    assessmentId,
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

        return new(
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
                    Guid.NewGuid()
                        .ToString())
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
                    default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult(
                _context);
        }
    }
}