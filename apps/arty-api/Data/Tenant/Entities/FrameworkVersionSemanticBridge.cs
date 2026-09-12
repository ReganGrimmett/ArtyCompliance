namespace Arty.Api.Data.Tenant.Entities;

/// <summary>
/// Records a validated semantic-identity bridge between two immutable
/// versions of the same logical Framework.
///
/// The bridge does not repoint historical objects. It authorizes later
/// live-resolution logic to translate stable LogicalNodeId identities
/// between explicitly validated Framework Versions.
/// </summary>
public sealed class FrameworkVersionSemanticBridge
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid FrameworkId { get; set; }

    public Guid SourceFrameworkVersionId { get; set; }

    public Guid TargetFrameworkVersionId { get; set; }

    public string RelationshipType { get; set; } =
        string.Empty;

    public string SemanticFingerprint { get; set; } =
        string.Empty;

    public int SourceNodeCount { get; set; }

    public int TargetNodeCount { get; set; }

    public int MatchedLogicalNodeCount { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}