namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationRunScheduleWorkerCursor
{
    public Guid TargetOrganizationId { get; set; }
    public Guid? LastScheduleId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

/// <summary>Mutable dispatch observation, never an authoritative schedule cursor or permission.</summary>
public sealed class ArtimationRunScheduleDispatchState
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ScheduleId { get; set; }
    public Guid ScheduleVersionId { get; set; }
    public string ScheduleFingerprint { get; set; } = string.Empty;
    public DateTime EvaluationFromUtc { get; set; }
    public Guid ExpectedScheduleConcurrencyToken { get; set; }
    public Guid? ClaimId { get; set; }
    public DateTime? ClaimExpiresAtUtc { get; set; }
    public int ConsecutiveFailures { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public string Outcome { get; set; } = "Claimed";
    public string Code { get; set; } = "None";
    public Guid LastObservationId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

/// <summary>Append-only system observation. Original authorizer exists only in the referenced sealed version.</summary>
public sealed class ArtimationRunScheduleEvaluationEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DispatchStateId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public Guid ScheduleId { get; set; }
    public Guid ScheduleVersionId { get; set; }
    public string ScheduleFingerprint { get; set; } = string.Empty;
    public DateTime EvaluationFromUtc { get; set; }
    public Guid AttemptId { get; set; }
    public string Origin { get; set; } = "SystemScheduler";
    public string Outcome { get; set; } = string.Empty;
    public string Code { get; set; } = "None";
    public int ConsecutiveFailures { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public Guid? OccurrenceId { get; set; }
    public Guid PreviousStateConcurrencyToken { get; set; }
    public Guid ResultStateConcurrencyToken { get; set; }
    public DateTime ObservedAtUtc { get; set; }
    public string Fingerprint { get; set; } = string.Empty;
}