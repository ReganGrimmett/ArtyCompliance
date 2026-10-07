using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Evidence;

public static class
    ArtifactEvidenceGovernanceEventTypes
{
    public const string SettingsUpdated =
        "artifact.evidence.settings_updated";

    public const string RetentionSet =
        "artifact.evidence.retention_set";

    public const string LegalHoldSet =
        "artifact.evidence.legal_hold_set";

    public const string LegalHoldReleased =
        "artifact.evidence.legal_hold_released";

    public const string EvidenceReused =
        "artifact.evidence.reused";
    public const string DownloadAuthorized =
        "artifact.evidence.download_authorized";

    public const string PurgeRequested =
        "artifact.evidence.purge_requested";

    public const string Purged =
        "artifact.evidence.purged";}

public sealed record
    UpdateArtifactEvidenceGovernanceSettingsCommand(
        Guid TargetOrganizationId,
        bool RequireArtifactQaApproval,
        bool HoldArtimationEvidenceForSecurityClearance,
        int? DefaultRetentionDays,
        Guid? ExpectedConcurrencyToken,
        DefinitionActorContext Actor);

public sealed record
    SetArtifactEvidenceRetentionCommand(
        Guid TargetOrganizationId,
        Guid AssessmentId,
        Guid ArtifactId,
        Guid ArtifactVersionId,
        DateTime? RetainUntilUtc,
        bool LegalHold,
        string? LegalHoldReason,
        Guid? ExpectedConcurrencyToken,
        DefinitionActorContext Actor);

public sealed record
    ArtifactEvidenceGovernanceSettingsResult(
        bool RequireArtifactQaApproval,
        bool HoldArtimationEvidenceForSecurityClearance,
        int? DefaultRetentionDays,
        bool IsPersisted,
        Guid? ConcurrencyToken,
        DateTime? UpdatedAtUtc);

public sealed record
    ArtifactEvidenceQaResolutionResult(
        Guid AssessmentId,
        bool? AssessmentOverride,
        bool? OrganizationDefault,
        bool RequireQaApproval);

public sealed record
    ArtifactEvidenceRetentionResult(
        Guid AssessmentId,
        Guid ArtifactId,
        Guid ArtifactVersionId,
        DateTime? RetainUntilUtc,
        bool LegalHold,
        string? LegalHoldReason,
        Guid? LegalHoldByUserId,
        DateTime? LegalHoldAtUtc,
        bool HasExplicitPolicy,
        Guid? ConcurrencyToken,
        DateTime? UpdatedAtUtc);

public sealed record
    ArtifactEvidenceGovernanceAuditResult(
        Guid Id,
        string EventType,
        Guid? AssessmentId,
        Guid? ArtifactId,
        Guid? ArtifactVersionId,
        Guid UserId,
        Guid ActorOrganizationId,
        Guid TargetOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId,
        string DetailsJson,
        DateTime OccurredAtUtc);
public sealed class
    ArtifactEvidenceGovernanceValidationException
    : Exception
{
    public ArtifactEvidenceGovernanceValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class
    ArtifactEvidenceGovernanceConcurrencyException
    : Exception
{
    public ArtifactEvidenceGovernanceConcurrencyException(
        string message)
        : base(message)
    {
    }
}
