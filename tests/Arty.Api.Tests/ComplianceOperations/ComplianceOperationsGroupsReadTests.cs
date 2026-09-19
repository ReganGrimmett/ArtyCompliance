using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsGroupsReadTests
{
    [Fact]
    public async Task List_requires_groups_view_permission()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsGroupsPrivilegedReadException>(
                () =>
                    new ComplianceOperationsGroupsReadService()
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
    public async Task List_is_target_isolated()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        db.Add(
            Group(
                target,
                "Security Team"));

        db.Add(
            Group(
                Guid.NewGuid(),
                "Foreign Group"));

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsGroupsReadService()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new());

        Assert.Equal(
            1,
            result.Summary.TotalGroups);

        Assert.Single(
            result.Items);

        Assert.Equal(
            "Security Team",
            result.Items[0].DisplayName);
    }

    [Fact]
    public async Task User_members_are_hidden_without_users_view()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var group =
            Group(
                target,
                "Security Team");

        var user =
            User(
                target,
                "Alice");

        db.AddRange(
            group,
            user);

        db.Add(
            Membership(
                target,
                group.Id,
                ComplianceOperationsPrincipalKinds.User,
                user.Id));

        await db.SaveChangesAsync();

        var detail =
            await new ComplianceOperationsGroupDetailReadService()
                .GetAsync(
                    db,
                    target,
                    group.Id,
                    ViewPermissions());

        Assert.False(
            detail.UserMembersVisible);

        Assert.Null(
            detail.UserMembers);

        Assert.False(
            detail.OwnersVisible);
    }

    [Fact]
    public async Task Nested_groups_are_canonical_and_user_members_require_user_view()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var parent =
            Group(
                target,
                "Parent");

        var child =
            Group(
                target,
                "Child");

        var user =
            User(
                target,
                "Alice");

        db.AddRange(
            parent,
            child,
            user);

        db.AddRange(
            Membership(
                target,
                parent.Id,
                ComplianceOperationsPrincipalKinds.Group,
                child.Id),
            Membership(
                target,
                parent.Id,
                ComplianceOperationsPrincipalKinds.User,
                user.Id));

        await db.SaveChangesAsync();

        var permissions =
            ViewPermissions()
                .Append(
                    P.Users.View)
                .ToArray();

        var detail =
            await new ComplianceOperationsGroupDetailReadService()
                .GetAsync(
                    db,
                    target,
                    parent.Id,
                    permissions);

        Assert.True(
            detail.UserMembersVisible);

        Assert.NotNull(
            detail.UserMembers);

        Assert.Single(
            detail.UserMembers!);

        var nested =
            Assert.Single(
                detail.NestedGroupMembers);

        Assert.Equal(
            child.Id,
            nested.MemberCanonicalId);

        Assert.Equal(
            "Child",
            nested.DisplayName);
    }

    [Fact]
    public async Task Privileged_only_filter_requires_privileged_access_view()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsGroupsPrivilegedReadException>(
                () =>
                    new ComplianceOperationsGroupsReadService()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            ViewPermissions(),
                            new(
                                PrivilegedOnly:
                                    true)));

        Assert.Equal(
            403,
            exception.StatusCode);

        Assert.Equal(
            "compliance.groups.privileged_filter_denied",
            exception.Code);
    }

    [Fact]
    public async Task Group_change_lineage_resolves_membership_subject_to_group()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var group =
            Group(
                target,
                "Security Team");

        var user =
            User(
                target,
                "Alice");

        var membership =
            Membership(
                target,
                group.Id,
                ComplianceOperationsPrincipalKinds.User,
                user.Id);

        db.AddRange(
            group,
            user,
            membership);

        db.Add(
            new ComplianceChangeReview
            {
                TargetOrganizationId =
                    target,
                FriendlyNumber =
                    "CR-0001",
                NormalizedChangeId =
                    Guid.NewGuid(),
                ChangeType =
                    "groups.member-added",
                CategoryKey =
                    ComplianceOperationsChangeCategories.Groups,
                SubjectObjectKind =
                    ComplianceOperationsSourceObjectKinds
                        .GroupMembership,
                SubjectObjectId =
                    membership.Id,
                Title =
                    "Group member added",
                SourceKey =
                    ComplianceOperationsSourceKeys.Entra,
                SourceAuthorityKey =
                    "tenant",
                Status =
                    ComplianceOperationsChangeReviewStatuses.Pending
            });

        await db.SaveChangesAsync();

        var permissions =
            ViewPermissions()
                .Append(
                    P.ChangeReviews.View)
                .ToArray();

        var detail =
            await new ComplianceOperationsGroupDetailReadService()
                .GetAsync(
                    db,
                    target,
                    group.Id,
                    permissions);

        Assert.NotNull(
            detail.Changes);

        var change =
            Assert.Single(
                detail.Changes!);

        Assert.Equal(
            membership.Id,
            change.SubjectObjectId);

        Assert.Equal(
            ComplianceOperationsSourceObjectKinds.GroupMembership,
            change.SubjectObjectKind);
    }

    [Fact]
    public async Task Source_details_require_group_source_details_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var group =
            Group(
                target,
                "Security Team");

        db.Add(
            group);

        await db.SaveChangesAsync();

        var hidden =
            await new ComplianceOperationsGroupDetailReadService()
                .GetAsync(
                    db,
                    target,
                    group.Id,
                    ViewPermissions());

        Assert.Null(
            hidden.SourceDetails);

        var visible =
            await new ComplianceOperationsGroupDetailReadService()
                .GetAsync(
                    db,
                    target,
                    group.Id,
                    ViewPermissions()
                        .Append(
                            P.Groups.ViewSourceDetails)
                        .ToArray());

        Assert.NotNull(
            visible.SourceDetails);
    }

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

    private static ComplianceGroupMembership Membership(
        Guid target,
        Guid groupId,
        string kind,
        Guid memberId) =>
        new()
        {
            TargetOrganizationId =
                target,
            ComplianceGroupId =
                groupId,
            MemberKind =
                kind,
            MemberCanonicalId =
                memberId,
            MembershipType =
                "Direct",
            SourceKey =
                ComplianceOperationsSourceKeys.Entra,
            SourceAuthorityKey =
                "tenant",
            SourceRelationshipId =
                Guid.NewGuid()
                    .ToString("N"),
            IsCurrent =
                true
        };

    private static string[] ViewPermissions() =>
    [
        P.Workspace.View,
        P.Groups.View
    ];

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hdb-groups-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}