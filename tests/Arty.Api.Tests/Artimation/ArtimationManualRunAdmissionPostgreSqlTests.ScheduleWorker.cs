using Arty.Api.Data.Entities;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_schedule_worker_full_migrations_jsonb_microsecond_pins_and_durable_acknowledgment() => RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);await using var seed=f.OpenTenant();await WorkerMigrationAsync(seed,ct);
        var selection=await SeedTypedSchedulePublicationAsync(f,seed,f.Target,false,ct);var schedule=await CreateOccurrenceScheduleAsync(f,subject,clock,ct,selection:selection);
        var executor=new WorkerExecutor(OccurrenceService(f,clock));var result=await WorkerSweep(f,clock,executor).SweepAsync(ct);
        Assert.Equal(1,result.DecisionsCommitted);Assert.Equal(1,executor.Calls);Assert.Equal(0,result.Unavailable);await using var restart=f.OpenTenant();await AssertOccurrenceRowsAsync(restart,1,1,ct);
        var version=await restart.ArtimationRunScheduleVersions.SingleAsync(ct);Assert.Equal(ArtimationRunScheduleFingerprint.Compute(version),version.Fingerprint);
        var state=await restart.Set<ArtimationRunScheduleDispatchState>().SingleAsync(ct);Assert.Equal("Committed",state.Outcome);Assert.Null(state.ClaimId);Assert.Null(state.NextAttemptAtUtc);
        var rows=await restart.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync(ct);Assert.Equal(2,rows.Length);
        Assert.All(rows,row=>{Assert.Equal(ArtimationRunScheduleWorkerRules.Seal(row),row.Fingerprint);Assert.Equal(0,row.ObservedAtUtc.Ticks%10);Assert.Equal(DateTimeKind.Utc,row.EvaluationFromUtc.Kind);});
        Assert.Equal(schedule.Version.Id,state.ScheduleVersionId);Assert.Equal(OccurrenceCommand(schedule).ScheduledForUtc,state.EvaluationFromUtc);
        var again=await WorkerSweep(f,clock,executor).SweepAsync(ct);Assert.Equal(0,again.SchedulesVisited);Assert.Equal(1,executor.Calls);await AssertOccurrenceRowsAsync(restart,1,1,ct);
        await using var central=f.OpenActorControl();var checkpoint=await central.Set<ArtimationRunScheduleWorkerCheckpoint>().SingleAsync(ct);Assert.Equal(f.Target,checkpoint.LastTargetOrganizationId);Assert.Null(checkpoint.ClaimId);
    });
    [Fact]
    public Task PostgreSql_schedule_worker_claim_is_unique_and_restart_cannot_admit_while_current_claim_is_live()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await CreateOccurrenceScheduleAsync(f,subject,clock,ct);var dispatch=new ArtimationRunScheduleDispatchService(clock,WorkerOptions());
        await using var left=f.OpenTenant();await using var right=f.OpenTenant();var first=dispatch.ClaimDueAsync(left,f.Target,1,ct);var second=dispatch.ClaimDueAsync(right,f.Target,1,ct);
        var pages=await Task.WhenAll(first,second);Assert.Equal(1,pages.Sum(value=>value.Count));Assert.Null(left.Database.CurrentTransaction);Assert.Null(right.Database.CurrentTransaction);
        Assert.Empty(left.ChangeTracker.Entries());Assert.Empty(right.ChangeTracker.Entries());await using var restart=f.OpenTenant();await AssertOccurrenceRowsAsync(restart,0,0,ct);
        Assert.Single(await restart.Set<ArtimationRunScheduleDispatchState>().ToArrayAsync(ct));Assert.Single(await restart.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync(ct));
        var candidate=Assert.Single(pages.SelectMany(value=>value));var committed=await OccurrenceService(f,clock).AdmitScheduledAsync(restart,f.Target,candidate.Command,ct);
        Assert.Equal("Queued",committed.Outcome);await AssertOccurrenceRowsAsync(restart,1,1,ct);
    });
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_worker_rechecks_revoked_source_or_legacy_after_bookkeeping_locks_are_released(bool legacy)=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);var schedule=await CreateOccurrenceScheduleAsync(f,subject,clock,ct,legacy);
        var gate=new WorkerAdmissionGate(OccurrenceService(f,clock));var pending=WorkerSweep(f,clock,gate).SweepAsync(ct);
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15),ct);await using var writer=await f.OpenConnectionAsync(legacy,ct);await using var change=writer.CreateCommand();
            change.CommandText=legacy?"UPDATE artimation_connections SET \"Status\"='Disabled',\"ConcurrencyToken\"=@token WHERE \"Id\"=@id":"UPDATE application_user_sync_sources SET \"ConcurrencyToken\"=@token WHERE \"Id\"=@id";
            change.Parameters.AddWithValue("token",Guid.NewGuid());change.Parameters.AddWithValue("id",legacy?f.LegacyId:f.SourceId);
            Assert.Equal(1,await change.ExecuteNonQueryAsync(ct).WaitAsync(TimeSpan.FromSeconds(10),ct)); // No admission/source fence exists at this bookkeeping boundary.
            gate.Release();var result=await pending.WaitAsync(TimeSpan.FromSeconds(20),ct);Assert.Equal(1,result.Blocked);
            await using var restart=f.OpenTenant();await AssertOccurrenceRowsAsync(restart,0,0,ct);var root=await restart.ArtimationRunSchedules.SingleAsync(ct);
            Assert.Equal(schedule.ConcurrencyToken,root.ConcurrencyToken);Assert.Equal(OccurrenceCommand(schedule).ScheduledForUtc,root.NextOccurrenceUtc);
            var state=await restart.Set<ArtimationRunScheduleDispatchState>().SingleAsync(ct);Assert.Equal("BlockedPublication",state.Outcome);Assert.Equal(clock.Now.AddMinutes(5),state.NextAttemptAtUtc);
        }
        finally{gate.Release();await pending;}
    });
    [Fact]
    public Task PostgreSql_schedule_worker_current_role_permission_denial_records_backoff_without_cursor_or_run()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);var schedule=await CreateOccurrenceScheduleAsync(f,subject,clock,ct);
        await using(var control=f.OpenActorControl()){control.RolePermissions.Remove(await control.RolePermissions.SingleAsync(value=>value.Id==subject.CollectMappingId,ct));await control.SaveChangesAsync(ct);}
        var result=await WorkerSweep(f,clock).SweepAsync(ct);Assert.Equal(1,result.Blocked);await using var restart=f.OpenTenant();await AssertOccurrenceRowsAsync(restart,0,0,ct);
        var state=await restart.Set<ArtimationRunScheduleDispatchState>().SingleAsync(ct);Assert.Equal("BlockedAuthorizer",state.Outcome);Assert.Equal(1,state.ConsecutiveFailures);
        Assert.Equal(clock.Now.AddMinutes(5),state.NextAttemptAtUtc);Assert.Equal(schedule.ConcurrencyToken,(await restart.ArtimationRunSchedules.SingleAsync(ct)).ConcurrencyToken);
        var repeated=await WorkerSweep(f,clock).SweepAsync(ct);Assert.Equal(0,repeated.SchedulesVisited);Assert.Equal(2,await restart.Set<ArtimationRunScheduleEvaluationEvent>().CountAsync(ct));
    });
    [Fact]
    public Task PostgreSql_schedule_worker_lost_real_commit_response_acknowledges_one_original_identity_after_creator_revocation()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);await CreateOccurrenceScheduleAsync(f,subject,clock,ct);
        var executor=new WorkerExecutor(OccurrenceService(f,clock)){AfterCommit=async()=>{await using var control=f.OpenActorControl();(await control.ThirdPartyAccessGrants.SingleAsync(value=>value.Id==f.AccessGrantId,ct)).RevokedAtUtc=clock.Now;await control.SaveChangesAsync(ct);throw new IOException("Synthetic response lost after actual commit");}};
        var result=await WorkerSweep(f,clock,executor).SweepAsync(ct);Assert.Equal(1,result.Acknowledged);Assert.Equal(0,result.DecisionsCommitted);Assert.Equal(1,executor.Calls);
        await using var restart=f.OpenTenant();await AssertOccurrenceRowsAsync(restart,1,1,ct);var row=await restart.ArtimationRunScheduleOccurrences.SingleAsync(ct);
        Assert.Equal(row.Id,(await restart.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync(value=>value.Outcome=="Acknowledged",ct)).OccurrenceId);
        Assert.Equal(row.JobId,(await restart.ArtimationJobs.SingleAsync(ct)).Id);Assert.Equal(row.RunAdmissionId,(await restart.ArtimationRunAdmissions.SingleAsync(ct)).Id);
    });
    [Theory]
    [InlineData("occurrence")]
    [InlineData("receipt")]
    [InlineData("binding")]
    [InlineData("job-policy")]
    [InlineData("job-runtime")]
    [InlineData("audit")]
    public Task PostgreSql_schedule_worker_corrupt_historical_acknowledgment_remains_uncertain_and_never_reenqueues(string corruption)=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);await using var seed=f.OpenTenant();var selection=await SeedTypedSchedulePublicationAsync(f,seed,f.Target,false,ct);
        await CreateOccurrenceScheduleAsync(f,subject,clock,ct,selection:selection);var candidate=await ClaimWorkerAsync(f,clock,ct);
        ArtimationScheduledRunAdmissionResult run;await using(var db=f.OpenTenant())run=await OccurrenceService(f,clock).AdmitScheduledAsync(db,f.Target,candidate.Command,ct);
        await using(var writer=await f.OpenConnectionAsync(true,ct))
        {
            await using var mutation=writer.CreateCommand();mutation.CommandText=corruption switch
            {"occurrence"=>"UPDATE artimation_run_schedule_occurrences SET \"Fingerprint\"=@hash WHERE \"Id\"=@id","receipt"=>"UPDATE artimation_run_admissions SET \"RequestFingerprint\"=@hash WHERE \"Id\"=@id",
             "binding"=>"UPDATE artimation_execution_bindings SET \"ExecutionId\"=@execution WHERE \"Id\"=@id","job-policy"=>"UPDATE artimation_jobs SET \"MaxAttempts\"=3 WHERE \"Id\"=@id",
             "audit"=>"UPDATE artimation_audit_events SET \"MetadataJson\"='{\"tampered\":true}'::jsonb WHERE \"ExecutionBindingId\"=@id AND \"EventType\"='artimation.run.admitted'",
             _=>"UPDATE artimation_jobs SET \"InitialVariablesJson\"='{\"tenant\":\"tampered-data\"}'::jsonb WHERE \"Id\"=@id"};
            mutation.Parameters.AddWithValue("id",corruption=="occurrence"?run.OccurrenceId:corruption=="receipt"?run.Admission!.AdmissionId:corruption is "binding" or "audit"?run.Admission!.Job.ExecutionBindingId:run.Admission!.Job.Id);
            if(corruption is "occurrence" or "receipt")mutation.Parameters.AddWithValue("hash",new string('a',64));if(corruption=="binding")mutation.Parameters.AddWithValue("execution",Guid.NewGuid());Assert.Equal(1,await mutation.ExecuteNonQueryAsync(ct));
        }
        clock.Now=clock.Now.AddSeconds(301);var executor=new WorkerExecutor(OccurrenceService(f,clock));var result=await WorkerSweep(f,clock,executor).SweepAsync(ct);
        Assert.Equal(1,result.Unavailable);Assert.Equal(0,executor.Calls);await using var restart=f.OpenTenant();await AssertOccurrenceRowsAsync(restart,1,1,ct);
        var state=await restart.Set<ArtimationRunScheduleDispatchState>().SingleAsync(ct);Assert.Equal("UncertainCommit",state.Outcome);Assert.Equal(clock.Now.AddMinutes(5),state.NextAttemptAtUtc);
        Assert.Null((await restart.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync(value=>value.Outcome=="UncertainCommit",ct)).OccurrenceId);
    });
}