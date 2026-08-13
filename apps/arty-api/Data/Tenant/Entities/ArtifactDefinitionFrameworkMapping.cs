namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactDefinitionFrameworkMapping
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtifactDefinitionVersionId
    {
        get;
        set;
    }

    public Guid FrameworkId { get; set; }

    /*
     * Exact framework version against which the mapping
     * was authored.
     */
    public Guid FrameworkVersionId { get; set; }

    /*
     * Stable semantic identity from FrameworkNode.
     * Null for whole-framework mappings.
     */
    public Guid? LogicalNodeId { get; set; }

    public string MappingScope { get; set; } =
        string.Empty;

    public ArtifactDefinitionVersion Version
    {
        get;
        set;
    } = null!;
}