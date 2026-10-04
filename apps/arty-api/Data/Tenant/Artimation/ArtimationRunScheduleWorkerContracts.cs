using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;

namespace Arty.Api.Data.Tenant.Artimation;

internal sealed record ArtimationRunScheduleWorkerOptions
{
    public int TargetsPerSweep { get; init; } = 16;
    public int SchedulesPerTarget { get; init; } = 25;
    public int DecisionsPerSweep { get; init; } = 100;
    public int DecisionsPerSchedule { get; init; } = 10;
    public int SweepTimeoutSeconds { get; init; } = 120;
    public int CandidateTimeoutSeconds { get; init; } = 30;
    public int CandidateClaimSeconds { get; init; } = 300;
    public int DirectoryClaimSeconds { get; init; } = 600;
    public int IntervalSeconds { get; init; } = 60;
    public int InitialDelaySeconds { get; init; } = 300;
    internal ArtimationRunScheduleWorkerOptions RequireValid()
    {
        if (TargetsPerSweep is < 1 or > 100 || SchedulesPerTarget is < 1 or > 100 || DecisionsPerSweep is < 1 or > 1000 ||
            DecisionsPerSchedule is < 1 or > 100 || SweepTimeoutSeconds is < 1 or > 600 || CandidateTimeoutSeconds is < 1 or > 120 ||
            CandidateTimeoutSeconds > SweepTimeoutSeconds || CandidateClaimSeconds <= CandidateTimeoutSeconds || CandidateClaimSeconds > 3600 ||
            DirectoryClaimSeconds <= SweepTimeoutSeconds || DirectoryClaimSeconds > 3600 || IntervalSeconds is < 5 or > 300 ||
            InitialDelaySeconds is < 0 or > 3600) throw Invalid();
        return this;
    }
    private static ArtimationRunScheduleWorkerException Invalid() => new(400,"artimation.schedule.worker.options_invalid");
}

internal sealed record ArtimationRunScheduleWorkerCandidate(Guid TargetOrganizationId, Guid ScheduleId, Guid ScheduleVersionId,
    string ScheduleFingerprint, DateTime EvaluationFromUtc, Guid ExpectedScheduleConcurrencyToken, Guid DispatchStateId,
    Guid AttemptId, DateTime ClaimExpiresAtUtc, int DecisionLimit, bool NeedsAcknowledgment)
{
    internal AdmitScheduledArtimationRunCommand Command => new(ScheduleId,ScheduleVersionId,ScheduleFingerprint,EvaluationFromUtc);
}
internal sealed record ArtimationScheduledOccurrenceAcknowledgment(Guid OccurrenceId, string Outcome, DateTime EvaluationFromUtc,
    DateTime ScheduledForUtc, DateTime? NextOccurrenceUtc, Guid? AdmissionId, Guid? JobId, Guid? BindingId);
internal sealed record ArtimationRunScheduleSweepResult(int TargetsVisited,int SchedulesVisited,int DecisionsCommitted,
    int Acknowledged,int Blocked,int Unavailable,int Superseded,bool ConcurrentWorker);
internal sealed class ArtimationRunScheduleWorkerException(int statusCode,string code) : Exception("Bounded schedule worker state is unavailable or changed.")
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}
internal static class ArtimationRunScheduleWorkerRules
{
    internal static readonly string[] Outcomes = ["Claimed","Committed","Acknowledged","BlockedAuthorizer","BlockedPublication","AuthorityUnavailable","TransientFailure","Superseded","UncertainCommit"];
    internal static readonly string[] Codes = ["None","AuthorizerDenied","PublicationDenied","AuthorityUnavailable","PersistenceUnavailable","InternalFailure","SelectionChanged","UncertainCommit"];
    internal static DateTime Utc(DateTime value)
    {
        if(value.Kind!=DateTimeKind.Utc) throw new ArtimationRunScheduleWorkerException(400,"artimation.schedule.worker.utc_required");
        return ArtimationRunScheduleRules.Microseconds(value);
    }
    internal static TimeSpan Backoff(int failures) => failures switch
    { <=1=>TimeSpan.FromMinutes(5),2=>TimeSpan.FromMinutes(15),3=>TimeSpan.FromHours(1),_=>TimeSpan.FromHours(4) };
    internal static string Seal(ArtimationRunScheduleEvaluationEvent value) => ArtimationFingerprint.ComputeObject(new
    {
        value.Id,value.DispatchStateId,value.TargetOrganizationId,value.ScheduleId,value.ScheduleVersionId,value.ScheduleFingerprint,
        value.EvaluationFromUtc,value.AttemptId,value.Origin,value.Outcome,value.Code,value.ConsecutiveFailures,value.NextAttemptAtUtc,
        value.OccurrenceId,value.PreviousStateConcurrencyToken,value.ResultStateConcurrencyToken,value.ObservedAtUtc
    });
}