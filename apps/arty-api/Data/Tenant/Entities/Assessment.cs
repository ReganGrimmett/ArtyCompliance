namespace Arty.Api.Data.Tenant.Entities;

public class Assessment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    /*
     * Framework domain objects are created
     * in a later roadmap step. These IDs are
     * deliberately not foreign keys yet.
     *
     * New assessments require both IDs.
     * Nullable storage preserves compatibility
     * with tenant rows created before Step 156.
     */
    public Guid? FrameworkId { get; set; }

    public Guid? FrameworkVersionId { get; set; }

    /*
     * Immutable display snapshots preserve
     * historical meaning even when the source
     * framework metadata later changes.
     */
    public string Framework { get; set; } =
        string.Empty;

    public string Level { get; set; } =
        string.Empty;

    public string Revision { get; set; } =
        string.Empty;

    public string AssessmentType { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        "In Progress";

    public string? Outcome { get; set; }

    public string? Determination { get; set; }

    public decimal ProgressPercent { get; set; }

    public decimal? ReadinessPercent { get; set; }

    public decimal? CurrentScore { get; set; }

    public decimal? MaximumScore { get; set; }

    public bool ScoringComplete { get; set; }

    /*
     * null means inherit the organization or
     * artifact-level policy.
     */
    public bool? RequireArtifactQaApproval { get; set; }

    public string CreationMode { get; set; } =
        "StartClean";

    public Guid? SourceTemplateId { get; set; }

    public Guid? SourceTemplateVersionId { get; set; }

    public Guid? SourceAssessmentId { get; set; }

    public DateTime? AssessmentDate { get; set; }

    public DateTime? TenantReviewDueDate { get; set; }

    public DateTime? ReadinessReviewDueDate { get; set; }

    public DateTime? ArtifactDueDate { get; set; }

    /*
     * Stable control-plane Organization reference only.
     * The tenant database intentionally has no FK to the
     * centralized Organization table.
     */
    public Guid? C3PaoOrganizationId { get; set; }

    public bool IsFinalized { get; set; }

    public DateTime? FinalizedAtUtc { get; set; }

    public Guid? FinalizedByUserId { get; set; }

    public DateTime? ReopenedAtUtc { get; set; }

    public Guid? ReopenedByUserId { get; set; }

    public int VersionNumber { get; set; } = 1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<Artifact> Artifacts { get; set; } =
        new List<Artifact>();

    public ICollection<AssessmentTeamMember>
        TeamMembers { get; set; } =
            new List<AssessmentTeamMember>();

    public ICollection<AssessmentCustomField>
        CustomFields { get; set; } =
            new List<AssessmentCustomField>();

    public ICollection<AssessmentRevision>
        Revisions { get; set; } =
            new List<AssessmentRevision>();

    public ICollection<AssessmentLineage>
        LineageEntries { get; set; } =
            new List<AssessmentLineage>();

    public ICollection<AssessmentAssessorAssignment>
        AssessorAssignments { get; set; } =
            new List<AssessmentAssessorAssignment>();

    public ICollection<AssessmentFrameworkNode>
        FrameworkNodes { get; set; } =
            new List<AssessmentFrameworkNode>();


    /*
     * Explicit approval/review lifecycle.
     * Legacy Status remains a separate operational field.
     */
    public string WorkflowState { get; set; } =
        "InProgress";

    public int WorkflowSequenceNumber { get; set; }

    public DateTime? WorkflowStateChangedAtUtc { get; set; }

    /*
     * Archive is reversible without rewriting historical
     * approval/finalization provenance.
     */
    public string? ArchivedFromWorkflowState { get; set; }
}