namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationReferenceImageAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public Guid OwnerOrganizationId { get; set; }
    public Guid RecipeDefinitionId { get; set; }
    public Guid RecordingSessionId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public int CaptureOrdinal { get; set; }
    public string NodeId { get; set; } = "";
    public string VersionJson { get; set; } = "{}";
    public string VersionFingerprint { get; set; } = "";
    public int Bytes { get; set; }
    public string Sha256 { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }
    public Guid StorageBindingId { get; set; }
    public string StorageBindingFingerprint { get; set; } = "";
    public string StorageObjectKey { get; set; } = "";
    public string? ProviderSessionId { get; set; }
    public string? ProviderETag { get; set; }
    public string? ObjectVersion { get; set; }
    public string State { get; set; } = "Created";
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}
public sealed class ArtimationRecipeReferenceImageBinding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecipeVersionId { get; set; }
    public Guid ImageVersionId { get; set; }
    public string NodeId { get; set; } = "";
    public string ImageFingerprint { get; set; } = "";
}