namespace Arty.Api.Data.Tenant.Entities;

public sealed partial class ArtimationRunSchedule
{
    public int CursorVersionNumber { get; set; }
    public bool CursorInitialized { get; set; }
    public DateTime? NextOccurrenceUtc { get; set; }
    public DateTime? NextEvaluationAtUtc { get; set; }
}

public sealed partial class ArtimationRunAdmission
{
    public Guid? ScheduleId { get; set; }
    public Guid? ScheduleVersionId { get; set; }
    public string? ScheduleFingerprint { get; set; }
    public DateTime? ScheduledForUtc { get; set; }
}

/// <summary>Append-only exact occurrence and bounded range decision, saved with its cursor and optional run. No saved permissions.</summary>
public sealed class ArtimationRunScheduleOccurrence
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ScheduleId { get; set; }
    public Guid ScheduleVersionId { get; set; }
    public string ScheduleFingerprint { get; set; } = string.Empty;
    public DateTime EvaluationFromUtc { get; set; }
    public DateTime ScheduledForUtc { get; set; }
    public DateTime? SkippedThroughUtc { get; set; }
    public string RangeDisposition { get; set; } = "None";
    public string Outcome { get; set; } = string.Empty;
    public DateTime? NextOccurrenceUtc { get; set; }
    public Guid PreviousScheduleConcurrencyToken { get; set; }
    public Guid ResultScheduleConcurrencyToken { get; set; }
    public Guid RequestedByUserId { get; set; }
    public Guid ActorOrganizationId { get; set; }
    public string AccessPath { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public Guid? RunAdmissionId { get; set; }
    public Guid? ExecutionBindingId { get; set; }
    public Guid? JobId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string Fingerprint { get; set; } = string.Empty;
}