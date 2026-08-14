namespace Arty.Api.Data.Tenant.Entities;

public class Artifact
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid? CurrentVersionId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Status { get; set; } = "Pending";

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Assessment Assessment { get; set; } = null!;

    public ICollection<ArtifactVersion> Versions { get; set; } =
        new List<ArtifactVersion>();


    /*
     * Exact immutable evidence version currently accepted
     * for assessment use.
     */
    public Guid? CurrentFinalizedVersionId { get; set; }

    public string? ArchivedFromStatus { get; set; }

    public string? ArchiveReason { get; set; }

    public DateTime? RestoredAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}