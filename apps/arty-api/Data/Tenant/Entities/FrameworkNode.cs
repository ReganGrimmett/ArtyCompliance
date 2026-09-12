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

    /*
     * Versioned authoritative source content.
     *
     * Discussion and FurtherDiscussion are distinct from generic
     * Framework Guidance. They preserve the source material for the
     * exact Framework Version and must never be synthesized from
     * Assessment operational content.
     */
    public string? Discussion { get; set; }

    public string? FurtherDiscussion { get; set; }

    public string? SourceDocument { get; set; }

    public string? SourceVersion { get; set; }

    public string? SourcePublication { get; set; }

    public string? SourceUrl { get; set; }

    public string? SourceSha256 { get; set; }

    public string? SourceReference { get; set; }

    public int? SourcePageStart { get; set; }

    public int? SourcePageEnd { get; set; }

    public int? ObjectiveSourcePage { get; set; }

    public int? DiscussionSourcePage { get; set; }

    public int? FurtherDiscussionSourcePageStart { get; set; }

    public int? FurtherDiscussionSourcePageEnd { get; set; }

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