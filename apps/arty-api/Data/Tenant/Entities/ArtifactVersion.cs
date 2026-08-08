namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ArtifactId { get; set; }

    public int VersionNumber { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string StorageObjectKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public string Sha256Hash { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Artifact Artifact { get; set; } = null!;
}
