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
    public void ProviderDelegated_RemainsGrantAndRoleControlled()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ProviderDelegated,
                AccessDesignation.Consultant,
                new[]
                {
                    ArtyPermissions.Organization.Manage,
                    ArtyPermissions.Users.Manage,
                    ArtyPermissions.Artifact.Approve
                });

        Assert.True(
            effective.SetEquals(
                new[]
                {
                    ArtyPermissions.Organization.Manage,
                    ArtyPermissions.Users.Manage,
                    ArtyPermissions.Artifact.Approve
                }));
    }

    [Fact]
    public void ExternalAssessor_IsReadOnly()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.True(
            effective.SetEquals(
                new[]
                {
                    ArtyPermissions.Organization.View,
                    ArtyPermissions.Assessment.View,
                    ArtyPermissions.Framework.View,
                    ArtyPermissions.Artifact.View,
                    ArtyPermissions.Document.View,
                    ArtyPermissions.Finding.View,
                    ArtyPermissions.Poam.View,
                    ArtyPermissions.Calendar.View,
                    ArtyPermissions.Work.View,
                    ArtyPermissions.Readiness.View,
                    ArtyPermissions.Report.View
                }));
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
    public void ExternalReviewer_CanReviewButCannotUploadOrApprove()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Artifact.Review,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact.Upload,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact.Approve,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Assessment.Manage,
            effective);
    }

    [Fact]
    public void ExternalOther_IsReadOnly()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Other,
                ArtyPermissions.All);

        Assert.True(
            effective.SetEquals(
                new[]
                {
                    ArtyPermissions.Organization.View,
                    ArtyPermissions.Assessment.View,
                    ArtyPermissions.Framework.View,
                    ArtyPermissions.Artifact.View,
                    ArtyPermissions.Document.View,
                    ArtyPermissions.Finding.View,
                    ArtyPermissions.Poam.View,
                    ArtyPermissions.Calendar.View,
                    ArtyPermissions.Work.View,
                    ArtyPermissions.Readiness.View,
                    ArtyPermissions.Report.View
                }));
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
