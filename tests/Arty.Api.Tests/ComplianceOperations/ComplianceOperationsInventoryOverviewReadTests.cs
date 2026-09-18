using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryOverviewReadTests
{
    [Fact]
    public async Task
        Full_authority_projects_canonical_inventory_header_metrics()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        AddCanonicalInventory(
            db,
            target);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ProjectAsync(
                    db,
                    target,
                    FullPermissions(),
                    Now);

        Assert.Equal(
            2,
            result.Users!.TotalUsers);

        Assert.Equal(
            1,
            result.Users.GuestUsers);

        Assert.Equal(
            2,
            result.PrivilegedUsers!
                .DistinctPrivilegedUsers);

        Assert.Equal(
            2,
            result.Devices!.TotalDevices);

        Assert.Equal(
            2,
            result.Devices
                .OperatingSystems.Count);

        Assert.Equal(
            2,
            result.Software!.TotalProducts);

        Assert.Equal(
            1,
            result.Software
                .ReviewRequiredProducts);

        Assert.Equal(
            1,
            result.Software
                .UnauthorizedProducts);

        Assert.Equal(
            1,
            result.ServiceAccounts!
                .ConfirmedServiceAccounts);

        Assert.Equal(
            1,
            result.ServiceAccounts
                .CandidateServiceAccounts);

        Assert.Equal(
            1,
            result.ServiceAccounts
                .ExcludedUsers);

        Assert.Equal(
            2,
            result.ChangeReviews!.PendingCount);

        Assert.Equal(
            1,
            result.ScheduledReviews!.PendingCount);

        Assert.Equal(
            1,
            result.ScheduledReviews.InProgressCount);

        Assert.Equal(
            1,
            result.ScheduledReviews.OverdueCount);

        Assert.Equal(
            1,
            result.ScheduledReviews.UpcomingCount);

        Assert.Equal(
            1,
            result.ScheduledReviews.CompletedCount);

        Assert.Equal(
            Now.AddHours(-2),
            result.CurrentAsOfUtc);

        Assert.Equal(
            2,
            result.SourceHealth!.Count);
    }

    [Fact]
    public async Task
        Subject_metrics_are_omitted_without_subject_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        AddCanonicalInventory(
            db,
            target);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ProjectAsync(
                    db,
                    target,
                    new[]
                    {
                        P.Workspace.View,
                        P.Inventory.ViewOverview,
                        P.Users.View
                    },
                    Now);

        Assert.NotNull(
            result.Users);

        Assert.Null(
            result.Users!
                .PendingChangeReviews);

        Assert.Null(
            result.PrivilegedUsers);

        Assert.Null(
            result.Devices);

        Assert.Null(
            result.Software);

        Assert.Null(
            result.ServiceAccounts);

        Assert.Null(
            result.ChangeReviews);

        Assert.Null(
            result.ScheduledReviews);

        Assert.Null(
            result.SourceHealth);

        Assert.Null(
            result.CurrentAsOfUtc);
    }

    [Fact]
    public async Task
        Change_review_summary_contains_only_authorized_subjects()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        AddPendingReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Users,
            Now.AddMinutes(-10));

        AddPendingReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Devices,
            Now.AddMinutes(-20));

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ProjectAsync(
                    db,
                    target,
                    new[]
                    {
                        P.Workspace.View,
                        P.Inventory.ViewOverview,
                        P.Users.View,
                        P.ChangeReviews.View
                    },
                    Now);

        Assert.Equal(
            1,
            result.ChangeReviews!.PendingCount);

        var category =
            Assert.Single(
                result.ChangeReviews.Categories);

        Assert.Equal(
            ComplianceOperationsChangeCategories.Users,
            category.CategoryKey);

        Assert.Equal(
            1,
            category.PendingCount);

        Assert.Equal(
            1,
            result.Users!
                .PendingChangeReviews);
    }

    [Fact]
    public async Task
        Scheduled_review_summary_contains_only_authorized_subjects()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        AddScheduledReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Users,
            ComplianceOperationsScheduledReviewStatuses.Pending,
            Now.AddHours(-1));

        AddScheduledReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Devices,
            ComplianceOperationsScheduledReviewStatuses.Pending,
            Now.AddHours(-1));

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ProjectAsync(
                    db,
                    target,
                    new[]
                    {
                        P.Workspace.View,
                        P.Inventory.ViewOverview,
                        P.Users.View,
                        P.ScheduledReviews.View
                    },
                    Now);

        Assert.Equal(
            1,
            result.ScheduledReviews!.PendingCount);

        Assert.Equal(
            1,
            result.ScheduledReviews.OverdueCount);
    }

    [Fact]
    public async Task
        Projection_fails_closed_without_inventory_overview_permission()
    {
        await using var db =
            CreateDb();

        await Assert.ThrowsAsync<
            UnauthorizedAccessException>(
                () =>
                    Service()
                        .ProjectAsync(
                            db,
                            Guid.NewGuid(),
                            new[]
                            {
                                P.Workspace.View,
                                P.Users.View
                            },
                            Now));
    }

    private static void AddCanonicalInventory(
        TenantDbContext db,
        Guid target)
    {
        db.Set<ComplianceUser>()
            .AddRange(
                new ComplianceUser
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Member User",
                    UserType =
                        "Member",
                    Status =
                        "Active",
                    LastObservedAtUtc =
                        Now
                },
                new ComplianceUser
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Guest User",
                    UserType =
                        "Guest",
                    Status =
                        "Active",
                    LastObservedAtUtc =
                        Now
                },
                new ComplianceUser
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Deleted User",
                    UserType =
                        "Member",
                    Status =
                        "Disabled",
                    IsDeleted =
                        true,
                    LastObservedAtUtc =
                        Now
                });

        var privilegedUser1 =
            Guid.NewGuid();

        var privilegedUser2 =
            Guid.NewGuid();

        db.Set<CompliancePrivilegedAssignment>()
            .AddRange(
                new CompliancePrivilegedAssignment
                {
                    TargetOrganizationId =
                        target,
                    ComplianceUserId =
                        privilegedUser1,
                    AssignmentState =
                        ComplianceOperationsPrivilegedAssignmentStates
                            .Active,
                    AssignmentPath =
                        ComplianceOperationsPrivilegedAssignmentPaths
                            .Direct,
                    IsCurrent =
                        true
                },
                new CompliancePrivilegedAssignment
                {
                    TargetOrganizationId =
                        target,
                    ComplianceUserId =
                        privilegedUser2,
                    ComplianceGroupId =
                        Guid.NewGuid(),
                    AssignmentState =
                        ComplianceOperationsPrivilegedAssignmentStates
                            .Eligible,
                    AssignmentPath =
                        ComplianceOperationsPrivilegedAssignmentPaths
                            .GroupBased,
                    IsCurrent =
                        true
                },
                new CompliancePrivilegedAssignment
                {
                    TargetOrganizationId =
                        target,
                    ComplianceUserId =
                        privilegedUser1,
                    AssignmentState =
                        ComplianceOperationsPrivilegedAssignmentStates
                            .Active,
                    AssignmentPath =
                        ComplianceOperationsPrivilegedAssignmentPaths
                            .Direct,
                    IsCurrent =
                        false
                });

        db.Set<ComplianceDevice>()
            .AddRange(
                new ComplianceDevice
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Windows Device",
                    OperatingSystem =
                        "Windows",
                    LastObservedAtUtc =
                        Now
                },
                new ComplianceDevice
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Linux Device",
                    OperatingSystem =
                        "Linux",
                    LastObservedAtUtc =
                        Now
                },
                new ComplianceDevice
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Deleted Device",
                    OperatingSystem =
                        "macOS",
                    IsDeleted =
                        true,
                    LastObservedAtUtc =
                        Now
                });

        db.Set<ComplianceSoftwareProduct>()
            .AddRange(
                new ComplianceSoftwareProduct
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Review Product",
                    NormalizedKey =
                        "review-product",
                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,
                    FirstObservedAtUtc =
                        Now,
                    LastObservedAtUtc =
                        Now
                },
                new ComplianceSoftwareProduct
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Unauthorized Product",
                    NormalizedKey =
                        "unauthorized-product",
                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Unauthorized,
                    FirstObservedAtUtc =
                        Now,
                    LastObservedAtUtc =
                        Now
                },
                new ComplianceSoftwareProduct
                {
                    TargetOrganizationId =
                        target,
                    DisplayName =
                        "Deleted Product",
                    NormalizedKey =
                        "deleted-product",
                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Authorized,
                    IsDeleted =
                        true,
                    FirstObservedAtUtc =
                        Now,
                    LastObservedAtUtc =
                        Now
                });

        db.Set<ComplianceServiceAccountProfile>()
            .AddRange(
                new ComplianceServiceAccountProfile
                {
                    TargetOrganizationId =
                        target,
                    ComplianceUserId =
                        Guid.NewGuid(),
                    DetectionStatus =
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Confirmed,
                    IsActive =
                        true
                },
                new ComplianceServiceAccountProfile
                {
                    TargetOrganizationId =
                        target,
                    ComplianceUserId =
                        Guid.NewGuid(),
                    DetectionStatus =
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Possible,
                    IsActive =
                        true
                },
                new ComplianceServiceAccountProfile
                {
                    TargetOrganizationId =
                        target,
                    ComplianceUserId =
                        Guid.NewGuid(),
                    DetectionStatus =
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Likely,
                    IsActive =
                        false
                },
                new ComplianceServiceAccountProfile
                {
                    TargetOrganizationId =
                        target,
                    ComplianceUserId =
                        Guid.NewGuid(),
                    DetectionStatus =
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .NotServiceAccount,
                    IsActive =
                        false
                });

        AddPendingReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Users,
            Now.AddMinutes(-20));

        AddPendingReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Devices,
            Now.AddMinutes(-10));

        db.Set<ComplianceChangeReview>()
            .Add(
                NewReview(
                    target,
                    ComplianceOperationsChangeCategories.Software,
                    ComplianceOperationsChangeReviewStatuses.Approved,
                    Now.AddMinutes(-30)));

        db.Set<ComplianceSourceHealth>()
            .AddRange(
                new ComplianceSourceHealth
                {
                    TargetOrganizationId =
                        target,
                    SourceKey =
                        "Entra",
                    SourceAuthorityKey =
                        "tenant",
                    Status =
                        "Healthy",
                    LastSuccessfulSyncAtUtc =
                        Now.AddHours(-1)
                },
                new ComplianceSourceHealth
                {
                    TargetOrganizationId =
                        target,
                    SourceKey =
                        "Intune",
                    SourceAuthorityKey =
                        "tenant",
                    Status =
                        "Stale",
                    LastSuccessfulSyncAtUtc =
                        Now.AddHours(-2)
                });

        AddScheduledReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Users,
            ComplianceOperationsScheduledReviewStatuses.Pending,
            Now.AddHours(-1));

        AddScheduledReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Devices,
            ComplianceOperationsScheduledReviewStatuses.InProgress,
            Now.AddHours(1));

        AddScheduledReview(
            db,
            target,
            ComplianceOperationsChangeCategories.Software,
            ComplianceOperationsScheduledReviewStatuses.Completed,
            Now.AddHours(-3));
    }

    private static void AddPendingReview(
        TenantDbContext db,
        Guid target,
        string category,
        DateTime detectedAtUtc)
    {
        db.Set<ComplianceChangeReview>()
            .Add(
                NewReview(
                    target,
                    category,
                    ComplianceOperationsChangeReviewStatuses.Pending,
                    detectedAtUtc));
    }

    private static ComplianceChangeReview NewReview(
        Guid target,
        string category,
        string status,
        DateTime detectedAtUtc) =>
        new()
        {
            TargetOrganizationId =
                target,
            FriendlyNumber =
                "CR-" +
                Guid.NewGuid()
                    .ToString("N")[..8],
            NormalizedChangeId =
                Guid.NewGuid(),
            ChangeType =
                "test.change",
            CategoryKey =
                category,
            SubjectObjectKind =
                "Test",
            SubjectObjectId =
                Guid.NewGuid(),
            Title =
                "Test Change Review",
            SourceKey =
                "Test",
            SourceAuthorityKey =
                "Test",
            Status =
                status,
            DetectedAtUtc =
                detectedAtUtc
        };

    private static void AddScheduledReview(
        TenantDbContext db,
        Guid target,
        string responsibilityArea,
        string status,
        DateTime dueAtUtc)
    {
        db.Set<ComplianceScheduledReview>()
            .Add(
                new ComplianceScheduledReview
                {
                    TargetOrganizationId =
                        target,
                    FriendlyNumber =
                        "SR-" +
                        Guid.NewGuid()
                            .ToString("N")[..8],
                    ReviewScheduleId =
                        Guid.NewGuid(),
                    ScheduleVersionId =
                        Guid.NewGuid(),
                    OccurrenceKey =
                        Guid.NewGuid()
                            .ToString("N"),
                    Title =
                        "Test Scheduled Review",
                    ScopeKey =
                        responsibilityArea,
                    ResponsibilityArea =
                        responsibilityArea,
                    Status =
                        status,
                    ScheduledForUtc =
                        dueAtUtc.AddDays(-1),
                    DueAtUtc =
                        dueAtUtc
                });
    }

    private static string[] FullPermissions() =>
    [
        P.Workspace.View,
        P.Inventory.ViewOverview,
        P.Users.View,
        P.Devices.View,
        P.Groups.View,
        P.PrivilegedAccess.View,
        P.ServiceAccounts.View,
        P.Software.View,
        P.ChangeReviews.View,
        P.ScheduledReviews.View,
        P.Sources.ViewHealth
    ];

    private static
        ComplianceOperationsInventoryOverviewReadService
        Service() =>
        new();

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240gib-inventory-overview-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static DateTime Now { get; } =
        new(
            2026,
            9,
            18,
            16,
            30,
            0,
            DateTimeKind.Utc);
}