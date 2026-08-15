using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests;

public sealed class AssessmentExecutionPermissionPolicyTests
{
    [Fact]
    public void ExternalAssessor_CanViewAndDetermineButCannotEdit()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.AssessmentExecution.View,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentExecution.Determine,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentExecution.Edit,
            effective);
    }

    [Fact]
    public void ExternalConsultant_CanViewAndEditButCannotDetermine()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.AssessmentExecution.View,
            effective);

        Assert.Contains(
            ArtyPermissions.AssessmentExecution.Edit,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentExecution.Determine,
            effective);
    }

    [Fact]
    public void ExternalReviewer_HasExecutionReadOnlyAccess()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.AssessmentExecution.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentExecution.Edit,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentExecution.Determine,
            effective);
    }

    [Fact]
    public void ExternalOther_HasExecutionReadOnlyAccess()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Other,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.AssessmentExecution.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentExecution.Edit,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.AssessmentExecution.Determine,
            effective);
    }
}