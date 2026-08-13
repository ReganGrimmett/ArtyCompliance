namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    /*
     * Stable customer-visible identity.
     * Published definitions retain this key forever.
     */
    public string Key { get; set; } =
        string.Empty;

    public string SourceType { get; set; } =
        string.Empty;

    /*
     * Required for Provider and Customer sourced
     * definitions. Null for Arty and Framework.
     */
    public Guid? SourceOrganizationId { get; set; }

    public string Status { get; set; } =
        "Draft";

    /*
     * Draft editing remains independent of immutable
     * published versions.
     */
    public string? DraftDefinitionJson { get; set; }

    public int? DraftBaseVersionNumber { get; set; }

    public int? CurrentPublishedVersionNumber
    {
        get;
        set;
    }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ArtifactDefinitionVersion>
        Versions { get; set; } =
            new List<ArtifactDefinitionVersion>();

    public ICollection<AssessmentArtifactRequirement>
        AssessmentRequirements { get; set; } =
            new List<AssessmentArtifactRequirement>();
}