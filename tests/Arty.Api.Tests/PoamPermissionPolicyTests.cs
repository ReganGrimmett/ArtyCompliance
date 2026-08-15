using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Poam;

public sealed class PoamPermissionPolicyTests
{
    [Fact]
    public void ExternalAssessor_CanOnlyViewPoam()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Poam.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Create,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Validate,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Close,
            effective);
    }

    [Fact]
    public void ExternalConsultant_CannotValidateOrClosePoam()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Poam.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Poam.Create,
            effective);

        Assert.Contains(
            ArtyPermissions.Poam.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Validate,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Close,
            effective);
    }

    [Fact]
    public void ExternalReviewer_CanValidateButCannotManageOrClosePoam()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Poam.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Poam.Validate,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Create,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Poam.Close,
            effective);
    }
}