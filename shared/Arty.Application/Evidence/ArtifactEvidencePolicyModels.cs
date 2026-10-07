namespace Arty.Application.Artifacts;

public static class ArtifactEvidenceDecisionCodes
{
    public const string Allowed =
        "Allowed";

    public const string InvalidIdentity =
        "InvalidIdentity";

    public const string Deleted =
        "Deleted";

    public const string StorageNotReleased =
        "StorageNotReleased";

    public const string MalwareNotClean =
        "MalwareNotClean";

    public const string Expired =
        "Expired";

    public const string QaApprovalRequired =
        "QaApprovalRequired";

    public const string GovernedStateRequired =
        "GovernedStateRequired";

    public const string CrossTenantReuseDenied =
        "CrossTenantReuseDenied";

    public const string SameAssessmentReuseDenied =
        "SameAssessmentReuseDenied";

    public const string FinalizedVersionRequired =
        "FinalizedVersionRequired";

    public const string InvalidIntegrityHash =
        "InvalidIntegrityHash";

    public const string LegalHold =
        "LegalHold";

    public const string RetentionIndefinite =
        "RetentionIndefinite";

    public const string RetentionActive =
        "RetentionActive";

    public const string RetentionSatisfied =
        "RetentionSatisfied";

    public const string ActiveReuseReference =
        "ActiveReuseReference";

    public const string AlreadyPurged =
        "AlreadyPurged";}

public sealed record ArtifactEvidenceAccessSnapshot(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    string LifecycleState,
    bool StorageReleased,
    bool MalwareScanClean,
    bool MalwareClearanceRequired,
    bool IsDeleted,
    DateTime? ExpiresAtUtc,
    string Sha256Hash);

public sealed record ArtifactEvidenceDecision(
    bool Allowed,
    string Code,
    string Reason);

public sealed record ArtifactEvidenceRetentionSnapshot(
    bool LegalHold,
    DateTime? RetainUntilUtc);

public static class ArtifactEvidenceQaPolicy
{
    /*
     * Fail closed when neither the assessment nor an
     * organization-level setting has explicitly resolved
     * QA behavior.
     */
    public static bool ResolveRequireQaApproval(
        bool? assessmentOverride,
        bool? organizationDefault)
    {
        return
            assessmentOverride ??
            organizationDefault ??
            true;
    }
}

public static class ArtifactEvidenceAccessRules
{
    public static ArtifactEvidenceDecision
        EvaluateDownload(
            ArtifactEvidenceAccessSnapshot snapshot,
            bool requireQaApproval,
            DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(
            snapshot);

        var identity =
            ValidateIdentity(snapshot);

        if (!identity.Allowed)
        {
            return identity;
        }

        if (snapshot.IsDeleted)
        {
            return Deny(
                ArtifactEvidenceDecisionCodes.Deleted,
                "Deleted evidence cannot be downloaded.");
        }

        if (
            string.Equals(
                snapshot.LifecycleState,
                ArtifactLifecycleStates.Rejected,
                StringComparison.Ordinal)
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .GovernedStateRequired,
                "Rejected evidence cannot be downloaded.");
        }

        if (!snapshot.StorageReleased)
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .StorageNotReleased,
                "Evidence must be released from quarantine before download.");
        }

        if (
            snapshot.MalwareClearanceRequired &&
            !snapshot.MalwareScanClean
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .MalwareNotClean,
                "Evidence is waiting for a clean malware-verification result before download.");
        }

        if (IsExpired(
                snapshot,
                nowUtc))
        {
            return Deny(
                ArtifactEvidenceDecisionCodes.Expired,
                "Expired evidence cannot be downloaded.");
        }

        if (
            requireQaApproval &&
            !IsApprovedOrFinalized(
                snapshot.LifecycleState)
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .QaApprovalRequired,
                "Evidence requires QA approval before download.");
        }

        return Allow(
            "Evidence satisfies the secure download policy.");
    }

    public static ArtifactEvidenceDecision
        EvaluateExternalVisibility(
            ArtifactEvidenceAccessSnapshot snapshot,
            DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(
            snapshot);

        var download =
            EvaluateDownload(
                snapshot,
                requireQaApproval: false,
                nowUtc);

        if (!download.Allowed)
        {
            return download;
        }

        if (
            !IsApprovedOrFinalized(
                snapshot.LifecycleState)
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .GovernedStateRequired,
                "External reviewers may only access approved or finalized evidence.");
        }

        return Allow(
            "Evidence is visible to an authorized external reviewer.");
    }

    public static ArtifactEvidenceDecision
        EvaluateReuse(
            ArtifactEvidenceAccessSnapshot source,
            Guid targetOrganizationId,
            Guid targetAssessmentId,
            DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(
            source);

        var identity =
            ValidateIdentity(source);

        if (!identity.Allowed)
        {
            return identity;
        }

        if (
            targetOrganizationId ==
                Guid.Empty ||
            targetAssessmentId ==
                Guid.Empty
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .InvalidIdentity,
                "Target organization and assessment identifiers are required.");
        }

        if (
            source.TargetOrganizationId !=
                targetOrganizationId
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .CrossTenantReuseDenied,
                "Evidence cannot be reused across target organization boundaries.");
        }

        if (
            source.AssessmentId ==
                targetAssessmentId
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .SameAssessmentReuseDenied,
                "Cross-assessment reuse requires a different target assessment.");
        }

        if (
            !string.Equals(
                source.LifecycleState,
                ArtifactLifecycleStates.Finalized,
                StringComparison.Ordinal)
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .FinalizedVersionRequired,
                "Only finalized evidence versions can be reused across assessments.");
        }

        var access =
            EvaluateDownload(
                source,
                requireQaApproval: true,
                nowUtc);

        if (!access.Allowed)
        {
            return access;
        }

        if (
            !IsValidSha256(
                source.Sha256Hash)
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .InvalidIntegrityHash,
                "Reusable evidence requires a valid SHA-256 integrity hash.");
        }

        return Allow(
            "Evidence is eligible for same-tenant cross-assessment reuse.");
    }

    public static ArtifactEvidenceDecision
        EvaluateRetentionPurge(
            ArtifactEvidenceRetentionSnapshot retention,
            DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(
            retention);

        if (retention.LegalHold)
        {
            return Deny(
                ArtifactEvidenceDecisionCodes.LegalHold,
                "Evidence under legal hold is not eligible for purge.");
        }

        if (!retention.RetainUntilUtc.HasValue)
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .RetentionIndefinite,
                "Evidence without an explicit retention deadline is retained indefinitely.");
        }

        if (
            nowUtc <
            retention.RetainUntilUtc.Value
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .RetentionActive,
                "The evidence retention period is still active.");
        }

        return new ArtifactEvidenceDecision(
            true,
            ArtifactEvidenceDecisionCodes
                .RetentionSatisfied,
            "The evidence retention period has been satisfied.");
    }

    public static bool IsApprovedOrFinalized(
        string? lifecycleState)
    {
        return
            string.Equals(
                lifecycleState,
                ArtifactLifecycleStates.Approved,
                StringComparison.Ordinal) ||
            string.Equals(
                lifecycleState,
                ArtifactLifecycleStates.Finalized,
                StringComparison.Ordinal);
    }

    private static ArtifactEvidenceDecision
        ValidateIdentity(
            ArtifactEvidenceAccessSnapshot snapshot)
    {
        if (
            snapshot.TargetOrganizationId ==
                Guid.Empty ||
            snapshot.AssessmentId ==
                Guid.Empty ||
            snapshot.ArtifactId ==
                Guid.Empty ||
            snapshot.ArtifactVersionId ==
                Guid.Empty
        )
        {
            return Deny(
                ArtifactEvidenceDecisionCodes
                    .InvalidIdentity,
                "Evidence access requires exact organization, assessment, artifact, and version identifiers.");
        }

        return Allow(
            "Evidence identity is valid.");
    }

    private static bool IsExpired(
        ArtifactEvidenceAccessSnapshot snapshot,
        DateTime nowUtc)
    {
        return
            snapshot.ExpiresAtUtc.HasValue &&
            snapshot.ExpiresAtUtc.Value <=
                nowUtc;
    }

    private static bool IsValidSha256(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value) ||
            value.Length != 64
        )
        {
            return false;
        }

        return value.All(
            Uri.IsHexDigit);
    }

    private static ArtifactEvidenceDecision Allow(
        string reason)
    {
        return new ArtifactEvidenceDecision(
            true,
            ArtifactEvidenceDecisionCodes.Allowed,
            reason);
    }

    private static ArtifactEvidenceDecision Deny(
        string code,
        string reason)
    {
        return new ArtifactEvidenceDecision(
            false,
            code,
            reason);
    }
}
