using Arty.Application.Artifacts;

namespace Arty.Api.Tests.Evidence;

public sealed class ArtifactEvidencePolicyRulesTests
{
    private static readonly DateTime Now =
        new(
            2026,
            8,
            16,
            16,
            0,
            0,
            DateTimeKind.Utc);

    [Fact]
    public void QaPolicy_AssessmentOverrideWins()
    {
        Assert.False(
            ArtifactEvidenceQaPolicy
                .ResolveRequireQaApproval(
                    assessmentOverride: false,
                    organizationDefault: true));

        Assert.True(
            ArtifactEvidenceQaPolicy
                .ResolveRequireQaApproval(
                    assessmentOverride: true,
                    organizationDefault: false));
    }

    [Fact]
    public void QaPolicy_MissingConfigurationFailsClosed()
    {
        Assert.True(
            ArtifactEvidenceQaPolicy
                .ResolveRequireQaApproval(
                    assessmentOverride: null,
                    organizationDefault: null));
    }

    [Fact]
    public void Download_RequiresReleasedStorage()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateDownload(
                    Snapshot(
                        storageReleased: false),
                    requireQaApproval: false,
                    Now);

        Assert.False(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .StorageNotReleased,
            decision.Code);
    }

    [Fact]
    public void Download_RequiresCleanMalwareResult()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateDownload(
                    Snapshot(
                        malwareScanClean: false),
                    requireQaApproval: false,
                    Now);

        Assert.False(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .MalwareNotClean,
            decision.Code);
    }

    [Fact]
    public void Download_AllowsAdministratorReleasedEvidenceWhileBackgroundScanIsPending()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateDownload(
                    Snapshot(
                        malwareScanClean: false,
                        malwareClearanceRequired: false),
                    requireQaApproval: false,
                    Now);

        Assert.True(decision.Allowed);
    }

    [Fact]
    public void Download_RequiresQaWhenPolicyEnabled()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateDownload(
                    Snapshot(
                        lifecycleState:
                            ArtifactLifecycleStates
                                .InReview),
                    requireQaApproval: true,
                    Now);

        Assert.False(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .QaApprovalRequired,
            decision.Code);
    }

    [Fact]
    public void Download_FinalizedReleasedCleanVersionIsAllowed()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateDownload(
                    Snapshot(),
                    requireQaApproval: true,
                    Now);

        Assert.True(decision.Allowed);
    }

    [Fact]
    public void ExternalVisibility_RequiresGovernedState()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateExternalVisibility(
                    Snapshot(
                        lifecycleState:
                            ArtifactLifecycleStates
                                .Pending),
                    Now);

        Assert.False(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .GovernedStateRequired,
            decision.Code);
    }

    [Fact]
    public void Reuse_RequiresSameTargetOrganization()
    {
        var source =
            Snapshot();

        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateReuse(
                    source,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Now);

        Assert.False(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .CrossTenantReuseDenied,
            decision.Code);
    }

    [Fact]
    public void Reuse_RequiresFinalizedUnexpiredIntegrityProtectedVersion()
    {
        var source =
            Snapshot(
                lifecycleState:
                    ArtifactLifecycleStates
                        .Approved);

        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateReuse(
                    source,
                    source.TargetOrganizationId,
                    Guid.NewGuid(),
                    Now);

        Assert.False(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .FinalizedVersionRequired,
            decision.Code);
    }

    [Fact]
    public void Reuse_FinalizedSameTenantEvidenceIsAllowed()
    {
        var source =
            Snapshot();

        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateReuse(
                    source,
                    source.TargetOrganizationId,
                    Guid.NewGuid(),
                    Now);

        Assert.True(decision.Allowed);
    }

    [Fact]
    public void Retention_NoDeadlineRetainsIndefinitely()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateRetentionPurge(
                    new ArtifactEvidenceRetentionSnapshot(
                        LegalHold: false,
                        RetainUntilUtc: null),
                    Now);

        Assert.False(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .RetentionIndefinite,
            decision.Code);
    }

    [Fact]
    public void Retention_LegalHoldAlwaysBlocksPurge()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateRetentionPurge(
                    new ArtifactEvidenceRetentionSnapshot(
                        LegalHold: true,
                        RetainUntilUtc:
                            Now.AddDays(-1)),
                    Now);

        Assert.False(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .LegalHold,
            decision.Code);
    }

    [Fact]
    public void Retention_ExpiredDeadlineIsPurgeEligible()
    {
        var decision =
            ArtifactEvidenceAccessRules
                .EvaluateRetentionPurge(
                    new ArtifactEvidenceRetentionSnapshot(
                        LegalHold: false,
                        RetainUntilUtc:
                            Now.AddSeconds(-1)),
                    Now);

        Assert.True(decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .RetentionSatisfied,
            decision.Code);
    }

    private static ArtifactEvidenceAccessSnapshot
        Snapshot(
            string lifecycleState =
                ArtifactLifecycleStates.Finalized,
            bool storageReleased = true,
            bool malwareScanClean = true,
            bool malwareClearanceRequired = true,
            bool isDeleted = false,
            DateTime? expiresAtUtc = null,
            string? sha256Hash = null)
    {
        return new ArtifactEvidenceAccessSnapshot(
            TargetOrganizationId:
                Guid.NewGuid(),
            AssessmentId:
                Guid.NewGuid(),
            ArtifactId:
                Guid.NewGuid(),
            ArtifactVersionId:
                Guid.NewGuid(),
            LifecycleState:
                lifecycleState,
            StorageReleased:
                storageReleased,
            MalwareScanClean:
                malwareScanClean,
            MalwareClearanceRequired:
                malwareClearanceRequired,
            IsDeleted:
                isDeleted,
            ExpiresAtUtc:
                expiresAtUtc,
            Sha256Hash:
                sha256Hash ??
                new string(
                    'a',
                    64));
    }
}
