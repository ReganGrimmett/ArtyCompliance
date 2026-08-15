using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Findings;

public sealed class FindingPermissionPolicyTests
{
    [Fact]
    public void ExternalAssessor_CanViewButCannotModifyFindings()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Finding.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Create,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Review,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Close,
            effective);
    }

    [Fact]
    public void ExternalConsultant_CannotReviewOrCloseFindings()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Finding.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Finding.Create,
            effective);

        Assert.Contains(
            ArtyPermissions.Finding.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Review,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Close,
            effective);
    }

    [Fact]
    public void ExternalReviewer_CanReviewButCannotManageOrCloseFindings()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Finding.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Finding.Review,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Create,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Finding.Close,
            effective);
    }
}