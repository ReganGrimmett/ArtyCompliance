using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsUserDetailReadTests
{
    [Fact]
    public async Task
        Detail_projects_authorized_user_domains_and_history()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Detail User");

        db.Add(
            user);

        db.Add(
            new ComplianceUserLicense
            {
                TargetOrganizationId =
                    target,
                ComplianceUserId =
                    user.Id,
                SourceAuthorityKey =
                    "tenant",
                SourceLicenseId =
                    "license-1",
                SkuPartNumber =
                    "ENTERPRISE",
                DisplayName =
                    "Enterprise",
                State =
                    "Assigned",
                IsCurrent =
                    true
            });

        var group =
            new ComplianceGroup
            {
                TargetOrganizationId =
                    target,
                DisplayName =
                    "Security Team",
                GroupType =
                    "Security",
                MembershipType =
                    "Assigned",
                IsSecurityEnabled =
                    true
            };

        db.Add(
            group);

        db.Add(
            new ComplianceGroupMembership
            {
                TargetOrganizationId =
                    target,
                ComplianceGroupId =
                    group.Id,
                MemberKind =
                    ComplianceOperationsPrincipalKinds.User,
                MemberCanonicalId =
                    user.Id,
                MembershipType =
                    "Assigned",
                SourceAuthorityKey =
                    "tenant",
                SourceRelationshipId =
                    "membership-1",
                IsCurrent =
                    true
            });

        db.Add(
            new CompliancePrivilegedAssignment
            {
                TargetOrganizationId =
                    target,
                ComplianceUserId =
                    user.Id,
                SourceKey =
                    ComplianceOperationsSourceKeys.Entra,
                SourceAuthorityKey =
                    "tenant",
                SourceAssignmentId =
                    "priv-1",
                RoleStableKey =
                    "role.security.admin",
                RoleDisplayName =
                    "Security Administrator",
                AssignmentState =
                    ComplianceOperationsPrivilegedAssignmentStates
                        .Active,
                AssignmentPath =
                    ComplianceOperationsPrivilegedAssignmentPaths
                        .Direct,
                ScopeType =
                    "Directory",
                ScopeDisplayName =
                    "Tenant",
                IsPimAssignment =
                    true,
                IsCurrent =
                    true
            });

        db.Add(
            new ComplianceSharePointAccessRelationship
            {
                TargetOrganizationId =
                    target,
                PrincipalKind =
                    ComplianceOperationsPrincipalKinds.User,
                PrincipalCanonicalId =
                    user.Id,
                SourceAuthorityKey =
                    "tenant",
                SourceRelationshipId =
                    "sp-1",
                ResourceKind =
                    "Site",
                SourceResourceId =
                    "site-1",
                ResourceDisplayName =
                    "Compliance Site",
                PermissionSummaryJson =
                    """{"roles":["Read"]}""",
                FirstObservedAtUtc =
                    Now.AddDays(-30),
                LastObservedAtUtc =
                    Now,
                IsCurrent =
                    true
            });

        db.Add(
            new ComplianceSourceBinding
            {
                TargetOrganizationId =
                    target,
                SourceKey =
                    ComplianceOperationsSourceKeys.Entra,
                SourceAuthorityKey =
                    "tenant",
                ObjectKind =
                    ComplianceOperationsSourceObjectKinds.User,
                SourceObjectId =
                    "entra-user-1",
                CanonicalObjectId =
                    user.Id,
                BindingState =
                    ComplianceOperationsSourceBindingStates.Bound,
                MatchMethod =
                    "ExistingBinding",
                MatchConfidence =
                    100,
                LatestObservedAtUtc =
                    Now,
                Version =
                    2
            });

        var change =
            new ComplianceChangeReview
            {
                TargetOrganizationId =
                    target,
                FriendlyNumber =
                    "CR-240HBD",
                NormalizedChangeId =
                    Guid.NewGuid(),
                ChangeType =
                    "users.profile-changed",
                CategoryKey =
                    ComplianceOperationsChangeCategories.Users,
                SubjectObjectKind =
                    ComplianceScheduledReviewSubjectKinds.User,
                SubjectObjectId =
                    user.Id,
                Title =
                    "User profile changed",
                SourceKey =
                    ComplianceOperationsSourceKeys.Entra,
                SourceAuthorityKey =
                    "tenant",
                Status =
                    ComplianceOperationsChangeReviewStatuses.Pending,
                LinkedWorkKind =
                    ComplianceOperationsLinkedWorkKinds.Task,
                LinkedWorkId =
                    Guid.NewGuid(),
                CreatedAtUtc =
                    Now.AddDays(-2),
                UpdatedAtUtc =
                    Now.AddDays(-1)
            };

        db.Add(
            change);

        var review =
            new ComplianceScheduledReview
            {
                TargetOrganizationId =
                    target,
                FriendlyNumber =
                    "SR-240HBD",
                ReviewScheduleId =
                    Guid.NewGuid(),
                ScheduleVersionId =
                    Guid.NewGuid(),
                OccurrenceKey =
                    "2026-09-18",
                Title =
                    "User Certification",
                ScopeKey =
                    ComplianceScheduledReviewScopeKeys.Users,
                ResponsibilityArea =
                    ComplianceOperationsChangeCategories.Users,
                Status =
                    ComplianceOperationsScheduledReviewStatuses
                        .InProgress,
                ScheduledForUtc =
                    Now.AddDays(-1),
                DueAtUtc =
                    Now.AddDays(6)
            };

        db.Add(
            review);

        db.Add(
            new ComplianceScheduledReviewItem
            {
                TargetOrganizationId =
                    target,
                ScheduledReviewId =
                    review.Id,
                ScopeKey =
                    ComplianceScheduledReviewScopeKeys.Users,
                SubjectKind =
                    ComplianceScheduledReviewSubjectKinds.User,
                SubjectObjectId =
                    user.Id,
                SourceVersion =
                    user.Version,
                SourceConcurrencyToken =
                    user.ConcurrencyToken,
                SnapshotSchemaVersion =
                    1,
                SnapshotFingerprint =
                    "snapshot-1",
                SnapshotJson =
                    "{}",
                Disposition =
                    ComplianceOperationsScheduledReviewItemDispositions
                        .Pending,
                CreatedAtUtc =
                    Now.AddDays(-1),
                UpdatedAtUtc =
                    Now
            });

        db.Add(
            new ComplianceUserClassificationHistory
            {
                TargetOrganizationId =
                    target,
                ComplianceUserId =
                    user.Id,
                PreviousClassificationKey =
                    ComplianceUserClassificationKeys.Unclassified,
                ClassificationKey =
                    ComplianceUserClassificationKeys.Cui,
                Reason =
                    "Approved classification",
                ChangeReviewId =
                    change.Id,
                OccurredAtUtc =
                    Now.AddDays(-3)
            });

        await db.SaveChangesAsync();

        var result =
            await Service()
                .GetAsync(
                    db,
                    target,
                    user.Id,
                    FullPermissions());

        Assert.Equal(
            user.Id,
            result.Overview.Id);

        Assert.Equal(
            "Detail User",
            result.Overview.DisplayName);

        Assert.Single(
            result.Licenses);

        Assert.Single(
            Assert.IsAssignableFrom<
                IReadOnlyList<ComplianceOperationsUserGroupDetail>>(
                    result.Groups));

        Assert.Single(
            Assert.IsAssignableFrom<
                IReadOnlyList<
                    ComplianceOperationsUserPrivilegedAccessDetail>>(
                        result.PrivilegedAccess));

        var devices =
            Assert.IsType<
                ComplianceOperationsUserDevicesSection>(
                    result.Devices);

        Assert.False(
            devices.AssociationAvailable);

        Assert.Empty(
            devices.DeviceIds);

        Assert.Single(
            Assert.IsAssignableFrom<
                IReadOnlyList<
                    ComplianceOperationsUserSharePointAccessDetail>>(
                        result.SharePointAccess));

        Assert.Single(
            Assert.IsAssignableFrom<
                IReadOnlyList<ComplianceOperationsUserChangeDetail>>(
                    result.Changes));

        Assert.Single(
            Assert.IsAssignableFrom<
                IReadOnlyList<
                    ComplianceOperationsUserScheduledReviewDetail>>(
                        result.Reviews));

        Assert.Single(
            result.LinkedWork);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Task,
            result.LinkedWork[0].Kind);

        Assert.Single(
            result.History);

        Assert.Single(
            Assert.IsAssignableFrom<
                IReadOnlyList<ComplianceOperationsUserSourceDetail>>(
                    result.SourceDetails));
    }

    [Fact]
    public async Task
        Detail_omits_unauthorized_related_domains()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Restricted User");

        db.Add(
            user);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .GetAsync(
                    db,
                    target,
                    user.Id,
                    new[]
                    {
                        P.Workspace.View,
                        P.Users.View
                    });

        Assert.NotNull(
            result.Overview);

        Assert.NotNull(
            result.Identity);

        Assert.NotNull(
            result.Licenses);

        Assert.Null(
            result.Groups);

        Assert.Null(
            result.PrivilegedAccess);

        Assert.Null(
            result.Devices);

        Assert.Null(
            result.SharePointAccess);

        Assert.Null(
            result.Changes);

        Assert.Null(
            result.Reviews);

        Assert.Empty(
            result.LinkedWork);

        Assert.Null(
            result.SourceDetails);
    }

    [Fact]
    public async Task
        Source_details_require_explicit_users_source_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Source User");

        db.Add(
            user);

        db.Add(
            new ComplianceSourceBinding
            {
                TargetOrganizationId =
                    target,
                SourceKey =
                    ComplianceOperationsSourceKeys.Entra,
                SourceAuthorityKey =
                    "tenant",
                ObjectKind =
                    ComplianceOperationsSourceObjectKinds.User,
                SourceObjectId =
                    "source-user",
                CanonicalObjectId =
                    user.Id,
                BindingState =
                    ComplianceOperationsSourceBindingStates.Bound,
                LatestObservedAtUtc =
                    Now
            });

        await db.SaveChangesAsync();

        var denied =
            await Service()
                .GetAsync(
                    db,
                    target,
                    user.Id,
                    new[]
                    {
                        P.Workspace.View,
                        P.Users.View
                    });

        Assert.Null(
            denied.SourceDetails);

        var allowed =
            await Service()
                .GetAsync(
                    db,
                    target,
                    user.Id,
                    new[]
                    {
                        P.Workspace.View,
                        P.Users.View,
                        P.Users.ViewSourceDetails
                    });

        Assert.Single(
            Assert.IsAssignableFrom<
                IReadOnlyList<ComplianceOperationsUserSourceDetail>>(
                    allowed.SourceDetails));
    }

    [Fact]
    public async Task
        Devices_section_does_not_infer_unpersisted_user_association()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Device User");

        db.Add(
            user);

        db.Add(
            new ComplianceDevice
            {
                TargetOrganizationId =
                    target,
                DisplayName =
                    "Unrelated Device",
                HostName =
                    "device-01",
                ClassificationKey =
                    ComplianceDeviceClassificationKeys.Cui
            });

        await db.SaveChangesAsync();

        var result =
            await Service()
                .GetAsync(
                    db,
                    target,
                    user.Id,
                    new[]
                    {
                        P.Workspace.View,
                        P.Users.View,
                        P.Devices.View
                    });

        var devices =
            Assert.IsType<
                ComplianceOperationsUserDevicesSection>(
                    result.Devices);

        Assert.False(
            devices.AssociationAvailable);

        Assert.Equal(
            "CanonicalUserDeviceAssociationUnavailable",
            devices.UnavailableReason);

        Assert.Empty(
            devices.DeviceIds);
    }

    [Fact]
    public async Task
        Detail_is_target_isolated_and_deleted_users_are_not_exposed()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var otherTargetUser =
            User(
                Guid.NewGuid(),
                "Other Tenant");

        var deleted =
            User(
                target,
                "Deleted User");

        deleted.IsDeleted =
            true;

        db.AddRange(
            otherTargetUser,
            deleted);

        await db.SaveChangesAsync();

        foreach (var id in new[]
        {
            otherTargetUser.Id,
            deleted.Id
        })
        {
            var exception =
                await Assert.ThrowsAsync<
                    ComplianceOperationsUsersReadException>(
                        () =>
                            Service()
                                .GetAsync(
                                    db,
                                    target,
                                    id,
                                    FullPermissions()));

            Assert.Equal(
                404,
                exception.StatusCode);

            Assert.Equal(
                "compliance.users.not_found",
                exception.Code);
        }
    }

    private static ComplianceUser User(
        Guid target,
        string name) =>
        new()
        {
            TargetOrganizationId =
                target,
            DisplayName =
                name,
            UserPrincipalName =
                name
                    .Replace(
                        " ",
                        ".")
                    .ToLowerInvariant() +
                "@example.com",
            Email =
                name
                    .Replace(
                        " ",
                        ".")
                    .ToLowerInvariant() +
                "@example.com",
            UserType =
                "Member",
            Status =
                "Enabled",
            ClassificationKey =
                ComplianceUserClassificationKeys.Cui,
            Department =
                "Security",
            LastSignInAtUtc =
                Now.AddDays(-1),
            LastNonInteractiveSignInAtUtc =
                Now.AddHours(-12),
            SourceCreatedAtUtc =
                Now.AddDays(-100),
            FirstObservedAtUtc =
                Now.AddDays(-90),
            LastObservedAtUtc =
                Now,
            UpdatedAtUtc =
                Now
        };

    private static string[] FullPermissions() =>
    [
        P.Workspace.View,
        P.Users.View,
        P.Users.ViewSourceDetails,
        P.Groups.View,
        P.PrivilegedAccess.View,
        P.Devices.View,
        P.ChangeReviews.View,
        P.ScheduledReviews.View,
        ArtyPermissions.Work.View,
        ArtyPermissions.Finding.View,
        ArtyPermissions.Poam.View
    ];

    private static ComplianceOperationsUserDetailReadService
        Service() =>
        new();

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hbd-user-detail-" +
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
            18,
            0,
            0,
            DateTimeKind.Utc);
}