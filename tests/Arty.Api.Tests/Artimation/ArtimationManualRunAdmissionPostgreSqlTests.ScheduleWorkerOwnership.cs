using Arty.Api.Data.Authority;
using Arty.Api.Data.Entities;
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
    public Task PostgreSql_schedule_worker_directory_rotation_is_bounded_durable_and_excludes_inactive_or_noncanonical_targets()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);await using var central=f.OpenActorControl();
        var ids=new[]{Guid.Parse("00000000-0000-0000-0000-000000000001"),Guid.Parse("00000000-0000-0000-0000-000000000002"),Guid.Parse("00000000-0000-0000-0000-000000000003"),Guid.Parse("00000000-0000-0000-0000-000000000004")};
        foreach(var id in ids)
        {
            central.Organizations.Add(new Organization{Id=id,Name="Synthetic bounded target",Slug="worker-"+id.ToString("N"),IsActive=id!=ids[2]});
            var instance=new OrganizationDataInstance{OrganizationId=id,RegistrationIdempotencyKey=Guid.NewGuid(),HostingModel="PlatformHosted",Purpose="Working",LifecycleState=id==ids[3]?"Failed":"Ready",
                ServerHost="synthetic.invalid",DatabaseName="no-runtime-fixture-"+id.ToString("N"),StorageBindingKey="synthetic",RegisteredAccessPath="DirectMember",CreatedAtUtc=clock.Now};
            central.Add(instance);central.Add(new OrganizationAuthorityState{OrganizationId=id,CurrentInstanceId=instance.Id,Status="Stable",EstablishedAtUtc=clock.Now,UpdatedAtUtc=clock.Now});
        }
        await central.SaveChangesAsync(ct);var expected=await central.Database.SqlQuery<Guid>($"SELECT \"Id\" AS \"Value\" FROM organizations WHERE \"Id\" IN ({ids[0]},{ids[1]},{f.Target}) ORDER BY \"Id\"").ToArrayAsync(ct);
        var directory=new ArtimationRunScheduleWorkerDirectory(f.ControlPlanes,clock);var options=WorkerOptions() with{TargetsPerSweep=2};
        await using(var first=await directory.ClaimPageAsync(options,ct))
        {
            Assert.NotNull(first);Assert.Equal(expected.Take(2),first.Targets);Assert.Null(await directory.ClaimPageAsync(options,ct));
            foreach(var id in first.Targets)await first.AdvanceAsync(id,null,ct);
            await first.RecordFailureAsync(first.Targets[^1],"TenantUnavailable",ct);
        }
        await using(var restart=await new ArtimationRunScheduleWorkerDirectory(f.ControlPlanes,clock).ClaimPageAsync(options,ct))
        {Assert.NotNull(restart);Assert.Equal(new[]{expected[2],expected[0]},restart.Targets);foreach(var id in restart.Targets)await restart.AdvanceAsync(id,null,ct);}
        central.ChangeTracker.Clear();var state=await central.Set<ArtimationRunScheduleWorkerCheckpoint>().SingleAsync(ct);Assert.Null(state.ClaimId);Assert.Equal(expected[0],state.LastTargetOrganizationId);
        Assert.Equal("TenantUnavailable",state.LastFailureCode);Assert.DoesNotContain(ids[2],expected);Assert.DoesNotContain(ids[3],expected);
        await using var target=f.OpenTenant();await AssertOccurrenceRowsAsync(target,0,0,ct);
    });
    [Fact]
    public Task PostgreSql_schedule_worker_failed_owned_commit_rolls_back_cursor_claim_and_observation_then_remains_reusable()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        var schedule=await CreateOccurrenceScheduleAsync(f,subject,clock,ct);var failing=new FailingCommit{Armed=true};await using var db=f.OpenTenant(failing);
        var service=new ArtimationRunScheduleDispatchService(clock,WorkerOptions());await Assert.ThrowsAsync<InvalidOperationException>(()=>service.ClaimDueAsync(db,f.Target,1,ct));
        Assert.Null(db.Database.CurrentTransaction);Assert.Empty(db.ChangeTracker.Entries());await using(var outside=f.OpenTenant())
        {Assert.Empty(await outside.Set<ArtimationRunScheduleWorkerCursor>().ToArrayAsync(ct));Assert.Empty(await outside.Set<ArtimationRunScheduleDispatchState>().ToArrayAsync(ct));Assert.Empty(await outside.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync(ct));await AssertOccurrenceRowsAsync(outside,0,0,ct);}
        failing.Armed=false;var candidate=Assert.Single(await service.ClaimDueAsync(db,f.Target,1,ct));Assert.Equal(schedule.Version.Id,candidate.ScheduleVersionId);
        Assert.Single(await db.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync(ct));await AssertOccurrenceRowsAsync(db,0,0,ct);
    });
    [Fact]
    public Task PostgreSql_schedule_worker_preserves_saved_caller_transaction_and_dirty_work_after_denial()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await CreateOccurrenceScheduleAsync(f,subject,clock,ct);var service=new ArtimationRunScheduleDispatchService(clock,WorkerOptions());
        await using var db=f.OpenTenant();var caller=f.Audit("acceptance.worker.caller-retained");db.Add(caller);
        var dirty=await Assert.ThrowsAsync<ArtimationRunScheduleWorkerException>(()=>service.ClaimDueAsync(db,f.Target,1,ct));Assert.Equal("artimation.schedule.worker.caller_scope",dirty.Code);Assert.Equal(EntityState.Added,db.Entry(caller).State);
        await using(var transaction=await db.Database.BeginTransactionAsync(ct))
        {
            await db.SaveChangesAsync(ct);Assert.False(db.ChangeTracker.HasChanges());var opens=f.ControlPlanes.OpenCount;
            var denied=await Assert.ThrowsAsync<ArtimationRunScheduleWorkerException>(()=>service.ClaimDueAsync(db,f.Target,1,ct));Assert.Equal(409,denied.StatusCode);Assert.Same(transaction,db.Database.CurrentTransaction);
            Assert.Equal(opens,f.ControlPlanes.OpenCount);Assert.Same(caller,Assert.Single(db.ChangeTracker.Entries()).Entity);Assert.Equal(EntityState.Unchanged,db.Entry(caller).State);
            await using(var outside=f.OpenTenant()){Assert.False(await outside.ArtimationAuditEvents.AnyAsync(value=>value.Id==caller.Id,ct));await AssertOccurrenceRowsAsync(outside,0,0,ct);}
            await transaction.CommitAsync(ct);
        }
        await using var restart=f.OpenTenant();Assert.Equal(caller.Id,(await restart.ArtimationAuditEvents.SingleAsync(value=>value.EventType=="acceptance.worker.caller-retained",ct)).Id);
        Assert.Empty(await restart.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync(ct));Assert.Empty(await restart.Set<ArtimationRunScheduleDispatchState>().ToArrayAsync(ct));
    });
    [Fact]
    public Task PostgreSql_schedule_worker_scoped_constraints_and_history_guards_reject_cross_target_or_forged_observations()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await CreateOccurrenceScheduleAsync(f,subject,clock,ct);var candidate=await ClaimWorkerAsync(f,clock,ct);
        await using var writer=await f.OpenConnectionAsync(true,ct);await using var command=writer.CreateCommand();
        command.CommandText="UPDATE artimation_run_schedule_dispatch_state SET \"TargetOrganizationId\"=@target WHERE \"Id\"=@id";command.Parameters.AddWithValue("target",f.ForeignTarget);command.Parameters.AddWithValue("id",candidate.DispatchStateId);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation,(await Assert.ThrowsAsync<PostgresException>(()=>command.ExecuteNonQueryAsync(ct))).SqlState);
        command.Parameters.Clear();command.CommandText="UPDATE artimation_run_schedule_evaluation_event SET \"Origin\"='DirectMember' WHERE \"DispatchStateId\"=@id";command.Parameters.AddWithValue("id",candidate.DispatchStateId);
        Assert.Equal(PostgresErrorCodes.CheckViolation,(await Assert.ThrowsAsync<PostgresException>(()=>command.ExecuteNonQueryAsync(ct))).SqlState);
        await using var raw=f.OpenTenant();(await raw.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync(ct)).Code="InternalFailure";
        await Assert.ThrowsAsync<InvalidOperationException>(()=>raw.SaveChangesAsync(ct));await using var restart=f.OpenTenant();Assert.Equal("None",(await restart.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync(ct)).Code);await AssertOccurrenceRowsAsync(restart,0,0,ct);
    });
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_worker_queued_organization_writer_does_not_deadlock_source_first_borrowed_fences(bool legacy)=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);await CreateOccurrenceScheduleAsync(f,subject,clock,ct,legacy);
        var actorGate=new OccurrenceActorAcquireGate(new ArtimationStoredActorAuthority(f.ControlPlanes,clock));
        var executor=new WorkerExecutor(OccurrenceService(f,clock,actors:actorGate));var pending=WorkerSweep(f,clock,executor).SweepAsync(ct);
        await using var writer=await f.OpenConnectionAsync(false,ct);await using var disable=writer.CreateCommand();disable.CommandTimeout=30;
        disable.CommandText="UPDATE organizations SET \"IsActive\"=FALSE WHERE \"Id\"=@target";disable.Parameters.AddWithValue("target",f.Target);Task<int>? changing=null;
        try
        {
            await actorGate.Entered.WaitAsync(TimeSpan.FromSeconds(15),ct);changing=disable.ExecuteNonQueryAsync(ct);await f.WaitForBlockingAsync(writer.ProcessID,ct);Assert.False(changing.IsCompleted);
            await using(var outside=f.OpenTenant())await AssertOccurrenceRowsAsync(outside,0,0,ct);
            actorGate.Release();var result=await pending.WaitAsync(TimeSpan.FromSeconds(20),ct);Assert.Equal(1,result.DecisionsCommitted);Assert.Equal(0,result.Unavailable);
            Assert.Equal(1,await changing.WaitAsync(TimeSpan.FromSeconds(15),ct));await using var restart=f.OpenTenant();await AssertOccurrenceRowsAsync(restart,1,1,ct);
            Assert.Equal("Committed",(await restart.Set<ArtimationRunScheduleDispatchState>().SingleAsync(ct)).Outcome);
        }
        finally{actorGate.Release();await pending;if(changing is not null)await changing;}
    });
    [Fact]
    public Task PostgreSql_schedule_worker_down_up_with_empty_bookkeeping_preserves_released_occurrence_and_run_history()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        var schedule=await CreateOccurrenceScheduleAsync(f,subject,clock,ct);await using var db=f.OpenTenant();await OccurrenceService(f,clock).AdmitScheduledAsync(db,f.Target,OccurrenceCommand(schedule),ct);
        var migration=await WorkerMigrationAsync(db,ct);var baseline=await OccurrenceDurableHistoryAsync(f,ct,excludeBatchSchema:true);db.ChangeTracker.Clear();
        await db.GetService<IMigrator>().MigrateAsync(migration.Previous,ct);Assert.Equal(baseline,await OccurrenceDurableHistoryAsync(f,ct,excludeBatchSchema:true));
        await db.GetService<IMigrator>().MigrateAsync(migration.Latest,ct);Assert.Equal(baseline,await OccurrenceDurableHistoryAsync(f,ct,excludeBatchSchema:true));Assert.False(db.Database.HasPendingModelChanges());
        Assert.Empty(await db.Set<ArtimationRunScheduleDispatchState>().ToArrayAsync(ct));Assert.Empty(await db.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync(ct));await AssertOccurrenceRowsAsync(db,1,1,ct);
    });
    [Fact]
    public Task PostgreSql_schedule_worker_down_refuses_loss_of_claim_and_system_history_without_changing_any_execution()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await CreateOccurrenceScheduleAsync(f,subject,clock,ct);var candidate=await ClaimWorkerAsync(f,clock,ct);await using var db=f.OpenTenant();var migration=await WorkerMigrationAsync(db,ct);
        var baseline=await OccurrenceDurableHistoryAsync(f,ct);var error=await Assert.ThrowsAsync<PostgresException>(()=>db.GetService<IMigrator>().MigrateAsync(migration.Previous,ct));
        Assert.Equal(PostgresErrorCodes.RaiseException,error.SqlState);Assert.Equal(baseline,await OccurrenceDurableHistoryAsync(f,ct));Assert.Contains(migration.Migration,await db.Database.GetAppliedMigrationsAsync(ct));
        Assert.Equal(candidate.AttemptId,(await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync(ct)).ClaimId);Assert.Single(await db.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync(ct));await AssertOccurrenceRowsAsync(db,0,0,ct);
    });
    [Fact]
    public Task PostgreSql_schedule_worker_resolves_provider_recipe_in_its_canonical_owner_but_keeps_every_execution_in_target()=>RunOccurrenceOwnerAsync(async(f,subject,clock,owner,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);var scopes=new ScheduleOwnerScopes(f.ActorOrganizationId,owner);
        var publications=new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes,scopes);
        await using var recipeDb=new Arty.Api.Data.Tenant.TenantDbContext(owner.Options<Arty.Api.Data.Tenant.TenantDbContext>());
        var selection=await SeedTypedSchedulePublicationAsync(f,recipeDb,f.ActorOrganizationId,true,ct);
        await CreateOccurrenceScheduleAsync(f,subject,clock,ct,selection:selection,publications:publications);
        var executor=new WorkerExecutor(OccurrenceService(f,clock,publications));var result=await WorkerSweep(f,clock,executor).SweepAsync(ct);
        Assert.Equal(1,result.DecisionsCommitted);Assert.Equal(0,result.Unavailable);await using var target=f.OpenTenant();await AssertOccurrenceRowsAsync(target,1,1,ct);
        var binding=await target.ArtimationExecutionBindings.SingleAsync(ct);Assert.Equal(f.Target,binding.TargetOrganizationId);Assert.Equal(f.ActorOrganizationId,binding.RecipeOwnerOrganizationId);
        Assert.Equal("Provider",binding.RecipeSourceType);Assert.NotEmpty(scopes.Requested);Assert.All(scopes.Requested,id=>Assert.Equal(f.ActorOrganizationId,id));
        Assert.Empty(await recipeDb.ArtimationJobs.ToArrayAsync(ct));Assert.Empty(await recipeDb.ArtimationRunAdmissions.ToArrayAsync(ct));
    });
    [Fact]
    public Task PostgreSql_schedule_worker_expired_claim_acknowledges_history_while_paused_and_creator_grant_revoked_without_new_execution()=>RunOccurrenceAsync(async(f,subject,clock,ct)=>
    {
        await EnsureWorkerDirectorySchemaAsync(f,clock,ct);var schedule=await CreateOccurrenceScheduleAsync(f,subject,clock,ct);var candidate=await ClaimWorkerAsync(f,clock,ct);
        ArtimationScheduledRunAdmissionResult run;await using(var db=f.OpenTenant())run=await OccurrenceService(f,clock).AdmitScheduledAsync(db,f.Target,candidate.Command,ct);
        await using(var manager=f.OpenTenant())
        {
            var root=await manager.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct);
            await OccurrenceManagement(f,clock).PauseAsync(manager,f.Target,new(schedule.Id,root.ConcurrencyToken),OccurrenceCurrent(subject),ct);
        }
        await using(var control=f.OpenActorControl()){(await control.ThirdPartyAccessGrants.SingleAsync(value=>value.Id==f.AccessGrantId,ct)).RevokedAtUtc=clock.Now;await control.SaveChangesAsync(ct);}
        clock.Now=clock.Now.AddSeconds(301);var executor=new WorkerExecutor(OccurrenceService(f,clock));var result=await WorkerSweep(f,clock,executor).SweepAsync(ct);
        Assert.Equal(1,result.Acknowledged);Assert.Equal(0,executor.Calls);await using var restart=f.OpenTenant();await AssertOccurrenceRowsAsync(restart,1,1,ct);
        Assert.Equal("Paused",(await restart.ArtimationRunSchedules.SingleAsync(ct)).Status);Assert.Equal(run.OccurrenceId,(await restart.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync(value=>value.Outcome=="Acknowledged",ct)).OccurrenceId);
    });
}