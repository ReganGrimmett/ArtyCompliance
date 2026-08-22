using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Ssp;

public sealed class SspPermissionBoundaryTests
{
    private static readonly string[]
        AllSspPermissions =
        {
            ArtyPermissions.Ssp.View,
            ArtyPermissions.Ssp.Edit,
            ArtyPermissions.Ssp.Generate,
            ArtyPermissions.Ssp.Review,
            ArtyPermissions.Ssp.Approve,
            ArtyPermissions.Ssp.Finalize
        };

    [Fact]
    public void Direct_member_can_retain_all_ssp_permissions()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.DirectMember,
                designation:
                    null,
                AllSspPermissions);

        AssertSet(
            AllSspPermissions,
            effective);
    }

    [Fact]
    public void Provider_delegated_can_retain_all_ssp_permissions()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ProviderDelegated,
                designation:
                    null,
                AllSspPermissions);

        AssertSet(
            AllSspPermissions,
            effective);
    }

    [Fact]
    public void External_assessor_is_ssp_read_only()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                AllSspPermissions);

        AssertSet(
            new[]
            {
                ArtyPermissions.Ssp.View
            },
            effective);
    }

    [Fact]
    public void External_consultant_can_author_but_not_approve_or_finalize_ssp()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                AllSspPermissions);

        AssertSet(
            new[]
            {
                ArtyPermissions.Ssp.View,
                ArtyPermissions.Ssp.Edit,
                ArtyPermissions.Ssp.Generate
            },
            effective);
    }

    [Fact]
    public void External_reviewer_can_view_and_review_only()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                AllSspPermissions);

        AssertSet(
            new[]
            {
                ArtyPermissions.Ssp.View,
                ArtyPermissions.Ssp.Review
            },
            effective);
    }

    [Fact]
    public void External_other_is_ssp_read_only()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Other,
                AllSspPermissions);

        AssertSet(
            new[]
            {
                ArtyPermissions.Ssp.View
            },
            effective);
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