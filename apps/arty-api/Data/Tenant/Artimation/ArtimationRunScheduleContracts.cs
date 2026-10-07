using Arty.Application.Artimation.Scheduling;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

// Server-only command types. HTTP input uses dedicated strict DTOs, never actor, descriptor, source or credential fields.
public sealed record ArtimationRunScheduleSelection(Guid ArtifactDefinitionId, Guid ArtifactDefinitionVersionId,
    Guid ConnectionId, Guid ConnectionVersionId, Guid? AssessmentId = null,
    int? MaxAttempts = null, int? RetryBaseDelaySeconds = null, int? TimeoutSeconds = null,
    string InitialVariablesJson = "{}", ArtimationSchedulingLimits? SchedulingLimits = null)
{
    // Transient browser-input provenance. These values are never persisted as
    // execution authority; the service revalidates the current Artifact and
    // saved administrator configuration under its owned transaction.
    public Guid? SelectionArtifactId { get; init; }
    public Guid? SelectionConfigurationToken { get; init; }
}
public sealed record ArtimationRunScheduleDraft(string Name, ArtimationRunScheduleSelection Selection, ArtimationRunRecurrence Recurrence);
public sealed record CreateArtimationRunScheduleCommand(string Key, ArtimationRunScheduleDraft Draft);
public sealed record PublishArtimationRunScheduleVersionCommand(Guid ScheduleId, Guid ExpectedConcurrencyToken, ArtimationRunScheduleDraft Draft);
public sealed record ChangeArtimationRunScheduleStatusCommand(Guid ScheduleId, Guid ExpectedConcurrencyToken);

/// <summary>Redacted history: identifiers, immutable hashes and policy, without source authority metadata, variables or credentials.</summary>
public sealed record ArtimationRunScheduleVersionDescriptor(Guid Id, Guid ScheduleId, int VersionNumber, string Name,
    string Fingerprint, Guid ArtifactDefinitionId, Guid ArtifactDefinitionVersionId, string ArtifactFingerprint,
    Guid ArtimationDefinitionId, Guid ArtimationVersionId, string RecipeSourceType, Guid? RecipeOwnerOrganizationId,
    string RecipeFingerprint, string RunnerType, string ServiceType, string ExecutablePlanFingerprint, Guid ConnectionId, Guid ConnectionVersionId,
    string ConnectionFingerprint, Guid? AssessmentId, int MaxAttempts, int RetryBaseDelaySeconds, int TimeoutSeconds,
    string? RuntimeContextFingerprint, ArtimationRunRecurrence Recurrence, DateTime CreatedAtUtc);
public sealed record ArtimationRunScheduleState(Guid Id, Guid TargetOrganizationId, string Key, string Status,
    int CurrentVersionNumber, Guid ConcurrencyToken, DateTime CreatedAtUtc, DateTime UpdatedAtUtc,
    ArtimationRunScheduleVersionDescriptor Version)
{
    public Guid? OriginArtifactId { get; init; }
    public bool CursorInitialized { get; init; }
    public DateTime? NextOccurrenceUtc { get; init; }
}
public sealed record ArtimationRunScheduleListResult(int Skip, int Take, int TotalCount, IReadOnlyList<ArtimationRunScheduleState> Items) { public Guid? ArtifactId { get; init; } }
public sealed record ArtimationRunScheduleVersionListResult(Guid ScheduleId, int Skip, int Take, int TotalCount,
    IReadOnlyList<ArtimationRunScheduleVersionDescriptor> Items) { public Guid? ArtifactId { get; init; } }
public sealed record ArtimationRunScheduleAuditDescriptor(Guid Id, string EventType, Guid ScheduleVersionId,
    Guid UserId, Guid ActorOrganizationId, Guid TargetOrganizationId, string AccessPath, string? Designation,
    Guid? AccessGrantId, DateTime OccurredAtUtc, string Fingerprint);
public sealed record ArtimationRunScheduleAuditListResult(Guid ScheduleId, int Skip, int Take, int TotalCount,
    IReadOnlyList<ArtimationRunScheduleAuditDescriptor> Items);
public sealed record ArtimationRunSchedulePreviewResult(string Fingerprint, ArtimationRunRecurrence Recurrence,
    IReadOnlyList<DateTime> OccurrencesUtc, string ConnectivityStatus = "ConnectivityNotTested");
public sealed class ArtimationRunScheduleException(int statusCode, string code, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}
