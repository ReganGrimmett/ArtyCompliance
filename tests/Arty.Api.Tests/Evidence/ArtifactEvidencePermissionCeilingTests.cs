using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidencePermissionCeilingTests
{
    [Fact]
    public void
        Assessor_CanReadAndDownloadButCannotMutateEvidenceGovernance()
    {
        var permissions =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Artifact.View,
            permissions);

        Assert.Contains(
            ArtyPermissions.Artifact.Download,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact.Reuse,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact
                .GovernanceManage,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact
                .RetentionManage,
            permissions);
    }

    [Fact]
    public void
        Consultant_CanReuseButCannotManageGovernanceOrRetention()
    {
        var permissions =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Artifact.View,
            permissions);

        Assert.Contains(
            ArtyPermissions.Artifact.Download,
            permissions);

        Assert.Contains(
            ArtyPermissions.Artifact.Upload,
            permissions);

        Assert.Contains(
            ArtyPermissions.Artifact.Reuse,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact
                .GovernanceManage,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact
                .RetentionManage,
            permissions);
    }

    [Fact]
    public void
        Reviewer_CanReviewAndDownloadButCannotReuseOrGovern()
    {
        var permissions =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                ArtyPermissions.All);

        Assert.Contains(
            ArtyPermissions.Artifact.View,
            permissions);

        Assert.Contains(
            ArtyPermissions.Artifact.Download,
            permissions);

        Assert.Contains(
            ArtyPermissions.Artifact.Review,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact.Reuse,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact
                .GovernanceManage,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Artifact
                .RetentionManage,
            permissions);
    }

    [Fact]
    public void
        DirectMember_PreservesExplicitEvidenceGovernancePermissions()
    {
        var permissions =
            AccessPermissionPolicy.Apply(
                AccessPath.DirectMember,
                designation:
                    null,
                new[]
                {
                    ArtyPermissions.Artifact
                        .GovernanceManage,
                    ArtyPermissions.Artifact
                        .RetentionManage
                });

        Assert.Contains(
            ArtyPermissions.Artifact
                .GovernanceManage,
            permissions);

        Assert.Contains(
            ArtyPermissions.Artifact
                .RetentionManage,
            permissions);
    }
}