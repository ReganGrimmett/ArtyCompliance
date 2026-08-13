namespace Arty.Api.Data.Tenant.Entities;

public class FrameworkNode
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    /*
     * Stable semantic identity retained across
     * framework versions. Id remains the
     * version-specific persistence identity.
     */
    public Guid LogicalNodeId { get; set; } =
        Guid.NewGuid();

    public Guid FrameworkVersionId { get; set; }

    public Guid? ParentNodeId { get; set; }

    public string Key { get; set; } =
        string.Empty;

    /*
     * CanonicalType drives behavior.
     * DisplayType allows framework-specific
     * terminology such as Practice,
     * Requirement, Safeguard, etc.
     */
    public string CanonicalType { get; set; } =
        string.Empty;

    public string DisplayType { get; set; } =
        string.Empty;

    public string Code { get; set; } =
        string.Empty;

    public string Title { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string? Guidance { get; set; }

    public int SortOrder { get; set; }

    public bool IsAssessable { get; set; }

    public bool IsScoreBearing { get; set; }

    public bool AllowNotApplicable { get; set; }

    public bool RollupFromChildren { get; set; } =
        true;

    public bool InheritanceAllowed { get; set; }

    public bool IsSupplemental { get; set; }

    public FrameworkVersion FrameworkVersion { get; set; } =
        null!;

    public FrameworkNode? ParentNode { get; set; }

    public ICollection<FrameworkNode>
        Children { get; set; } =
            new List<FrameworkNode>();
}