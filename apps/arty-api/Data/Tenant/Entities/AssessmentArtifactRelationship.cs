namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentArtifactRelationship
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid AssessmentArtifactRequirementId
    {
        get;
        set;
    }

    public Guid ArtifactDefinitionVersionId
    {
        get;
        set;
    }

    /*
     * Exact immutable template relationship that produced
     * this assessment relationship.
     */
    public Guid SourceDefinitionRelationshipId
    {
        get;
        set;
    }

    public string RelationshipType { get; set; } =
        string.Empty;

    public string ReferenceMode { get; set; } =
        string.Empty;

    public Guid TargetId { get; set; }

    public Guid? TargetVersionId { get; set; }

    public Guid? LogicalNodeId { get; set; }

    /*
     * Live references are resolved when the assessment
     * requirement is materialized. Original target identity
     * remains preserved above for provenance.
     */
    public Guid ResolvedTargetId { get; set; }

    public Guid? ResolvedTargetVersionId { get; set; }

    public bool WasReplacementResolved { get; set; }

    public DateTime ResolvedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public AssessmentArtifactRequirement Requirement
    {
        get;
        set;
    } = null!;
}