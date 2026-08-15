using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.WorkManagement;

public sealed class WorkManagementPermissionPolicyTests
{
    [Fact]
    public void ExternalAssessor_IsReadOnly()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Work.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Work.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Work.Assign,
            effective);
    }

    [Fact]
    public void ExternalConsultant_CanManageAndAssign()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Work.View,
            effective);

        Assert.Contains(
            ArtyPermissions.Work.Create,
            effective);

        Assert.Contains(
            ArtyPermissions.Work.Manage,
            effective);

        Assert.Contains(
            ArtyPermissions.Work.Assign,
            effective);
    }

    [Fact]
    public void ExternalReviewer_IsReadOnly()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Work.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Work.Create,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Work.Assign,
            effective);
    }
}