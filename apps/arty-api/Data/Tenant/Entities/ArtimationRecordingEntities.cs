namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationRecordingSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerOrganizationId { get; set; }
    public Guid ActorUserId { get; set; }
    public Guid RecipeDefinitionId { get; set; }
    public Guid ConnectionId { get; set; }
    public Guid ConnectionVersionId { get; set; }
    public Guid DraftConcurrencyToken { get; set; }
    public string ContextJson { get; set; } = "{}";
    public string ContextFingerprint { get; set; } = "";
    public string SnapshotJson { get; set; } = "{}";
    public string SnapshotFingerprint { get; set; } = "";
    public bool LiveRequested { get; set; }
    public string State { get; set; } = "Recording";
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
    public string? CompiledRecipeJson { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}