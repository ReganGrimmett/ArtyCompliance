// Step 237H: Organization Artifact operational summary, review, and version contracts.

using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record
    OrganizationArtifactLibrarySummaryResult(
        int TotalArtifacts,
        int ActiveArtifacts,
        int DraftArtifacts,
        int ChangesRequested);

public sealed record
    TransitionOrganizationArtifactLifecycleCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid ExpectedConcurrencyToken,
        string TargetState,
        string? Reason,
        DefinitionActorContext Actor);

public sealed record
    OrganizationArtifactVersionHistoryItemResult(
        Guid VersionId,
        Guid ArtifactId,
        int VersionNumber,
        string LifecycleState,
        string StorageState,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string Sha256Hash,
        string? Notes,
        string? CreatedBy,
        DateTime CreatedAtUtc,
        DateTime? FinalizedAtUtc,
        Guid? FinalizedByUserId,
        Guid? ReplacesVersionId,
        string? ReplacementReason);
