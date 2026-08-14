namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactRelationshipReplacement
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string RelationshipType { get; set; } =
        string.Empty;

    public Guid ReplacedTargetId { get; set; }

    public Guid ReplacementTargetId { get; set; }

    public DateTime EffectiveFromUtc { get; set; }

    public string? Reason { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}