namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactUploadPart
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtifactUploadSessionId { get; set; }

    public int PartNumber { get; set; }

    public long ExpectedBytes { get; set; }

    public long ReportedBytes { get; set; }

    public string Sha256 { get; set; } =
        string.Empty;

    public string ProviderETag { get; set; } =
        string.Empty;

    public DateTime CompletedAtUtc { get; set; } =
        DateTime.UtcNow;

    public ArtifactUploadSession Session
    {
        get;
        set;
    } = null!;
}