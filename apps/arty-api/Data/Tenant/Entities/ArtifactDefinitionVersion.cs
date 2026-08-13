namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactDefinitionVersion
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtifactDefinitionId { get; set; }

    public int VersionNumber { get; set; }

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string ArtifactType { get; set; } =
        string.Empty;

    public string RequirementLevel { get; set; } =
        string.Empty;

    public string CollectionMethod { get; set; } =
        string.Empty;

    /*
     * Versioned user-facing instructions for evidence
     * collection. These remain historical once published.
     */
    public string? CollectionInstructions
    {
        get;
        set;
    }

    /*
     * JSON object describing expected evidence metadata,
     * such as accepted formats, source expectations,
     * freshness hints, labels, or other extensible data.
     */
    public string ExpectedEvidenceMetadataJson
    {
        get;
        set;
    } = "{}";

    /*
     * Exact Step 158 schema version used for Artifact
     * Definition custom fields.
     */
    public Guid? CustomFieldSchemaRegistryId
    {
        get;
        set;
    }

    public int? CustomFieldSchemaVersionNumber
    {
        get;
        set;
    }

    /*
     * Automatic collection is bound to an exact
     * Artimation definition/version. Artimation execution
     * itself remains behind the Artimation abstraction.
     */
    public Guid? ArtimationDefinitionId { get; set; }

    public Guid? ArtimationVersionId { get; set; }

    public DateTime? EffectiveFromUtc { get; set; }

    public DateTime? EffectiveToUtc { get; set; }

    public string Fingerprint { get; set; } =
        string.Empty;

    public Guid? PublishedByUserId { get; set; }

    public DateTime PublishedAtUtc { get; set; } =
        DateTime.UtcNow;

    public ArtifactDefinition Definition
    {
        get;
        set;
    } = null!;

    public ICollection<ArtifactDefinitionFrameworkMapping>
        FrameworkMappings { get; set; } =
            new List<ArtifactDefinitionFrameworkMapping>();

    public ICollection<ArtifactDefinitionRelationship>
        Relationships { get; set; } =
            new List<ArtifactDefinitionRelationship>();

    public ICollection<AssessmentArtifactRequirement>
        AssessmentRequirements { get; set; } =
            new List<AssessmentArtifactRequirement>();
}