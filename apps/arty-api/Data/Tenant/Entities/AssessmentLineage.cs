namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentLineage
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid SourceAssessmentId { get; set; }

    public Guid? SourceFrameworkId { get; set; }

    public Guid? SourceFrameworkVersionId { get; set; }

    public string CreationMode { get; set; } =
        string.Empty;

    public string ReconciliationMode { get; set; } =
        string.Empty;

    public bool CopiedTeam { get; set; }

    public bool CopiedCustomFields { get; set; }

    public bool CopiedQaOverride { get; set; }

    /*
     * This records the approved carry-forward
     * policy. Actual POA&M records remain owned
     * by the POA&M domain when it is introduced.
     */
    public bool CarryForwardOpenPoam { get; set; }

    public string? Notes { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Assessment Assessment { get; set; } =
        null!;
}