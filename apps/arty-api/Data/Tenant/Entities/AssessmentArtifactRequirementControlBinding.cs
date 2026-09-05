namespace Arty.Api.Data.Tenant.Entities;

/*
 * Legacy type/table name retained for migration compatibility.
 * Each row snapshots one exact assessable Artifact Definition
 * framework-node binding for an Assessment. The current mapping
 * contract resolves Objective/SubObjective nodes by LogicalNodeId.
 */
public sealed class AssessmentArtifactRequirementControlBinding
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid AssessmentArtifactRequirementId { get; set; }

    public Guid AssessmentFrameworkNodeId { get; set; }

    public Guid ArtifactDefinitionVersionId { get; set; }

    public Guid FrameworkVersionIdSnapshot { get; set; }

    public Guid LogicalNodeIdSnapshot { get; set; }

    public string NodeKeySnapshot { get; set; } =
        string.Empty;

    public string CodeSnapshot { get; set; } =
        string.Empty;

    public string TitleSnapshot { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}