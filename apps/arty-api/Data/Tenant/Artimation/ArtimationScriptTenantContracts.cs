using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record CreateArtimationScriptCommand(
    string Key,
    string SourceType,
    Guid OwnerOrganizationId,
    ArtimationActorContext Actor);

public sealed record SaveArtimationScriptDraftCommand(
    Guid ScriptDefinitionId,
    Guid ExpectedConcurrencyToken,
    ArtimationScriptDraft Draft,
    ArtimationActorContext Actor);

public sealed record ValidateArtimationScriptDraftCommand(
    Guid ScriptDefinitionId,
    Guid ExpectedConcurrencyToken,
    ArtimationActorContext Actor);

public sealed record RecordArtimationScriptTestSnapshotCommand(
    Guid ScriptDefinitionId,
    Guid ExpectedConcurrencyToken,
    Guid ValidationSnapshotId,
    Guid ExecutionId,
    Guid TargetOrganizationId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid RunnerInstanceId,
    string RunnerType,
    string RunnerApplicationVersion,
    string RunnerBuildSha256,
    string RuntimeEngine,
    bool Succeeded,
    string OutputManifestJson,
    string? FailureCode,
    ArtimationActorContext Actor);

public sealed record PublishArtimationScriptCommand(
    Guid ScriptDefinitionId,
    Guid ExpectedConcurrencyToken,
    Guid ValidationSnapshotId,
    Guid TestSnapshotId,
    ArtimationActorContext Actor);

public sealed record RetireArtimationScriptCommand(
    Guid ScriptDefinitionId,
    Guid ExpectedConcurrencyToken,
    ArtimationActorContext Actor);

public sealed record ArtimationScriptDefinitionState(
    Guid Id,
    string Key,
    string SourceType,
    Guid OwnerOrganizationId,
    string Status,
    int? CurrentPublishedVersionNumber,
    int? DraftBaseVersionNumber,
    bool HasDraft,
    Guid ConcurrencyToken,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ArtimationScriptDraftState(
    Guid ScriptDefinitionId,
    int? DraftBaseVersionNumber,
    NormalizedArtimationScriptDraft Draft,
    string ContentSha256,
    string ContractFingerprint,
    string DraftFingerprint,
    Guid ConcurrencyToken);

public sealed record ArtimationScriptValidationSnapshotState(
    Guid Id,
    Guid ScriptDefinitionId,
    string DraftFingerprint,
    string ContentSha256,
    string ContractFingerprint,
    int ValidatorContractVersion,
    bool Succeeded,
    string DiagnosticsJson,
    Guid ValidatedByUserId,
    DateTime ValidatedAtUtc,
    string SnapshotFingerprint);

public sealed record ArtimationScriptTestSnapshotState(
    Guid Id,
    Guid ScriptDefinitionId,
    Guid ValidationSnapshotId,
    string DraftFingerprint,
    string ContentSha256,
    string ContractFingerprint,
    Guid ExecutionId,
    Guid TargetOrganizationId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid RunnerInstanceId,
    string RunnerType,
    string RunnerApplicationVersion,
    string RunnerBuildSha256,
    string RuntimeEngine,
    bool Succeeded,
    string OutputManifestJson,
    string OutputManifestFingerprint,
    string? FailureCode,
    Guid TestedByUserId,
    DateTime TestedAtUtc,
    string SnapshotFingerprint);

public sealed record ArtimationScriptPublishedVersionState(
    Guid ScriptDefinitionId,
    Guid ScriptVersionId,
    int VersionNumber,
    string Key,
    string SourceType,
    Guid OwnerOrganizationId,
    string Name,
    string? Description,
    string RuntimeEngine,
    string ContentSha256,
    string ContractFingerprint,
    string PublicationFingerprint,
    Guid ValidationSnapshotId,
    Guid TestSnapshotId,
    Guid PublishedByUserId,
    DateTime PublishedAtUtc,
    ArtimationScriptParameterDefinition[] Parameters,
    ArtimationScriptOutputDefinition[] Outputs,
    ArtimationScriptModuleRequirement[] RequiredModules,
    string[] RequiredRunnerCapabilities);

public sealed record ArtimationScriptPublishedSourceState(
    ArtimationScriptPublishedVersionState Version,
    string Content);