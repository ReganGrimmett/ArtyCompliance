using System.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

internal sealed partial class ArtimationRunScheduleDispatchService
{
    internal Task<ArtimationRunScheduleWorkerCandidate?> ClaimNextAsync(TenantDbContext db,ArtimationRunScheduleWorkerCandidate previous,CancellationToken token)
    { RequireClean(db,previous.TargetOrganizationId);return ClaimAsync(db,previous.TargetOrganizationId,previous.ScheduleId,token); }
    internal async Task<string> RecordObservationAsync(TenantDbContext db,ArtimationRunScheduleWorkerCandidate candidate,
        string outcome,string code,ArtimationScheduledOccurrenceAcknowledgment? acknowledgment,CancellationToken token)
    {
        RequireClean(db,candidate.TargetOrganizationId);
        if(!ArtimationRunScheduleWorkerRules.Outcomes.Contains(outcome)||outcome=="Claimed"||!ArtimationRunScheduleWorkerRules.Codes.Contains(code)||
            (outcome is "Committed" or "Acknowledged")!=(acknowledgment is not null))throw Changed();
        await using var transaction=db.Database.IsRelational()?await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token):null;
        try
        {
            var root=db.Database.IsRelational()?await db.ArtimationRunSchedules.FromSqlInterpolated(
                $"SELECT * FROM artimation_run_schedules WHERE \"Id\" = {candidate.ScheduleId} AND \"TargetOrganizationId\" = {candidate.TargetOrganizationId} FOR UPDATE")
                .AsNoTracking().SingleOrDefaultAsync(token):await db.ArtimationRunSchedules.AsNoTracking().SingleOrDefaultAsync(value=>value.Id==candidate.ScheduleId&&value.TargetOrganizationId==candidate.TargetOrganizationId,token);
            if(root is null)throw Changed();
            _=await ArtimationRunScheduleService.RequireHistoricalOccurrenceVersionAsync(db,root,candidate.ScheduleVersionId,candidate.ScheduleFingerprint,token);
            var state=await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync(value=>value.Id==candidate.DispatchStateId&&value.TargetOrganizationId==candidate.TargetOrganizationId,token);
            var now=Now();
            if(state.ClaimId!=candidate.AttemptId||state.ClaimExpiresAtUtc!=candidate.ClaimExpiresAtUtc||state.ClaimExpiresAtUtc<=now||
                state.ScheduleId!=candidate.ScheduleId||state.ScheduleVersionId!=candidate.ScheduleVersionId||state.ScheduleFingerprint!=candidate.ScheduleFingerprint||
                state.EvaluationFromUtc!=candidate.EvaluationFromUtc||state.ExpectedScheduleConcurrencyToken!=candidate.ExpectedScheduleConcurrencyToken)throw Changed();
            var durable=await db.ArtimationRunScheduleOccurrences.AsNoTracking().SingleOrDefaultAsync(value=>value.TargetOrganizationId==candidate.TargetOrganizationId&&
                value.ScheduleVersionId==candidate.ScheduleVersionId&&value.EvaluationFromUtc==candidate.EvaluationFromUtc,token);
            if(acknowledgment is not null)
            {
                if(durable is null||durable.Id!=acknowledgment.OccurrenceId||durable.Outcome!=acknowledgment.Outcome||durable.EvaluationFromUtc!=acknowledgment.EvaluationFromUtc||
                    durable.ScheduledForUtc!=acknowledgment.ScheduledForUtc||durable.NextOccurrenceUtc!=acknowledgment.NextOccurrenceUtc||
                    durable.RunAdmissionId!=acknowledgment.AdmissionId||durable.JobId!=acknowledgment.JobId||durable.ExecutionBindingId!=acknowledgment.BindingId||
                    durable.Fingerprint!=ArtimationRunScheduleOccurrenceFingerprint.Compute(durable))throw Changed();
            }
            else if(durable is not null){outcome="UncertainCommit";code="UncertainCommit";}
            else if(outcome!="UncertainCommit"&&(root.Status!="Active"||root.CurrentVersionNumber!=
                (await db.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync(value=>value.Id==candidate.ScheduleVersionId,token)).VersionNumber||
                root.ConcurrencyToken!=candidate.ExpectedScheduleConcurrencyToken))
            {outcome="Superseded";code="SelectionChanged";}
            var previous=state.ConcurrencyToken;
            var retry=outcome is "BlockedAuthorizer" or "BlockedPublication" or "AuthorityUnavailable" or "TransientFailure" or "UncertainCommit";
            state.ConsecutiveFailures=retry?Math.Min(16,state.ConsecutiveFailures+1):0;
            state.NextAttemptAtUtc=retry?now.Add(ArtimationRunScheduleWorkerRules.Backoff(state.ConsecutiveFailures)):null;
            state.Outcome=outcome;state.Code=code;state.ClaimId=null;state.ClaimExpiresAtUtc=null;state.UpdatedAtUtc=now;state.ConcurrencyToken=Guid.NewGuid();
            StageEvent(db,state,candidate.AttemptId,previous,acknowledgment?.OccurrenceId);
            using(db.UseArtimationScheduleWorkerWriteScope())await db.SaveChangesAsync(token);
            if(Now()>=candidate.ClaimExpiresAtUtc)throw Changed();
            if(transaction is not null)await transaction.CommitAsync(token);return outcome;
        }
        finally{db.ChangeTracker.Clear();}
    }
}