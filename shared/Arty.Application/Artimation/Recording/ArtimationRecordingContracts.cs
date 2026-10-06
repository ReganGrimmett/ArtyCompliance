namespace Arty.Application.Artimation.Recording;

/// <summary>Issued by authenticated direct-owner authoring admission, never frontend authority.</summary>
public sealed record ArtimationRecordingContext(
    Guid SessionId, Guid ActorUserId, Guid ActorOrganizationId, Guid TargetOrganizationId,
    Guid RecipeOwnerOrganizationId, Guid RecipeDefinitionId, Guid DraftConcurrencyToken,
    Guid ConnectionId, Guid ConnectionVersionId, string ConnectionFingerprint,
    string ServiceType, string CloudEnvironment,
    IReadOnlyList<string> AllowedHosts, DateTime CreatedAtUtc, DateTime ExpiresAtUtc);

public sealed record ArtimationRecordedAction(
    Guid ClientEventId, int Sequence, string ActionType, string InputsJson, int ActionVersion = 1);

public sealed record ArtimationRecordingReceipt(
    Guid ClientEventId, int Sequence, string NodeId, Guid ConcurrencyToken, string EventFingerprint);

/// <summary>Immutable authoring asset metadata, distinct from collected compliance evidence.</summary>
public sealed record ArtimationReferenceImageVersion(
    Guid ImageVersionId, Guid RecordingSessionId, Guid OwnerOrganizationId,
    Guid RecipeDefinitionId, Guid DraftConcurrencyToken, string NodeId,
    int Width, int Height, int Bytes, string Sha256Hex, DateTime CapturedAtUtc,
    string Fingerprint);

public sealed record ArtimationReferenceImagePayload(ArtimationReferenceImageVersion Version, byte[] Content);
public sealed record ArtimationRecordedEntry(ArtimationRecordedAction Action, ArtimationRecordingReceipt Receipt);
public sealed record ArtimationRecordingSnapshot(
    ArtimationRecordingContext Context, Guid ConcurrencyToken, bool Stopped,
    IReadOnlyList<ArtimationRecordedEntry> Entries, string? CompiledRecipeFingerprint = null);
