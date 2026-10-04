using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private int _scheduleWorkerWriteDepth;
    internal IDisposable UseArtimationScheduleWorkerWriteScope()
    { _scheduleWorkerWriteDepth++; return new ScheduleWorkerWriteScope(this); }
    private sealed class ScheduleWorkerWriteScope(TenantDbContext db) : IDisposable
    {
        private bool _disposed;
        public void Dispose() { if(_disposed)return; _disposed=true; db._scheduleWorkerWriteDepth--; }
    }
    private void EnforceArtimationScheduleWorkerHistory()
    {
        var cursors=ChangeTracker.Entries<ArtimationRunScheduleWorkerCursor>().Where(value=>value.State!=EntityState.Unchanged&&value.State!=EntityState.Detached).ToArray();
        var states=ChangeTracker.Entries<ArtimationRunScheduleDispatchState>().Where(value=>value.State!=EntityState.Unchanged&&value.State!=EntityState.Detached).ToArray();
        var events=ChangeTracker.Entries<ArtimationRunScheduleEvaluationEvent>().Where(value=>value.State!=EntityState.Unchanged&&value.State!=EntityState.Detached).ToArray();
        if(cursors.Length+states.Length+events.Length==0)return;
        if(_scheduleWorkerWriteDepth!=1 || cursors.Any(value=>value.State==EntityState.Deleted) || states.Any(value=>value.State==EntityState.Deleted) ||
            events.Any(value=>value.State!=EntityState.Added) ||
            ChangeTracker.Entries().Any(value=>(value.State is EntityState.Added or EntityState.Modified or EntityState.Deleted) &&
                value.Entity is not (ArtimationRunScheduleWorkerCursor or ArtimationRunScheduleDispatchState or ArtimationRunScheduleEvaluationEvent)))
            throw new InvalidOperationException("Schedule worker bookkeeping cannot mutate execution or caller work.");
        static bool Utc(DateTime value)=>value.Kind==DateTimeKind.Utc&&value.Ticks%10==0;
        foreach(var entry in cursors)
            if(entry.Entity.TargetOrganizationId==Guid.Empty||entry.Entity.ConcurrencyToken==Guid.Empty||!Utc(entry.Entity.UpdatedAtUtc)||
                entry.State==EntityState.Modified&&(entry.OriginalValues.GetValue<Guid>(nameof(ArtimationRunScheduleWorkerCursor.TargetOrganizationId))!=entry.Entity.TargetOrganizationId||
                entry.OriginalValues.GetValue<Guid>(nameof(ArtimationRunScheduleWorkerCursor.ConcurrencyToken))==entry.Entity.ConcurrencyToken))
                throw new InvalidOperationException("Schedule scan cursor identity changed.");
        foreach(var entry in states)
        {
            var value=entry.Entity; var previous=entry.State==EntityState.Added?Guid.Empty:entry.OriginalValues.GetValue<Guid>(nameof(ArtimationRunScheduleDispatchState.ConcurrencyToken));
            var matches=events.Where(item=>item.Entity.DispatchStateId==value.Id).ToArray();
            if(matches.Length!=1)throw new InvalidOperationException("Every dispatch mutation requires exactly one immutable system observation.");
            var row=matches[0].Entity;
            var version=Set<ArtimationRunScheduleVersion>().AsNoTracking().SingleOrDefault(item=>item.Id==value.ScheduleVersionId&&item.ScheduleId==value.ScheduleId&&item.TargetOrganizationId==value.TargetOrganizationId);
            if(version is null||version.Fingerprint!=value.ScheduleFingerprint||ArtimationRunScheduleFingerprint.Compute(version)!=version.Fingerprint||
                value.Id==Guid.Empty||value.TargetOrganizationId==Guid.Empty||value.ConcurrencyToken==Guid.Empty||previous==value.ConcurrencyToken||
                value.ExpectedScheduleConcurrencyToken==Guid.Empty||!Utc(value.EvaluationFromUtc)||!Utc(value.UpdatedAtUtc)||
                value.ClaimId.HasValue!=value.ClaimExpiresAtUtc.HasValue||value.ClaimId==Guid.Empty||
                value.ClaimExpiresAtUtc.HasValue&&!Utc(value.ClaimExpiresAtUtc.Value)||value.NextAttemptAtUtc.HasValue&&!Utc(value.NextAttemptAtUtc.Value)||
                (entry.State==EntityState.Added && value.Outcome!="Claimed")||
                (value.Outcome=="Claimed" && (value.ClaimId!=row.AttemptId||!value.ClaimExpiresAtUtc.HasValue||value.ClaimExpiresAtUtc<=value.UpdatedAtUtc||value.NextAttemptAtUtc.HasValue))||
                (value.Outcome!="Claimed" && value.ClaimId.HasValue)||value.ConsecutiveFailures is <0 or >16||!ArtimationRunScheduleWorkerRules.Outcomes.Contains(value.Outcome)||!ArtimationRunScheduleWorkerRules.Codes.Contains(value.Code)||
                row.Id!=value.LastObservationId||row.TargetOrganizationId!=value.TargetOrganizationId||row.ScheduleId!=value.ScheduleId||row.ScheduleVersionId!=value.ScheduleVersionId||
                row.ScheduleFingerprint!=value.ScheduleFingerprint||row.EvaluationFromUtc!=value.EvaluationFromUtc||row.PreviousStateConcurrencyToken!=previous||
                row.ResultStateConcurrencyToken!=value.ConcurrencyToken||row.ObservedAtUtc!=value.UpdatedAtUtc||row.ConsecutiveFailures!=value.ConsecutiveFailures||
                row.NextAttemptAtUtc!=value.NextAttemptAtUtc||row.Outcome!=value.Outcome||row.Code!=value.Code||row.AttemptId==Guid.Empty||row.Origin!="SystemScheduler"||
                row.Fingerprint!=ArtimationRunScheduleWorkerRules.Seal(row)||(row.Outcome is "Committed" or "Acknowledged")!=row.OccurrenceId.HasValue)
                throw new InvalidOperationException("The exact sealed system observation and dispatch state must commit together.");
            var retry=value.Outcome is "BlockedAuthorizer" or "BlockedPublication" or "AuthorityUnavailable" or "TransientFailure" or "UncertainCommit";
            if(retry)
            {
                var expectedFailures=Math.Min(16,entry.OriginalValues.GetValue<int>(nameof(ArtimationRunScheduleDispatchState.ConsecutiveFailures))+1);
                if(value.ConsecutiveFailures!=expectedFailures||value.NextAttemptAtUtc!=value.UpdatedAtUtc.Add(ArtimationRunScheduleWorkerRules.Backoff(expectedFailures)))
                    throw new InvalidOperationException("Retry bookkeeping requires the exact bounded delay and failure count.");
            }
            else if(value.Outcome!="Claimed"&&(value.ConsecutiveFailures!=0||value.NextAttemptAtUtc.HasValue))
                throw new InvalidOperationException("Acknowledged or superseded attempts cannot retain retry debt.");
            if(value.Outcome=="Claimed")
            {
                var expectedFailures=entry.State==EntityState.Added||entry.OriginalValues.GetValue<DateTime>(nameof(ArtimationRunScheduleDispatchState.EvaluationFromUtc))!=value.EvaluationFromUtc?
                    0:entry.OriginalValues.GetValue<int>(nameof(ArtimationRunScheduleDispatchState.ConsecutiveFailures));
                if(value.ConsecutiveFailures!=expectedFailures||value.Code!="None")throw new InvalidOperationException("A claim preserves exact due retry debt.");
            }
            else if(entry.State!=EntityState.Modified||entry.OriginalValues.GetValue<string>(nameof(ArtimationRunScheduleDispatchState.Outcome))!="Claimed"||
                entry.OriginalValues.GetValue<Guid?>(nameof(ArtimationRunScheduleDispatchState.ClaimId))!=row.AttemptId||
                !(entry.OriginalValues.GetValue<DateTime?>(nameof(ArtimationRunScheduleDispatchState.ClaimExpiresAtUtc))>row.ObservedAtUtc))
                throw new InvalidOperationException("Only the exact live bookkeeping claim may record its result.");
            if(entry.State==EntityState.Modified&&(entry.OriginalValues.GetValue<Guid>(nameof(ArtimationRunScheduleDispatchState.TargetOrganizationId))!=value.TargetOrganizationId||
                entry.OriginalValues.GetValue<Guid>(nameof(ArtimationRunScheduleDispatchState.ScheduleId))!=value.ScheduleId||
                entry.OriginalValues.GetValue<Guid>(nameof(ArtimationRunScheduleDispatchState.ScheduleVersionId))!=value.ScheduleVersionId||
                entry.OriginalValues.GetValue<string>(nameof(ArtimationRunScheduleDispatchState.ScheduleFingerprint))!=value.ScheduleFingerprint))
                throw new InvalidOperationException("Dispatch version identity is immutable.");
            if(row.OccurrenceId is {} occurrenceId)
            {
                var occurrence=Set<ArtimationRunScheduleOccurrence>().AsNoTracking().SingleOrDefault(item=>item.Id==occurrenceId&&item.TargetOrganizationId==value.TargetOrganizationId);
                if(occurrence is null||occurrence.ScheduleVersionId!=value.ScheduleVersionId||occurrence.EvaluationFromUtc!=value.EvaluationFromUtc||
                    occurrence.Fingerprint!=ArtimationRunScheduleOccurrenceFingerprint.Compute(occurrence))
                    throw new InvalidOperationException("Committed dispatch observations require exact durable occurrence history.");
            }
        }
        if(events.Any(value=>states.All(state=>state.Entity.Id!=value.Entity.DispatchStateId)))
            throw new InvalidOperationException("System observations require their exact dispatch transition.");
    }
}