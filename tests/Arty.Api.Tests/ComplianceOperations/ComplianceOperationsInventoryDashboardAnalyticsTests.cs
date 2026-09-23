using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryDashboardAnalyticsTests
{
    [Fact]
    public async Task
        Successful_sync_snapshot_is_idempotent_and_target_scoped()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var deviceId =
            Guid.NewGuid();

        var productId =
            Guid.NewGuid();

        var run =
            new ComplianceSourceSyncRun
            {
                TargetOrganizationId =
                    target,

                SourceKey =
                    "Entra",

                SourceAuthorityKey =
                    "tenant",

                ScopeKey =
                    "inventory",

                Mode =
                    ComplianceOperationsSyncModes.Delta,

                Status =
                    ComplianceOperationsSyncRunStatuses.Succeeded,

                IdempotencyKey =
                    Guid.NewGuid()
                        .ToString("N"),

                StartedAtUtc =
                    Now.AddMinutes(-5),

                CompletedAtUtc =
                    Now
            };

        db.Set<ComplianceSourceSyncRun>()
            .Add(
                run);

        db.Set<ComplianceUser>()
            .Add(
                new ComplianceUser
                {
                    Id =
                        userId,

                    TargetOrganizationId =
                        target,

                    DisplayName =
                        "User",

                    UserType =
                        "Member",

                    Status =
                        "Active"
                });

        db.Set<ComplianceDevice>()
            .Add(
                new ComplianceDevice
                {
                    Id =
                        deviceId,

                    TargetOrganizationId =
                        target,

                    DisplayName =
                        "Device"
                });

        db.Set<ComplianceGroup>()
            .Add(
                new ComplianceGroup
                {
                    TargetOrganizationId =
                        target,

                    DisplayName =
                        "Security Group",

                    GroupType =
                        "Security",

                    MembershipType =
                        "Assigned",

                    IsSecurityEnabled =
                        true
                });

        db.Set<CompliancePrivilegedAssignment>()
            .Add(
                new CompliancePrivilegedAssignment
                {
                    TargetOrganizationId =
                        target,

                    ComplianceUserId =
                        userId,

                    SourceKey =
                        "Entra",

                    SourceAuthorityKey =
                        "tenant",

                    SourceAssignmentId =
                        "assignment",

                    RoleStableKey =
                        "GlobalReader",

                    RoleDisplayName =
                        "Global Reader",

                    IsCurrent =
                        true
                });

        db.Set<ComplianceServiceAccountProfile>()
            .Add(
                new ComplianceServiceAccountProfile
                {
                    TargetOrganizationId =
                        target,

                    ComplianceUserId =
                        userId,

                    DetectionStatus =
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Confirmed,

                    IsActive =
                        true
                });

        db.Set<ComplianceSoftwareProduct>()
            .Add(
                new ComplianceSoftwareProduct
                {
                    Id =
                        productId,

                    TargetOrganizationId =
                        target,

                    NormalizedKey =
                        "product",

                    DisplayName =
                        "Product"
                });

        await db.SaveChangesAsync();

        await ComplianceOperationsInventoryMetricSnapshotService
            .CaptureAsync(
                db,
                run,
                Now);

        await ComplianceOperationsInventoryMetricSnapshotService
            .CaptureAsync(
                db,
                run,
                Now);

        var snapshot =
            Assert.Single(
                await db
                    .Set<ComplianceInventoryMetricSnapshot>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            target,
            snapshot.TargetOrganizationId);

        Assert.Equal(
            run.Id,
            snapshot.SourceSyncRunId);

        Assert.Equal(
            1,
            snapshot.Users);

        Assert.Equal(
            1,
            snapshot.Devices);

        Assert.Equal(
            1,
            snapshot.Groups);

        Assert.Equal(
            1,
            snapshot.PrivilegedUsers);

        Assert.Equal(
            1,
            snapshot.ServiceAccounts);

        Assert.Equal(
            1,
            snapshot.Software);
    }

    [Fact]
    public async Task
        Overview_reuses_groups_authority_and_projects_truthful_trends()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var deviceId =
            Guid.NewGuid();

        var productId =
            Guid.NewGuid();

        db.Set<ComplianceInventoryMetricSnapshot>()
            .Add(
                new ComplianceInventoryMetricSnapshot
                {
                    TargetOrganizationId =
                        target,

                    SourceSyncRunId =
                        Guid.NewGuid(),

                    CapturedAtUtc =
                        Now.AddDays(-30),

                    Users =
                        1,

                    Devices =
                        1,

                    Groups =
                        0,

                    PrivilegedUsers =
                        0,

                    ServiceAccounts =
                        0,

                    Software =
                        0
                });

        db.Set<ComplianceUser>()
            .AddRange(
                new ComplianceUser
                {
                    TargetOrganizationId =
                        target,

                    DisplayName =
                        "User 1",

                    UserType =
                        "Member",

                    Status =
                        "Active"
                },
                new ComplianceUser
                {
                    TargetOrganizationId =
                        target,

                    DisplayName =
                        "User 2",

                    UserType =
                        "Member",

                    Status =
                        "Active"
                });

        db.Set<ComplianceGroup>()
            .Add(
                new ComplianceGroup
                {
                    TargetOrganizationId =
                        target,

                    DisplayName =
                        "Dynamic Security Group",

                    GroupType =
                        "Security",

                    MembershipType =
                        "Dynamic",

                    IsSecurityEnabled =
                        true,

                    IsRoleAssignable =
                        true
                });

        db.Set<ComplianceDevice>()
            .Add(
                new ComplianceDevice
                {
                    Id =
                        deviceId,

                    TargetOrganizationId =
                        target,

                    DisplayName =
                        "Windows Device",

                    OperatingSystem =
                        "Windows"
                });

        db.Set<ComplianceSoftwareProduct>()
            .Add(
                new ComplianceSoftwareProduct
                {
                    Id =
                        productId,

                    TargetOrganizationId =
                        target,

                    NormalizedKey =
                        "top-product",

                    DisplayName =
                        "Top Product",

                    Publisher =
                        "Publisher",

                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Authorized
                });

        db.Set<ComplianceSoftwareInstallation>()
            .Add(
                new ComplianceSoftwareInstallation
                {
                    TargetOrganizationId =
                        target,

                    ComplianceDeviceId =
                        deviceId,

                    ComplianceSoftwareProductId =
                        productId,

                    SourceKey =
                        "Intune",

                    SourceAuthorityKey =
                        "tenant",

                    SourceInstallationKey =
                        "installation-1",

                    IsCurrent =
                        true
                });

        await db.SaveChangesAsync();

        var result =
            await new
                ComplianceOperationsInventoryOverviewReadService()
                .ProjectAsync(
                    db,
                    target,
                    FullPermissions(),
                    Now);

        Assert.NotNull(
            result.Groups);

        Assert.Equal(
            1,
            result.Groups!.TotalGroups);

        Assert.Equal(
            1,
            result.Groups.DynamicGroups);

        Assert.Equal(
            1,
            result.Groups.SecurityEnabledGroups);

        Assert.Equal(
            1,
            result.Groups.RoleAssignableGroups);

        Assert.Equal(
            6,
            result.Dashboard
                .Distribution.Count);

        var userTrend =
            Assert.IsType<
                ComplianceOperationsInventoryMetricTrend>(
                    result.Dashboard
                        .Trends
                        .Users);

        Assert.Equal(
            2,
            userTrend.CurrentCount);

        Assert.Equal(
            1,
            userTrend.PreviousPeriodCount);

        Assert.Equal(
            1,
            userTrend.AbsoluteDelta);

        Assert.Equal(
            100d,
            userTrend.PercentageDelta);

        var topSoftware =
            Assert.Single(
                result.Dashboard
                    .TopSoftware);

        Assert.Equal(
            productId,
            topSoftware.ProductId);

        Assert.Equal(
            1,
            topSoftware.InstallationCount);

        Assert.Equal(
            1,
            topSoftware.DeviceCount);
    }

    [Fact]
    public async Task
        Dashboard_change_analytics_fail_closed_without_change_review_authority()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var result =
            await new
                ComplianceOperationsInventoryOverviewReadService()
                .ProjectAsync(
                    db,
                    target,
                    [
                        P.Workspace.View,
                        P.Inventory.ViewOverview,
                        P.Users.View
                    ],
                    Now);

        Assert.NotNull(
            result.Dashboard.Trends.Users);

        Assert.Empty(
            result.Dashboard
                .ChangesLast30Days);

        Assert.Empty(
            result.Dashboard
                .RecentActivity);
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

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240obr31r8b-dashboard-" +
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
            23,
            14,
            30,
            0,
            DateTimeKind.Utc);
}