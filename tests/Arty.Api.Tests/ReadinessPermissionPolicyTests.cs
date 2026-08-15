using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Readiness;

public sealed class ReadinessPermissionPolicyTests
{
    [Fact]
    public void ExternalAssessor_CanViewButNotRecalculate()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Readiness.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Readiness.Recalculate,
            effective);
    }

    [Fact]
    public void ExternalConsultant_CanRecalculate()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Readiness.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Readiness.Recalculate,
            effective);
    }

    [Fact]
    public void ExternalReviewer_CannotRecalculate()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Readiness.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Readiness.Recalculate,
            effective);
    }
}