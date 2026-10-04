namespace Arty.Api.Data.Tenant.Entities;

/// <summary>One immutable Target; policy changes append a version. No worker cursor or saved permission array is stored here.</summary>
public sealed partial class ArtimationRunSchedule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public int CurrentVersionNumber { get; set; } = 1;
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class ArtimationRunScheduleVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ScheduleId { get; set; }
    public ArtimationRunSchedule Schedule { get; set; } = null!;
    public int VersionNumber { get; set; }
    public int SchemaVersion { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public string Fingerprint { get; set; } = string.Empty;
    public Guid ArtifactDefinitionId { get; set; }
    public Guid ArtifactDefinitionVersionId { get; set; }
    public string ArtifactFingerprint { get; set; } = string.Empty;
    public Guid ArtimationDefinitionId { get; set; }
    public Guid ArtimationVersionId { get; set; }
    public string RecipeSourceType { get; set; } = string.Empty;
    public Guid? RecipeOwnerOrganizationId { get; set; }
    public string RecipeFingerprint { get; set; } = string.Empty;
    public string RunnerType { get; set; } = string.Empty;
    public string ServiceType { get; set; } = string.Empty;
    public string ExecutablePlanFingerprint { get; set; } = string.Empty;
    public Guid ConnectionId { get; set; }
    public Guid ConnectionVersionId { get; set; }
    public string ConnectionFingerprint { get; set; } = string.Empty;
    public Guid? AssessmentId { get; set; }
    // The creator's grant scope is distinct from the selected assessment and never supplies permissions.
    public Guid? AuthorizerAssessmentId { get; set; }
    public int MaxAttempts { get; set; }
    public int RetryBaseDelaySeconds { get; set; }
    public int TimeoutSeconds { get; set; }
    public string InitialVariablesJson { get; set; } = "{}";
    public string? SchedulingLimitsJson { get; set; }
    public string? RuntimeContextFingerprint { get; set; }
    public DateTime AnchorUtc { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
    public string? RecurrenceRule { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public string MisfirePolicy { get; set; } = "CoalesceLatest";
    public int MaximumCatchUpOccurrences { get; set; } = 1;
    public int MisfireGraceSeconds { get; set; } = 300;
    public string OverlapPolicy { get; set; } = "SkipWhileActive";
    public int MaximumConcurrentRuns { get; set; } = 1;
    public Guid RequestedByUserId { get; set; }
    public Guid ActorOrganizationId { get; set; }
    public string AccessPath { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class ArtimationRunScheduleAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid ScheduleId { get; set; }
    public ArtimationRunSchedule Schedule { get; set; } = null!;
    public Guid ScheduleVersionId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid ActorOrganizationId { get; set; }
    public string AccessPath { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string Fingerprint { get; set; } = string.Empty;
}