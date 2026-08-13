namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentFrameworkNode
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid FrameworkVersionId { get; set; }

    public Guid FrameworkNodeId { get; set; }

    public Guid LogicalNodeId { get; set; }

    public Guid? ParentAssessmentNodeId { get; set; }

    public string NodeKey { get; set; } =
        string.Empty;

    public string CanonicalType { get; set; } =
        string.Empty;

    public string DisplayType { get; set; } =
        string.Empty;

    public string Code { get; set; } =
        string.Empty;

    public string Title { get; set; } =
        string.Empty;

    public int SortOrder { get; set; }

    public bool IsAssessable { get; set; }

    public bool IsScoreBearing { get; set; }

    public bool AllowNotApplicable { get; set; }

    public bool RollupFromChildren { get; set; }

    public bool InheritanceAllowed { get; set; }

    /*
     * Substantive determination only:
     * Met, NotMet, or NotApplicable.
     *
     * An unresolved node has null Determination
     * and a non-determined WorkflowState.
     */
    public string? Determination { get; set; }

    public string WorkflowState { get; set; } =
        "NeedsEvidence";

    public string ResponsibilityType { get; set; } =
        "Customer";

    public Guid? InheritedFromOrganizationId { get; set; }

    public string? SharedResponsibilityNotes { get; set; }

    public decimal ScoreContribution { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Assessment Assessment { get; set; } =
        null!;

    public FrameworkNode FrameworkNode { get; set; } =
        null!;

    public AssessmentFrameworkNode?
        ParentAssessmentNode { get; set; }

    public ICollection<AssessmentFrameworkNode>
        Children { get; set; } =
            new List<AssessmentFrameworkNode>();
}