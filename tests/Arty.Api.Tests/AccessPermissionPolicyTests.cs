using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Security;

public sealed class AccessPermissionPolicyTests
{
    [Fact]
    public void DirectMember_PreservesKnownRolePermissions()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.DirectMember,
                null,
                new[]
                {
                    ArtyPermissions.Organization.Manage,
                    ArtyPermissions.Artifact.Approve,
                    "unknown.permission"
                });

        Assert.True(
            effective.SetEquals(
                new[]
                {
                    ArtyPermissions.Organization.Manage,
                    ArtyPermissions.Artifact.Approve
                }));
    }

        [Fact]
    public void ExternalConsultant_AllowsScopedExecutionEditing()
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
    public void ExternalAssessor_AllowsScopedDeterminationOnly()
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
    public void ExternalConsultant_CannotAdminUsersOrApproveArtifacts()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Assessment.Manage,
            effective);

        Assert.Contains(
            ArtyPermissions.Artifact.Upload,
            effective);

        Assert.Contains(
            ArtyPermissions.Report.Export,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Organization.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Users.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact.Approve,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact.Review,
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

[Fact]
    public void ExternalMissingDesignation_HasNoPermissions()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                null,
                ArtyPermissions.All);

        Assert.Empty(effective);
    }

    [Fact]
    public void ExternalGrantShape_RequiresDesignation()
    {
        Assert.False(
            AccessPermissionPolicy
                .IsValidExternalGrantShape(
                    null,
                    null,
                    null));
    }

    [Fact]
    public void ExternalGrantShape_RejectsActorOrRelationship()
    {
        Assert.False(
            AccessPermissionPolicy
                .IsValidExternalGrantShape(
                    AccessDesignation.Assessor,
                    Guid.NewGuid(),
                    null));

        Assert.False(
            AccessPermissionPolicy
                .IsValidExternalGrantShape(
                    AccessDesignation.Assessor,
                    null,
                    Guid.NewGuid()));

        Assert.True(
            AccessPermissionPolicy
                .IsValidExternalGrantShape(
                    AccessDesignation.Assessor,
                    null,
                    null));
    }
}
