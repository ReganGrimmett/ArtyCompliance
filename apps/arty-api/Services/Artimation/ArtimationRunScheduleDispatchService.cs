using System.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

/// <summary>Owned metadata transactions only. Never advances recurrence or manufactures Actor authority.</summary>
internal sealed partial class ArtimationRunScheduleDispatchService
{
    private readonly TimeProvider _clock;
    private readonly ArtimationRunScheduleWorkerOptions _options;
    internal ArtimationRunScheduleDispatchService(TimeProvider clock,ArtimationRunScheduleWorkerOptions options)
    { _clock=clock;_options=options.RequireValid(); }
    internal async Task<IReadOnlyList<ArtimationRunScheduleWorkerCandidate>> ClaimDueAsync(TenantDbContext db,Guid target,int limit,CancellationToken token)
    {
        RequireClean(db,target);if(limit<1||limit>_options.SchedulesPerTarget)throw Changed();
        var ids=await RotatePageAsync(db,target,limit,token);var result=new List<ArtimationRunScheduleWorkerCandidate>(ids.Count);
        foreach(var id in ids)
        {
            token.ThrowIfCancellationRequested();var candidate=await ClaimAsync(db,target,id,token);
            if(candidate is not null)result.Add(candidate);
        }
        return result;
    }
    private async Task<IReadOnlyList<Guid>> RotatePageAsync(TenantDbContext db,Guid target,int limit,CancellationToken token)
    {
        await using var transaction=db.Database.IsRelational()?await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token):null;
        try
        {
            if(db.Database.IsRelational())
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO artimation_run_schedule_worker_cursor (\"TargetOrganizationId\",\"UpdatedAtUtc\",\"ConcurrencyToken\") VALUES ({target},{Now()},{Guid.NewGuid()}) ON CONFLICT (\"TargetOrganizationId\") DO NOTHING",token);
            var scan=db.Database.IsRelational()?await db.Set<ArtimationRunScheduleWorkerCursor>().FromSqlInterpolated(
                $"SELECT * FROM artimation_run_schedule_worker_cursor WHERE \"TargetOrganizationId\" = {target} FOR UPDATE").SingleAsync(token):
                await db.Set<ArtimationRunScheduleWorkerCursor>().SingleOrDefaultAsync(value=>value.TargetOrganizationId==target,token);
            if(scan is null){scan=new(){TargetOrganizationId=target};db.Add(scan);}
            var now=Now();var after=scan.LastScheduleId??Guid.Empty;
            var ids=await ReadIdsAsync(db,target,after,false,limit,now,token);
            if(ids.Length<limit&&scan.LastScheduleId.HasValue)
                ids=ids.Concat(await ReadIdsAsync(db,target,after,true,limit-ids.Length,now,token)).Distinct().Take(limit).ToArray();
            if(ids.Length>0)scan.LastScheduleId=ids[^1];
            scan.UpdatedAtUtc=now;scan.ConcurrencyToken=Guid.NewGuid();
            using(db.UseArtimationScheduleWorkerWriteScope())await db.SaveChangesAsync(token);
            if(transaction is not null)await transaction.CommitAsync(token);return ids;
        }
        finally{db.ChangeTracker.Clear();}
    }
    private static async Task<Guid[]> ReadIdsAsync(TenantDbContext db,Guid target,Guid after,bool prefix,int limit,DateTime now,CancellationToken token)
    {
        if(!db.Database.IsRelational())
        {
            var roots=await db.ArtimationRunSchedules.AsNoTracking().Where(value=>value.TargetOrganizationId==target).ToArrayAsync(token);
            var versions=await db.ArtimationRunScheduleVersions.AsNoTracking().Where(value=>value.TargetOrganizationId==target).ToArrayAsync(token);
            var states=await db.Set<ArtimationRunScheduleDispatchState>().AsNoTracking().Where(value=>value.TargetOrganizationId==target).ToArrayAsync(token);
            return roots.Where(root=>Eligible(root,versions,states,now)).Select(value=>value.Id).Where(id=>prefix?id.CompareTo(after)<=0:id.CompareTo(after)>0)
                .Order().Take(limit).ToArray();
        }
        // Only fixed schema identifiers enter SQL. IDs, times, direction and limits are parameters.
        return await db.Database.SqlQuery<Guid>($"""
            SELECT r."Id" AS "Value" FROM artimation_run_schedules r
            WHERE r."TargetOrganizationId" = {target}
              AND (({prefix} AND r."Id" <= {after}) OR (NOT {prefix} AND r."Id" > {after}))
              AND (
                (r."Status" = 'Active' AND (NOT r."CursorInitialized" OR r."NextEvaluationAtUtc" <= {now})
                 AND NOT EXISTS (SELECT 1 FROM artimation_run_schedule_dispatch_state d
                   JOIN artimation_run_schedule_versions v ON v."Id" = d."ScheduleVersionId"
                   WHERE d."TargetOrganizationId" = r."TargetOrganizationId" AND d."ScheduleId" = r."Id" AND v."VersionNumber" = r."CurrentVersionNumber"
                     AND (d."ClaimExpiresAtUtc" > {now} OR d."NextAttemptAtUtc" > {now})))
                OR EXISTS (SELECT 1 FROM artimation_run_schedule_dispatch_state d
                  WHERE d."TargetOrganizationId" = r."TargetOrganizationId" AND d."ScheduleId" = r."Id"
                    AND d."Outcome" IN ('Claimed','UncertainCommit') AND (d."ClaimExpiresAtUtc" IS NULL OR d."ClaimExpiresAtUtc" <= {now})
                    AND (d."NextAttemptAtUtc" IS NULL OR d."NextAttemptAtUtc" <= {now})))
            ORDER BY r."Id" LIMIT {limit}
            """).ToArrayAsync(token);
    }
    private static bool Eligible(ArtimationRunSchedule root,ArtimationRunScheduleVersion[] versions,ArtimationRunScheduleDispatchState[] states,DateTime now)
    {
        var rows=states.Where(value=>value.ScheduleId==root.Id).ToArray();
        if(rows.Any(value=>(value.Outcome is "Claimed" or "UncertainCommit")&&!(value.ClaimExpiresAtUtc>now)&&!(value.NextAttemptAtUtc>now)))return true;
        var current=versions.SingleOrDefault(value=>value.ScheduleId==root.Id&&value.VersionNumber==root.CurrentVersionNumber);
        return root.Status=="Active"&&(!root.CursorInitialized||root.NextEvaluationAtUtc<=now)&&current is not null&&
            !rows.Any(value=>value.ScheduleVersionId==current.Id&&(value.ClaimExpiresAtUtc>now||value.NextAttemptAtUtc>now));
    }
    private async Task<ArtimationRunScheduleWorkerCandidate?> ClaimAsync(TenantDbContext db,Guid target,Guid id,CancellationToken token)
    {
        RequireClean(db,target);
        await using var transaction=db.Database.IsRelational()?await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token):null;
        try
        {
            var root=db.Database.IsRelational()?await db.ArtimationRunSchedules.FromSqlInterpolated(
                $"SELECT * FROM artimation_run_schedules WHERE \"Id\" = {id} AND \"TargetOrganizationId\" = {target} FOR UPDATE").AsNoTracking().SingleOrDefaultAsync(token):
                await db.ArtimationRunSchedules.AsNoTracking().SingleOrDefaultAsync(value=>value.Id==id&&value.TargetOrganizationId==target,token);
            if(root is null)return null;
            var now=Now();
            var state=await db.Set<ArtimationRunScheduleDispatchState>().Where(value=>value.TargetOrganizationId==target&&value.ScheduleId==id&&
                (value.Outcome=="Claimed"||value.Outcome=="UncertainCommit")&&!(value.ClaimExpiresAtUtc>now)&&!(value.NextAttemptAtUtc>now))
                .OrderBy(value=>value.UpdatedAtUtc).ThenBy(value=>value.Id).FirstOrDefaultAsync(token);
            var needsAck=state is not null;
            ArtimationRunScheduleVersion version;
            DateTime due;
            if(state is not null)
            {
                version=await ArtimationRunScheduleService.RequireHistoricalOccurrenceVersionAsync(db,root,state.ScheduleVersionId,state.ScheduleFingerprint,token);
                due=state.EvaluationFromUtc;
            }
            else
            {
                if(root.Status!="Active")return null;
                version=await db.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync(value=>value.ScheduleId==id&&value.TargetOrganizationId==target&&value.VersionNumber==root.CurrentVersionNumber,token);
                version=await ArtimationRunScheduleService.RequireHistoricalOccurrenceVersionAsync(db,root,version.Id,version.Fingerprint,token);
                var cursor=root.CursorInitialized?root.NextOccurrenceUtc:ArtimationRunOccurrenceRules.FirstAtOrAfter(ArtimationRunScheduleService.OccurrenceRecurrence(version),version.AnchorUtc);
                if(!cursor.HasValue||cursor>now||root.NextEvaluationAtUtc>now)return null;due=cursor.Value;
                state=await db.Set<ArtimationRunScheduleDispatchState>().SingleOrDefaultAsync(value=>value.TargetOrganizationId==target&&value.ScheduleVersionId==version.Id,token);
                if(state?.ClaimExpiresAtUtc>now||state?.NextAttemptAtUtc>now)return null;
                if(state is null)
                {state=new(){TargetOrganizationId=target,ScheduleId=id,ScheduleVersionId=version.Id,ScheduleFingerprint=version.Fingerprint};db.Add(state);}
                if(state.EvaluationFromUtc!=due)state.ConsecutiveFailures=0;
                state.EvaluationFromUtc=due;state.ExpectedScheduleConcurrencyToken=root.ConcurrencyToken;
            }
            var previous=db.Entry(state).State==EntityState.Added?Guid.Empty:state.ConcurrencyToken;
            var attempt=Guid.NewGuid();state.ClaimId=attempt;state.ClaimExpiresAtUtc=now.AddSeconds(_options.CandidateClaimSeconds);state.NextAttemptAtUtc=null;
            state.Outcome="Claimed";state.Code="None";state.UpdatedAtUtc=now;state.ConcurrencyToken=Guid.NewGuid();
            StageEvent(db,state,attempt,previous,null);
            using(db.UseArtimationScheduleWorkerWriteScope())await db.SaveChangesAsync(token);
            if(transaction is not null)await transaction.CommitAsync(token);
            return new(target,id,version.Id,version.Fingerprint,due,state.ExpectedScheduleConcurrencyToken,state.Id,attempt,state.ClaimExpiresAtUtc.Value,
                version.MisfirePolicy=="CatchUpBounded"?Math.Min(version.MaximumCatchUpOccurrences,_options.DecisionsPerSchedule):
                version.MisfirePolicy=="CoalesceLatest"?1:_options.DecisionsPerSchedule,needsAck);
        }
        finally {db.ChangeTracker.Clear();}
    }
    private static void StageEvent(TenantDbContext db,ArtimationRunScheduleDispatchState state,Guid attempt,Guid previous,Guid? occurrence)
    {
        var row=new ArtimationRunScheduleEvaluationEvent
        {
            DispatchStateId=state.Id,TargetOrganizationId=state.TargetOrganizationId,ScheduleId=state.ScheduleId,ScheduleVersionId=state.ScheduleVersionId,
            ScheduleFingerprint=state.ScheduleFingerprint,EvaluationFromUtc=state.EvaluationFromUtc,AttemptId=attempt,Outcome=state.Outcome,Code=state.Code,
            ConsecutiveFailures=state.ConsecutiveFailures,NextAttemptAtUtc=state.NextAttemptAtUtc,OccurrenceId=occurrence,
            PreviousStateConcurrencyToken=previous,ResultStateConcurrencyToken=state.ConcurrencyToken,ObservedAtUtc=state.UpdatedAtUtc
        };
        row.Fingerprint=ArtimationRunScheduleWorkerRules.Seal(row);state.LastObservationId=row.Id;db.Add(row);
    }
    private DateTime Now()=>ArtimationRunScheduleWorkerRules.Utc(_clock.GetUtcNow().UtcDateTime);
    private static ArtimationRunScheduleWorkerException Changed()=>new(409,"artimation.schedule.worker.selection_changed");
    private static void RequireClean(TenantDbContext db,Guid target)
    {
        if(target==Guid.Empty||System.Transactions.Transaction.Current is not null||db.Database.CurrentTransaction is not null||db.ChangeTracker.HasChanges())
            throw new ArtimationRunScheduleWorkerException(409,"artimation.schedule.worker.caller_scope");
        ArtimationRunAdmissionFences.RequireProvider(db);
    }
}