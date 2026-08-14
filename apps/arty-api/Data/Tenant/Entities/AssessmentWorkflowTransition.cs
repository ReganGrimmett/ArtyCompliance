namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentWorkflowTransition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    /*
     * Strictly increasing within one Assessment.
     */
    public int SequenceNumber { get; set; }

    public string FromState { get; set; } =
        string.Empty;

    public string ToState { get; set; } =
        string.Empty;

    public string TransitionType { get; set; } =
        string.Empty;

    public string? Reason { get; set; }

    public string? Comment { get; set; }

    public Guid? UserId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;

    public Assessment Assessment { get; set; } =
        null!;
}