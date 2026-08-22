using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Assurance;

public sealed class AssurancePermissionBoundaryTests
{
    private static readonly string[]
        AllAssurancePermissions =
        {
            ArtyPermissions.Assurance.View,
            ArtyPermissions.Assurance.Comment,
            ArtyPermissions.Assurance.Review,
            ArtyPermissions.Assurance.Manage,
            ArtyPermissions.Assurance.ManageGrants
        };

    [Fact]
    public void Direct_member_can_retain_all_assurance_permissions()
    {
        AssertSet(
            AllAssurancePermissions,
            AccessPermissionPolicy.Apply(
                AccessPath.DirectMember,
                null,
                AllAssurancePermissions));
    }

    [Fact]
    public void External_assessor_can_view_comment_and_review_only()
    {
        AssertSet(
            new[]
            {
                ArtyPermissions.Assurance.View,
                ArtyPermissions.Assurance.Comment,
                ArtyPermissions.Assurance.Review
            },
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                AllAssurancePermissions));
    }

    [Fact]
    public void External_consultant_can_view_and_comment_only()
    {
        AssertSet(
            new[]
            {
                ArtyPermissions.Assurance.View,
                ArtyPermissions.Assurance.Comment
            },
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                AllAssurancePermissions));
    }

    [Fact]
    public void External_reviewer_can_view_comment_and_review_only()
    {
        AssertSet(
            new[]
            {
                ArtyPermissions.Assurance.View,
                ArtyPermissions.Assurance.Comment,
                ArtyPermissions.Assurance.Review
            },
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                AllAssurancePermissions));
    }

    [Fact]
    public void External_other_is_assurance_read_only()
    {
        AssertSet(
            new[]
            {
                ArtyPermissions.Assurance.View
            },
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Other,
                AllAssurancePermissions));
    }

    private static void AssertSet(
        IEnumerable<string> expected,
        IReadOnlySet<string> actual)
    {
        var expectedSet =
            expected.ToHashSet(
                StringComparer.Ordinal);

        Assert.True(
            expectedSet.SetEquals(actual),
            $"Expected [{string.Join(", ", expectedSet.OrderBy(x => x))}] but received [{string.Join(", ", actual.OrderBy(x => x))}].");
    }
}