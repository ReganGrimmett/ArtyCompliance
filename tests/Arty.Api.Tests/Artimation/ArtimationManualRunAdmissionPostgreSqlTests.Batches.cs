using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_batch_atomic_child_receipt_intent_binding_audits_and_idempotent_restart()=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);ArtimationRunAdmissionResult first;
        await using(var db=f.OpenTenant())first=await BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct);
        await using(var restart=f.OpenTenant())
        {
            var replay=await BatchAdmission(f,subject).AdmitBulkAsync(restart,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct);
            Assert.True(replay.WasReplay);Assert.Equal(first.AdmissionId,replay.AdmissionId);Assert.Equal(first.Job.Id,replay.Job.Id);
            await AssertAtomicCountsAsync(restart,1,ct);Assert.Single(await restart.ArtimationRunBatchIntents.ToArrayAsync(ct));
            var receipt=await restart.ArtimationRunAdmissions.SingleAsync(ct);Assert.Equal("Bulk",receipt.OperationKind);Assert.Equal(selected.Batch.Id,receipt.BatchId);
            Assert.Equal(f.ActorOrganizationId,receipt.ActorOrganizationId);Assert.Equal(f.Target,receipt.TargetOrganizationId);
            var proof=await ArtimationRunAdmissionService.ReadCommittedBulkAsync(restart,selected.Batch,selected.Item,ct);Assert.NotNull(proof);Assert.Equal(first.Job.Id,proof.Id);Assert.Equal(first.Job.ExecutionBindingId,proof.ExecutionBindingId);
        }
    });
    [Theory]
    [InlineData(false)][InlineData(true)]
    public Task PostgreSql_batch_genuine_two_target_databases_keep_independent_authority_admission_and_results(bool revokeFirst)=>RunBatchTwoTargetsAsync(async(a,b,subject,scopes,ct)=>
    {
        var service=BatchService(a,subject,scopes);var state=await service.CreateAsync(a.ActorOrganizationId,new("real-two-targets",new[]{BatchSelection(a),BatchSelection(b)}),subject.Owner,ct);
        if(revokeFirst){await using var central=a.OpenActorControl();(await central.ThirdPartyAccessGrants.SingleAsync(x=>x.Id==a.AccessGrantId,ct)).RevokedAtUtc=subject.Clock.Now;await central.SaveChangesAsync(ct);}
        Assert.Equal(2,await service.SweepAsync(new(){TargetsPerSweep=2},ct));var result=await service.GetAsync(a.ActorOrganizationId,state.Id,subject.Owner,ct);
        Assert.Equal(revokeFirst?"Blocked":"Queued",result.Items.Single(x=>x.TargetOrganizationId==a.Target).Outcome);
        Assert.Equal("Queued",result.Items.Single(x=>x.TargetOrganizationId==b.Target).Outcome);
        await using var first=a.OpenTenant();await using var second=b.OpenTenant();
        Assert.Equal(revokeFirst?0:1,await first.ArtimationJobs.CountAsync(ct));Assert.Equal(1,await second.ArtimationJobs.CountAsync(ct));
        Assert.All(await first.ArtimationExecutionBindings.ToArrayAsync(ct),x=>Assert.Equal(a.Target,x.TargetOrganizationId));
        Assert.All(await second.ArtimationExecutionBindings.ToArrayAsync(ct),x=>{Assert.Equal(b.Target,x.TargetOrganizationId);Assert.Equal(a.ActorOrganizationId,x.ActorOrganizationId);});
        Assert.Contains(a.Target,scopes.Requested);Assert.Contains(b.Target,scopes.Requested);
    });
    [Fact]
    public Task PostgreSql_batch_simultaneous_manifest_creation_has_one_original_request_and_one_set_of_children()=>RunBatchAsync(async(f,subject,ct)=>
    {
        var command=new CreateArtimationRunBatchCommand("concurrent-manifest",new[]{BatchSelection(f)});
        var outcomes=await Task.WhenAll(BatchService(f,subject).CreateAsync(f.ActorOrganizationId,command,subject.Owner,ct),BatchService(f,subject).CreateAsync(f.ActorOrganizationId,command,subject.Owner,ct));
        Assert.Equal(outcomes[0].Id,outcomes[1].Id);await using var central=f.OpenActorControl();Assert.Single(await central.ArtimationRunBatches.ToArrayAsync(ct));
        Assert.Single(await central.ArtimationRunBatchItems.ToArrayAsync(ct));await using var target=f.OpenTenant();await AssertAtomicCountsAsync(target,0,ct);
    });
    [Fact]
    public Task PostgreSql_batch_concurrent_bounded_sweeps_claim_a_child_once_and_restart_does_not_reenqueue()=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);var counts=await Task.WhenAll(BatchService(f,subject).SweepAsync(new(){TargetsPerSweep=1},ct),BatchService(f,subject).SweepAsync(new(){TargetsPerSweep=1},ct));
        Assert.Equal(1,counts.Sum());Assert.Equal(0,await BatchService(f,subject).SweepAsync(new(){TargetsPerSweep=1},ct));
        await using var target=f.OpenTenant();await AssertAtomicCountsAsync(target,1,ct);await using var central=f.OpenActorControl();Assert.Equal("Queued",(await central.ArtimationRunBatchItems.SingleAsync(ct)).Outcome);
    });
    [Theory]
    [InlineData(false)][InlineData(true)]
    public Task PostgreSql_batch_commit_fault_rolls_back_or_recovers_exact_durable_result(bool afterCommit)=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);var fault=new BatchCommitFault(afterCommit){Armed=true};
        await using(var db=f.OpenTenant(fault))
            await Assert.ThrowsAnyAsync<Exception>(()=>BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct));
        Assert.Equal(1,fault.Calls);
        await using(var restart=f.OpenTenant())
        {
            await AssertAtomicCountsAsync(restart,afterCommit?1:0,ct);Assert.Equal(afterCommit?1:0,await restart.ArtimationRunBatchIntents.CountAsync(ct));
            var recovered=await ArtimationRunAdmissionService.ReadCommittedBulkAsync(restart,selected.Batch,selected.Item,ct);
            if(afterCommit)Assert.NotNull(recovered);else Assert.Null(recovered);
        }
        if(afterCommit){await using var central=f.OpenActorControl();(await central.ThirdPartyAccessGrants.SingleAsync(x=>x.Id==f.AccessGrantId,ct)).RevokedAtUtc=subject.Clock.Now;await central.SaveChangesAsync(ct);}
        await BatchService(f,subject).SweepAsync(new(){TargetsPerSweep=1},ct);await using var final=f.OpenTenant();await AssertAtomicCountsAsync(final,1,ct);
    });
    [Fact]
    public Task PostgreSql_batch_exact_grant_expiry_after_save_rolls_back_all_child_rows_before_commit()=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);var gate=new OccurrenceSaveGate();await using var db=f.OpenTenant(gate);
        var pending=BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct);
        try{await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15),ct);subject.Clock.Now=subject.Clock.Now.AddDays(2);gate.Release();await Assert.ThrowsAnyAsync<Exception>(()=>pending);}
        finally{gate.Release();}
        await using var restart=f.OpenTenant();await AssertAtomicCountsAsync(restart,0,ct);Assert.Empty(await restart.ArtimationRunBatchIntents.ToArrayAsync(ct));
    });
    [Fact]
    public Task PostgreSql_batch_permission_revocation_waits_on_original_child_fence_then_blocks_the_next_batch()=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);var later=await CreateBatchAsync(f,subject,ct);var gate=new OccurrenceSaveGate();await using var db=f.OpenTenant(gate);
        var pending=BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct);
        await using var writer=await f.OpenConnectionAsync(false,ct);await using var command=writer.CreateCommand();command.CommandText="DELETE FROM role_permissions WHERE \"Id\"=@id";command.Parameters.AddWithValue("id",subject.Actor.CollectMappingId);
        Task<int>? revoked=null;
        try{await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15),ct);revoked=command.ExecuteNonQueryAsync(ct);await f.WaitForBlockingAsync(writer.ProcessID,ct);gate.Release();await pending;Assert.Equal(1,await revoked);}
        finally{gate.Release();}
        await using(var next=f.OpenTenant())await Assert.ThrowsAnyAsync<Exception>(()=>BatchAdmission(f,subject).AdmitBulkAsync(next,later.Batch,later.Item,new(f.ControlPlanes,subject.Clock),ct));
        await using var restart=f.OpenTenant();await AssertAtomicCountsAsync(restart,1,ct);
    });
    [Fact]
    public Task PostgreSql_batch_cancel_waits_for_fenced_admission_and_preserves_independent_committed_child()=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);var gate=new OccurrenceSaveGate();await using var db=f.OpenTenant(gate);
        var pending=BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct);
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15),ct);var cancel=BatchService(f,subject).CancelAsync(f.ActorOrganizationId,selected.Batch.Id,selected.Batch.ConcurrencyToken,subject.Owner,ct);
            await Task.Delay(150,ct);Assert.False(cancel.IsCompleted);gate.Release();await pending;Assert.True((await cancel).Cancelled);
        }
        finally{gate.Release();}
        await BatchService(f,subject).SweepAsync(new(){TargetsPerSweep=1},ct);await using var central=f.OpenActorControl();Assert.Equal("Queued",(await central.ArtimationRunBatchItems.SingleAsync(ct)).Outcome);
        await using var restart=f.OpenTenant();await AssertAtomicCountsAsync(restart,1,ct);
    });
    [Theory]
    [InlineData("intent")][InlineData("receipt")][InlineData("audit")][InlineData("runtime")][InlineData("receipt-loss")]
    public Task PostgreSql_batch_corrupt_or_missing_modern_history_stays_uncertain_without_new_admission(string corruption)=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);await using(var db=f.OpenTenant())await BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct);
        await using(var db=f.OpenTenant())
        {
            var sql=corruption switch{
                "intent"=>"UPDATE artimation_run_batch_intents SET \"Fingerprint\"=repeat('a',64)",
                "receipt"=>"UPDATE artimation_run_admissions SET \"RequestFingerprint\"=repeat('a',64)",
                "audit"=>"UPDATE artimation_audit_events SET \"MetadataJson\"=jsonb_build_object() WHERE \"EventType\"='artimation.run.admitted'",
                "runtime"=>"UPDATE artimation_jobs SET \"RuntimeContextFingerprint\"=repeat('a',64)",
                _=>"DELETE FROM artimation_run_batch_intents; DELETE FROM artimation_run_admissions"};
            await db.Database.ExecuteSqlRawAsync(sql,ct);
        }
        await BatchService(f,subject).SweepAsync(new(){TargetsPerSweep=1},ct);await using var central=f.OpenActorControl();var item=await central.ArtimationRunBatchItems.SingleAsync(ct);
        Assert.Equal("Uncertain",item.Outcome);Assert.Null(item.JobId);await using var target=f.OpenTenant();Assert.Single(await target.ArtimationJobs.ToArrayAsync(ct));
    });
    [Fact]
    public Task PostgreSql_batch_target_intent_and_receipt_foreign_pins_are_restrictive_and_immutable()=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);await using(var db=f.OpenTenant())await BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct);
        await using(var db=f.OpenTenant())
        {
            var intent=await db.ArtimationRunBatchIntents.SingleAsync(ct);intent.TargetOrganizationId=f.ForeignTarget;
            await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync(ct));
        }
        await using var connection=await f.OpenConnectionAsync(true,ct);await using var command=connection.CreateCommand();
        command.CommandText="UPDATE artimation_run_batch_intents SET \"TargetOrganizationId\"=@foreign";command.Parameters.AddWithValue("foreign",f.ForeignTarget);
        var error=await Assert.ThrowsAsync<PostgresException>(()=>command.ExecuteNonQueryAsync(ct));Assert.Equal(PostgresErrorCodes.ForeignKeyViolation,error.SqlState);
    });
    [Fact]
    public Task PostgreSql_batch_owned_child_rejects_dirty_and_caller_transaction_without_discarding_them()=>RunBatchAsync(async(f,subject,ct)=>
    {
        var selected=await CreateBatchAsync(f,subject,ct);
        await using(var db=f.OpenTenant())
        {
            var user=new Arty.Api.Data.Tenant.Entities.ArtimationAuditEvent{EventType="synthetic.caller",TargetOrganizationId=f.Target};db.Add(user);
            var error=await Assert.ThrowsAsync<ArtimationRunAdmissionException>(()=>BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct));
            Assert.Equal("artimation.run.unit_of_work_dirty",error.Code);Assert.Equal(EntityState.Added,db.Entry(user).State);
        }
        await using(var db=f.OpenTenant())await using(var transaction=await db.Database.BeginTransactionAsync(ct))
        {
            await Assert.ThrowsAsync<ArtimationRunAdmissionException>(()=>BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct));
            Assert.Same(transaction,db.Database.CurrentTransaction);await transaction.RollbackAsync(ct);
        }
        await using var restart=f.OpenTenant();await AssertAtomicCountsAsync(restart,0,ct);
    });
    [Fact]
    public Task PostgreSql_batch_tenant_migration_empty_roundtrip_and_populated_history_guard_preserve_receipts()=>RunBatchAsync(async(f,subject,ct)=>
    {
        await using(var db=f.OpenTenant())
        {
            Assert.False(db.Database.HasPendingModelChanges());var migrations=db.Database.GetMigrations().ToArray();
            var migration=Assert.Single(migrations,x=>x.EndsWith("_Step241GRunBatchIntents",StringComparison.Ordinal));var index=Array.IndexOf(migrations,migration);Assert.True(index>0);
            await db.GetService<IMigrator>().MigrateAsync(migrations[index-1],ct);await db.Database.MigrateAsync(ct);Assert.False(db.Database.HasPendingModelChanges());
        }
        var selected=await CreateBatchAsync(f,subject,ct);await using(var db=f.OpenTenant())await BatchAdmission(f,subject).AdmitBulkAsync(db,selected.Batch,selected.Item,new(f.ControlPlanes,subject.Clock),ct);
        await using var restart=f.OpenTenant();var all=restart.Database.GetMigrations().ToArray();var batchMigration=Assert.Single(all,x=>x.EndsWith("_Step241GRunBatchIntents",StringComparison.Ordinal));var batchIndex=Array.IndexOf(all,batchMigration);Assert.True(batchIndex>0);
        var error=await Assert.ThrowsAsync<PostgresException>(()=>restart.GetService<IMigrator>().MigrateAsync(all[batchIndex-1],ct));
        Assert.Equal("P0001",error.SqlState);Assert.Single(await restart.ArtimationRunBatchIntents.ToArrayAsync(ct));await AssertAtomicCountsAsync(restart,1,ct);
    });
    [Fact]
    public Task PostgreSql_batch_central_migration_empty_roundtrip_and_manifest_only_guard_execute_before_drops()=>RunBatchAsync(async(f,subject,ct)=>
    {
        await using var db=f.OpenActorControl();Assert.False(db.Database.HasPendingModelChanges());var assembly=db.GetService<IMigrationsAssembly>();
        var migration=assembly.CreateMigration(Assert.Single(assembly.Migrations,x=>x.Key.EndsWith("_Step241GRunBatchManifest")).Value,db.Database.ProviderName!);
        Assert.Equal(2,migration.UpOperations.OfType<CreateTableOperation>().Count());Assert.IsType<SqlOperation>(migration.DownOperations[0]);
        var generator=db.GetService<IMigrationsSqlGenerator>();var model=db.GetService<IDesignTimeModel>().Model;
        foreach(var command in generator.Generate(migration.DownOperations,model))await db.Database.ExecuteSqlRawAsync(command.CommandText.Replace("{","{{").Replace("}","}}"),ct);
        foreach(var command in generator.Generate(migration.UpOperations,model))await db.Database.ExecuteSqlRawAsync(command.CommandText.Replace("{","{{").Replace("}","}}"),ct);
        await CreateBatchAsync(f,subject,ct);
        var down=generator.Generate(migration.DownOperations,model);var error=await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlRawAsync(down[0].CommandText.Replace("{","{{").Replace("}","}}"),ct));
        Assert.Equal("P0001",error.SqlState);Assert.Single(await db.ArtimationRunBatches.ToArrayAsync(ct));Assert.Single(await db.ArtimationRunBatchItems.ToArrayAsync(ct));
    });
}
