using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record ArtifactLifecycleTransitionCommand(
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ExpectedConcurrencyToken,
    string TargetState,
    string? Reason,
    DefinitionActorContext Actor);

public sealed record ArtifactVersionFreshnessCommand(
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    DateTime? EvidenceObservedAtUtc,
    DateTime? FreshUntilUtc,
    DateTime? ExpiresAtUtc,
    DefinitionActorContext Actor);

public sealed record ReplaceArtifactVersionCommand(
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ExpectedConcurrencyToken,
    Guid ExpectedCurrentVersionId,
    string FileName,
    string StorageObjectKey,
    string? ContentType,
    long FileSizeBytes,
    string Sha256Hash,
    string? Notes,
    string? CreatedBy,
    DateTime? EvidenceObservedAtUtc,
    DateTime? FreshUntilUtc,
    DateTime? ExpiresAtUtc,
    string ReplacementReason,
    DefinitionActorContext Actor);

public sealed record FinalizeArtifactVersionCommand(
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record ArchiveArtifactCommand(
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ExpectedConcurrencyToken,
    string? Reason,
    DefinitionActorContext Actor);

public sealed record RestoreArtifactCommand(
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record BindArtifactVersionCommand(
    Guid AssessmentId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    Guid? AssessmentArtifactRequirementId,
    string BindingType,
    DefinitionActorContext Actor);

public sealed record ArtifactLifecycleResult(
    Guid ArtifactId,
    string Status,
    Guid? CurrentVersionId,
    Guid? CurrentFinalizedVersionId,
    Guid ConcurrencyToken,
    bool IsArchived);

public sealed record ArtifactVersionResult(
    Guid ArtifactVersionId,
    int VersionNumber,
    string LifecycleState,
    string FreshnessState,
    Guid? ReplacesVersionId);

public sealed class ArtifactLifecycleConcurrencyException
    : Exception
{
    public ArtifactLifecycleConcurrencyException(
        string message)
        : base(message)
    {
    }
}

public sealed class ArtifactLifecycleValidationException
    : Exception
{
    public ArtifactLifecycleValidationException(
        string code,
        string message)
        : base(message)
    {
        Code =
            code;
    }

    public string Code { get; }
}