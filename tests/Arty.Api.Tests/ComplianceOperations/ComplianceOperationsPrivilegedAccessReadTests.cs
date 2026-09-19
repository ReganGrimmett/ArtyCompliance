using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsPrivilegedAccessReadTests
{
    [Fact]
    public async Task List_requires_privileged_access_view()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsGroupsPrivilegedReadException>(
                () =>
                    new ComplianceOperationsPrivilegedAccessReadService()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            new[]
                            {
                                P.Workspace.View
                            },
                            new()));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task List_projects_state_path_and_target_isolation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Alice");

        db.Add(
            user);

        db.Add(
            Assignment(
                target,
                user.Id,
                "Global Administrator",
                ComplianceOperationsPrivilegedAssignmentStates.Active,
                ComplianceOperationsPrivilegedAssignmentPaths.Direct));

        db.Add(
            Assignment(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Foreign Role",
                ComplianceOperationsPrivilegedAssignmentStates.Active,
                ComplianceOperationsPrivilegedAssignmentPaths.Direct));

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsPrivilegedAccessReadService()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new());

        Assert.Equal(
            1,
            result.Summary.TotalAssignments);

        Assert.Equal(
            1,
            result.Summary.ActiveAssignments);

        Assert.Equal(
            1,
            result.Summary.DirectAssignments);

        Assert.Single(
            result.Items);
    }

    [Fact]
    public async Task Privileged_surface_projects_canonical_user_identity()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Alice");

        var assignment =
            Assignment(
                target,
                user.Id,
                "Global Administrator",
                ComplianceOperationsPrivilegedAssignmentStates.Active,
                ComplianceOperationsPrivilegedAssignmentPaths.Direct);

        db.AddRange(
            user,
            assignment);

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsPrivilegedAccessReadService()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new());

        var item =
            Assert.Single(
                result.Items);

        Assert.True(
            item.CanonicalUserAvailable);

        Assert.Equal(
            "Alice",
            item.UserDisplayName);
    }

    [Fact]
    public async Task Group_identity_is_hidden_without_groups_view()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Alice");

        var group =
            Group(
                target,
                "Privileged Operators");

        var assignment =
            Assignment(
                target,
                user.Id,
                "Global Administrator",
                ComplianceOperationsPrivilegedAssignmentStates.Eligible,
                ComplianceOperationsPrivilegedAssignmentPaths.GroupBased);

        assignment.ComplianceGroupId =
            group.Id;

        db.AddRange(
            user,
            group,
            assignment);

        await db.SaveChangesAsync();

        var result =
            await new
                ComplianceOperationsPrivilegedAccessDetailReadService()
                .GetAsync(
                    db,
                    target,
                    assignment.Id,
                    ViewPermissions());

        Assert.False(
            result.Group.Visible);

        Assert.Null(
            result.Group.ComplianceGroupId);

        Assert.Null(
            result.Group.DisplayName);
    }

    [Fact]
    public async Task Group_identity_is_visible_with_groups_view()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Alice");

        var group =
            Group(
                target,
                "Privileged Operators");

        var assignment =
            Assignment(
                target,
                user.Id,
                "Global Administrator",
                ComplianceOperationsPrivilegedAssignmentStates.Eligible,
                ComplianceOperationsPrivilegedAssignmentPaths.GroupBased);

        assignment.ComplianceGroupId =
            group.Id;

        db.AddRange(
            user,
            group,
            assignment);

        await db.SaveChangesAsync();

        var result =
            await new
                ComplianceOperationsPrivilegedAccessDetailReadService()
                .GetAsync(
                    db,
                    target,
                    assignment.Id,
                    ViewPermissions()
                        .Append(
                            P.Groups.View)
                        .ToArray());

        Assert.True(
            result.Group.Visible);

        Assert.Equal(
            group.Id,
            result.Group.ComplianceGroupId);

        Assert.Equal(
            "Privileged Operators",
            result.Group.DisplayName);
    }

    [Fact]
    public async Task Pending_review_filter_requires_change_review_visibility()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsGroupsPrivilegedReadException>(
                () =>
                    new ComplianceOperationsPrivilegedAccessReadService()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            ViewPermissions(),
                            new(
                                PendingReviewOnly:
                                    true)));

        Assert.Equal(
            403,
            exception.StatusCode);

        Assert.Equal(
            "compliance.privileged_access.pending_review_filter_denied",
            exception.Code);
    }

    [Fact]
    public async Task Source_details_require_privileged_source_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            User(
                target,
                "Alice");

        var assignment =
            Assignment(
                target,
                user.Id,
                "Global Administrator",
                ComplianceOperationsPrivilegedAssignmentStates.Active,
                ComplianceOperationsPrivilegedAssignmentPaths.Direct);

        db.AddRange(
            user,
            assignment);

        await db.SaveChangesAsync();

        var hidden =
            await new
                ComplianceOperationsPrivilegedAccessDetailReadService()
                .GetAsync(
                    db,
                    target,
                    assignment.Id,
                    ViewPermissions());

        Assert.Null(
            hidden.SourceDetails);

        var visible =
            await new
                ComplianceOperationsPrivilegedAccessDetailReadService()
                .GetAsync(
                    db,
                    target,
                    assignment.Id,
                    ViewPermissions()
                        .Append(
                            P.PrivilegedAccess.ViewSourceDetails)
                        .ToArray());

        Assert.NotNull(
            visible.SourceDetails);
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
                $"{name.ToLowerInvariant()}@contoso.test",
            AggregateFingerprint =
                Guid.NewGuid()
                    .ToString("N")
        };

    private static ComplianceGroup Group(
        Guid target,
        string name) =>
        new()
        {
            TargetOrganizationId =
                target,
            DisplayName =
                name,
            GroupType =
                "Security",
            MembershipType =
                "Assigned",
            IsSecurityEnabled =
                true,
            AggregateFingerprint =
                Guid.NewGuid()
                    .ToString("N")
        };

    private static CompliancePrivilegedAssignment Assignment(
        Guid target,
        Guid userId,
        string role,
        string state,
        string path) =>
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
                role
                    .ToLowerInvariant()
                    .Replace(
                        " ",
                        "-"),
            RoleDisplayName =
                role,
            AssignmentState =
                state,
            AssignmentPath =
                path,
            IsPimAssignment =
                state ==
                ComplianceOperationsPrivilegedAssignmentStates
                    .Eligible,
            ContentFingerprint =
                Guid.NewGuid()
                    .ToString("N"),
            IsCurrent =
                true
        };

    private static string[] ViewPermissions() =>
    [
        P.Workspace.View,
        P.PrivilegedAccess.View
    ];

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hdb-privileged-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}