namespace Arty.Api.Data.Tenant.Artimation;

// Private server operation: Target is canonical scope, all authority comes from exact persisted schedule version.
internal sealed record AdmitScheduledArtimationRunCommand(Guid ScheduleId, Guid ScheduleVersionId,
    string ExpectedScheduleFingerprint, DateTime ScheduledForUtc);
internal sealed record ArtimationScheduledRunAdmissionResult(Guid OccurrenceId, string Outcome, DateTime ScheduledForUtc,
    DateTime? SkippedThroughUtc, DateTime? NextOccurrenceUtc, ArtimationRunAdmissionResult? Admission, bool WasReplay);