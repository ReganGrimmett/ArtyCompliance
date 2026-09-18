using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsUsersReadTests
{
    [Fact]
    public async Task
        List_projects_summary_relationship_counts_and_review_state()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var alice =
            User(
                target,
                "Alice Admin",
                "alice@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                "Security",
                Now.AddDays(-5));

        var bob =
            User(
                target,
                "Bob Guest",
                "bob@example.com",
                "Guest",
                "Disabled",
                ComplianceUserClassificationKeys.Unclassified,
                "Operations",
                Now.AddDays(-10));

        var carol =
            User(
                target,
                "Carol Old",
                "carol@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Spa,
                "Security",
                Now.AddDays(-90));

        db.AddRange(
            alice,
            bob,
            carol);

        db.AddRange(
            new ComplianceUserLicense
            {
                TargetOrganizationId =
                    target,
                ComplianceUserId =
                    alice.Id,
                SourceLicenseId =
                    "lic-1",
                IsCurrent =
                    true
            },
            new ComplianceUserLicense
            {
                TargetOrganizationId =
                    target,
                ComplianceUserId =
                    alice.Id,
                SourceLicenseId =
                    "lic-2",
                IsCurrent =
                    true
            },
            new ComplianceUserLicense
            {
                TargetOrganizationId =
                    target,
                ComplianceUserId =
                    alice.Id,
                SourceLicenseId =
                    "old-license",
                IsCurrent =
                    false
            });

        db.AddRange(
            Membership(
                target,
                alice.Id,
                true),
            Membership(
                target,
                alice.Id,
                true),
            Membership(
                target,
                alice.Id,
                false));

        db.AddRange(
            Privileged(
                target,
                alice.Id,
                true),
            Privileged(
                target,
                alice.Id,
                false));

        db.AddRange(
            PendingReview(
                target,
                alice.Id),
            PendingReview(
                target,
                bob.Id));

        db.AddRange(
            ScheduledItem(
                target,
                alice.Id,
                ComplianceOperationsScheduledReviewItemDispositions
                    .Approved,
                Now.AddDays(-10)),
            ScheduledItem(
                target,
                alice.Id,
                ComplianceOperationsScheduledReviewItemDispositions
                    .Pending,
                Now.AddDays(-2)));

        AddInactivitySettings(
            db,
            target,
            30);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ListAsync(
                    db,
                    target,
                    FullPermissions(),
                    new(
                        PageSize:
                            10),
                    Now);

        Assert.Equal(
            3,
            result.Summary.TotalUsers);

        Assert.Equal(
            2,
            result.Summary.ActiveUsers);

        Assert.Equal(
            1,
            result.Summary.GuestUsers);

        Assert.Equal(
            1,
            result.Summary.DisabledUsers);

        Assert.Equal(
            1,
            result.Summary.InactiveUsers);

        Assert.Equal(
            2,
            result.Summary.PendingReviewUsers);

        var projectedAlice =
            Assert.Single(
                result.Items,
                value =>
                    value.Id ==
                    alice.Id);

        Assert.Equal(
            2,
            projectedAlice.LicenseCount);

        Assert.Equal(
            2,
            projectedAlice.GroupCount);

        Assert.Equal(
            1,
            projectedAlice.PrivilegedRoleCount);

        Assert.Equal(
            ComplianceOperationsScheduledReviewItemDispositions
                .Pending,
            projectedAlice.ReviewStatus);

        Assert.Equal(
            Now.AddDays(-10),
            projectedAlice.LastReviewedAtUtc);
    }

    [Fact]
    public async Task
        Search_filters_sort_and_page_are_server_query_contracts()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        db.AddRange(
            User(
                target,
                "Zulu User",
                "zulu@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                "Security",
                Now.AddDays(-2)),
            User(
                target,
                "Alpha Guest",
                "alpha@example.com",
                "Guest",
                "Enabled",
                ComplianceUserClassificationKeys.Spa,
                "Security",
                Now.AddDays(-3)),
            User(
                target,
                "Beta User",
                "beta@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                "Finance",
                Now.AddDays(-4)));

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ListAsync(
                    db,
                    target,
                    FullPermissions(),
                    new(
                        Search:
                            "example.com",
                        Statuses:
                            "Enabled",
                        UserTypes:
                            "Member",
                        ClassificationKeys:
                            "CUI",
                        Page:
                            1,
                        PageSize:
                            1,
                        Sort:
                            "name",
                        Direction:
                            "desc"),
                    Now);

        Assert.Equal(
            2,
            result.TotalCount);

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            "Zulu User",
            item.DisplayName);

        Assert.Equal(
            1,
            result.Page);

        Assert.Equal(
            1,
            result.PageSize);

        Assert.Equal(
            "name",
            result.Sort);

        Assert.Equal(
            "desc",
            result.Direction);
    }

    [Fact]
    public async Task
        Inactivity_filter_uses_configured_canonical_threshold()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        db.AddRange(
            User(
                target,
                "Recent",
                "recent@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                null,
                Now.AddDays(-5)),
            User(
                target,
                "Old",
                "old@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                null,
                Now.AddDays(-70)));

        AddInactivitySettings(
            db,
            target,
            30);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ListAsync(
                    db,
                    target,
                    FullPermissions(),
                    new(
                        InactiveOnly:
                            true),
                    Now);

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            "Old",
            item.DisplayName);

        Assert.Equal(
            70,
            item.InactiveDays);

        Assert.Equal(
            1,
            result.Summary.InactiveUsers);
    }

    [Fact]
    public async Task
        Unconfigured_inactivity_is_not_invented()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        db.Add(
            User(
                target,
                "User",
                "user@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                null,
                Now.AddDays(-100)));

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ListAsync(
                    db,
                    target,
                    FullPermissions(),
                    new(),
                    Now);

        Assert.Null(
            result.Summary.InactiveUsers);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsUsersReadException>(
                    () =>
                        Service()
                            .ListAsync(
                                db,
                                target,
                                FullPermissions(),
                                new(
                                    InactiveOnly:
                                        true),
                                Now));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "compliance.users.inactivity_not_configured",
            exception.Code);
    }

    [Fact]
    public async Task
        Restricted_relationship_and_review_fields_fail_closed()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Restricted",
                "restricted@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                null,
                Now.AddDays(-5));

        db.Add(
            user);

        db.Add(
            Membership(
                target,
                user.Id,
                true));

        db.Add(
            Privileged(
                target,
                user.Id,
                true));

        db.Add(
            PendingReview(
                target,
                user.Id));

        db.Add(
            ScheduledItem(
                target,
                user.Id,
                ComplianceOperationsScheduledReviewItemDispositions
                    .Approved,
                Now.AddDays(-3)));

        await db.SaveChangesAsync();

        var permissions =
            new[]
            {
                P.Workspace.View,
                P.Users.View
            };

        var result =
            await Service()
                .ListAsync(
                    db,
                    target,
                    permissions,
                    new(),
                    Now);

        var item =
            Assert.Single(
                result.Items);

        Assert.Null(
            item.GroupCount);

        Assert.Null(
            item.PrivilegedRoleCount);

        Assert.Null(
            item.LastReviewedAtUtc);

        Assert.Null(
            item.ReviewStatus);

        Assert.Null(
            result.Summary.PendingReviewUsers);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsUsersReadException>(
                    () =>
                        Service()
                            .ListAsync(
                                db,
                                target,
                                permissions,
                                new(
                                    PendingReviewOnly:
                                        true),
                                Now));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        Target_isolation_excludes_other_organization_users()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        db.Add(
            User(
                target,
                "Target User",
                "target@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                null,
                Now.AddDays(-1)));

        db.Add(
            User(
                Guid.NewGuid(),
                "Other Tenant User",
                "other@example.com",
                "Member",
                "Enabled",
                ComplianceUserClassificationKeys.Cui,
                null,
                Now.AddDays(-1)));

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ListAsync(
                    db,
                    target,
                    FullPermissions(),
                    new(),
                    Now);

        Assert.Equal(
            1,
            result.TotalCount);

        Assert.Equal(
            "Target User",
            Assert.Single(
                result.Items)
                .DisplayName);
    }

    [Fact]
    public async Task
        Invalid_query_and_missing_users_permission_fail_closed()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var invalidSort =
            await Assert.ThrowsAsync<
                ComplianceOperationsUsersReadException>(
                    () =>
                        Service()
                            .ListAsync(
                                db,
                                target,
                                FullPermissions(),
                                new(
                                    Sort:
                                        "manager"),
                                Now));

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            invalidSort.StatusCode);

        var missingPermission =
            await Assert.ThrowsAsync<
                ComplianceOperationsUsersReadException>(
                    () =>
                        Service()
                            .ListAsync(
                                db,
                                target,
                                new[]
                                {
                                    P.Workspace.View
                                },
                                new(),
                                Now));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            missingPermission.StatusCode);
    }

    private static ComplianceUser User(
        Guid target,
        string displayName,
        string upn,
        string userType,
        string status,
        string classification,
        string? department,
        DateTime lastSignInAtUtc) =>
        new()
        {
            TargetOrganizationId =
                target,
            DisplayName =
                displayName,
            UserPrincipalName =
                upn,
            Email =
                upn,
            UserType =
                userType,
            Status =
                status,
            ClassificationKey =
                classification,
            Department =
                department,
            LastSignInAtUtc =
                lastSignInAtUtc,
            SourceCreatedAtUtc =
                lastSignInAtUtc.AddDays(-30),
            FirstObservedAtUtc =
                lastSignInAtUtc.AddDays(-30),
            LastObservedAtUtc =
                Now
        };

    private static ComplianceGroupMembership Membership(
        Guid target,
        Guid userId,
        bool current) =>
        new()
        {
            TargetOrganizationId =
                target,
            ComplianceGroupId =
                Guid.NewGuid(),
            MemberKind =
                ComplianceOperationsPrincipalKinds.User,
            MemberCanonicalId =
                userId,
            MembershipType =
                "Assigned",
            SourceRelationshipId =
                Guid.NewGuid()
                    .ToString("N"),
            IsCurrent =
                current
        };

    private static CompliancePrivilegedAssignment Privileged(
        Guid target,
        Guid userId,
        bool current) =>
        new()
        {
            TargetOrganizationId =
                target,
            ComplianceUserId =
                userId,
            SourceKey =
                ComplianceOperationsSourceKeys.Entra,
            SourceAuthorityKey =
                "tenant",
            SourceAssignmentId =
                Guid.NewGuid()
                    .ToString("N"),
            RoleStableKey =
                "role.test",
            RoleDisplayName =
                "Test Role",
            AssignmentState =
                ComplianceOperationsPrivilegedAssignmentStates
                    .Active,
            AssignmentPath =
                ComplianceOperationsPrivilegedAssignmentPaths
                    .Direct,
            IsCurrent =
                current
        };

    private static ComplianceChangeReview PendingReview(
        Guid target,
        Guid userId) =>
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
                "users.profile-changed",
            CategoryKey =
                ComplianceOperationsChangeCategories.Users,
            SubjectObjectKind =
                ComplianceScheduledReviewSubjectKinds.User,
            SubjectObjectId =
                userId,
            Title =
                "User review",
            SourceKey =
                ComplianceOperationsSourceKeys.Entra,
            SourceAuthorityKey =
                "tenant",
            Status =
                ComplianceOperationsChangeReviewStatuses
                    .Pending,
            DetectedAtUtc =
                Now.AddDays(-1)
        };

    private static ComplianceScheduledReviewItem ScheduledItem(
        Guid target,
        Guid userId,
        string disposition,
        DateTime updatedAtUtc) =>
        new()
        {
            TargetOrganizationId =
                target,
            ScheduledReviewId =
                Guid.NewGuid(),
            ScopeKey =
                ComplianceScheduledReviewScopeKeys.Users,
            SubjectKind =
                ComplianceScheduledReviewSubjectKinds.User,
            SubjectObjectId =
                userId,
            SourceVersion =
                1,
            SourceConcurrencyToken =
                Guid.NewGuid(),
            SnapshotSchemaVersion =
                1,
            SnapshotFingerprint =
                Guid.NewGuid()
                    .ToString("N"),
            SnapshotJson =
                "{}",
            Disposition =
                disposition,
            CreatedAtUtc =
                updatedAtUtc,
            UpdatedAtUtc =
                updatedAtUtc
        };

    private static void AddInactivitySettings(
        TenantDbContext db,
        Guid target,
        int days)
    {
        var configuration =
            JsonSerializer.Serialize(
                new ComplianceInactivityRulesConfiguration
                {
                    UserInactiveDays =
                        days,
                    DeviceInactiveDays =
                        null,
                    RequireReview =
                        true,
                    ExcludedCanonicalUserIds =
                        [],
                    ExcludedCanonicalDeviceIds =
                        [],
                    ExcludedAccountReviewRecurrenceRule =
                        null
                },
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        db.Set<ComplianceOperationsSettingsSection>()
            .Add(
                new ComplianceOperationsSettingsSection
                {
                    TargetOrganizationId =
                        target,
                    SectionKey =
                        ComplianceOperationsSettingsSectionKeys
                            .InactivityRules,
                    SchemaVersion =
                        1,
                    ConfigurationJson =
                        configuration,
                    Version =
                        1,
                    ConcurrencyToken =
                        Guid.NewGuid()
                });
    }

    private static string[] FullPermissions() =>
    [
        P.Workspace.View,
        P.Users.View,
        P.Groups.View,
        P.PrivilegedAccess.View,
        P.ChangeReviews.View,
        P.ScheduledReviews.View
    ];

    private static ComplianceOperationsUsersReadService
        Service() =>
        new();

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hbb-users-" +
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
            17,
            30,
            0,
            DateTimeKind.Utc);
}