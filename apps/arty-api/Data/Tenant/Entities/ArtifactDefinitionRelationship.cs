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

    public string RelationshipType { get; set; } =
        string.Empty;

    /*
     * Stable domain identity. For Managed Documents this
     * references the document domain; it does not make the
     * document itself evidence.
     */
    public Guid TargetId { get; set; }

    /*
     * Live references follow authorized replacement
     * chains. Pinned references preserve exact historical
     * provenance.
     */
    public string ReferenceMode { get; set; } =
        "Live";

    public Guid? TargetVersionId { get; set; }

    /*
     * Stable FrameworkNode.LogicalNodeId for Control,
     * Objective, and Sub-objective relationships.
     */
    public Guid? LogicalNodeId { get; set; }

    public ArtifactDefinitionVersion Version
    {
        get;
        set;
    } = null!;
}