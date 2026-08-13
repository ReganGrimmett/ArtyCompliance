namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactDefinitionRelationship
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtifactDefinitionVersionId
    {
        get;
        set;
    }

    /*
     * Technology or Document. The generic target identity
     * lets the Artifact Definition model remain stable while
     * those domain registries evolve independently.
     */
    public string RelationshipType { get; set; } =
        string.Empty;

    public Guid TargetId { get; set; }

    public ArtifactDefinitionVersion Version
    {
        get;
        set;
    } = null!;
}