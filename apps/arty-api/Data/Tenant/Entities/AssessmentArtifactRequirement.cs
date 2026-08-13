namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentArtifactRequirement
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid ArtifactDefinitionId { get; set; }

    /*
     * Exact published definition version materialized
     * into the assessment.
     */
    public Guid ArtifactDefinitionVersionId
    {
        get;
        set;
    }

    /*
     * Once evidence exists, this points to the canonical
     * Artifact collected for this requirement.
     */
    public Guid? ArtifactId { get; set; }

    /*
     * Snapshot fields prevent later definition edits from
     * changing historical assessment meaning.
     */
    public string DefinitionKey { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string ArtifactType { get; set; } =
        string.Empty;

    public string RequirementLevel { get; set; } =
        string.Empty;

    public string CollectionMethod { get; set; } =
        string.Empty;

    public string? CollectionInstructions
    {
        get;
        set;
    }

    public string ExpectedEvidenceMetadataJson
    {
        get;
        set;
    } = "{}";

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

    public Guid? ArtimationDefinitionId { get; set; }

    public Guid? ArtimationVersionId { get; set; }

    public string Status { get; set; } =
        "Pending";

    public bool IsRequired =>
        string.Equals(
            RequirementLevel,
            "Required",
            StringComparison.Ordinal);

    public DateTime MaterializedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? SatisfiedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Assessment Assessment
    {
        get;
        set;
    } = null!;

    public ArtifactDefinition Definition
    {
        get;
        set;
    } = null!;

    public ArtifactDefinitionVersion DefinitionVersion
    {
        get;
        set;
    } = null!;

    public Artifact? Artifact
    {
        get;
        set;
    }
}