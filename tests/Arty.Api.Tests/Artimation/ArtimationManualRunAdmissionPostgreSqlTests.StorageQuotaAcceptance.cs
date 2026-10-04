using System.Data.Common;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_shared_storage_budget_serializes_ordinary_upload_against_original_workload_stage(bool stageWins)=>RunStorageQuotaAsync(async(f,ct)=>
    {
        var declaration=await f.AdmitStageDeclarationAsync(60,ct);
        var gate=new StorageQuotaSaveGate(); var waiter=new StorageQuotaBudgetWaiter();
        await using var firstDb=f.Open(stageWins?null:gate);
        await using var secondDb=f.Open(stageWins?waiter:null);
        Task winner=stageWins?ReserveStorageStageAsync(f,declaration,gate,ct):f.Service(firstDb).StartAsync(f.Command(60),ct);
        Task loser=Task.CompletedTask;
        try
        {
            await WaitStorageGateAsync(winner,gate.Entered.Task,ct);
            loser=stageWins?f.Service(secondDb).StartAsync(f.Command(60),ct):ReserveStorageStageAsync(f,declaration,waiter,ct);
            await WaitStorageGateAsync(loser,waiter.Entered.Task,ct);
            await f.Source.WaitForBlockingAsync(waiter.BackendPid,ct); Assert.False(loser.IsCompleted);
            gate.Release.TrySetResult(true); await winner.WaitAsync(TimeSpan.FromSeconds(30),ct);
            var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>loser.WaitAsync(TimeSpan.FromSeconds(30),ct));
            Assert.Equal("artifact.upload.tenant_quota_exceeded",denied.Code);
        }
        finally { gate.Release.TrySetResult(true); if(!winner.IsCompleted) await winner; if(!loser.IsCompleted) { try { await loser; } catch(ArtifactUploadValidationException) { } } }
        await using var outside=f.Open(); var reservation=Assert.Single(await outside.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(60,reservation.ExpectedBytes); Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,reservation.State);
        Assert.Equal(stageWins?ArtifactStorageQuotaOwnerKinds.InvocationStage:ArtifactStorageQuotaOwnerKinds.OrdinaryUpload,reservation.OwnerKind);
        Assert.Equal(stageWins?1:0,await outside.ArtimationInvocationOutputStages.CountAsync(ct));
        Assert.Equal(stageWins?0:1,await outside.ArtifactUploadSessions.CountAsync(ct));
        Assert.Equal(1,await outside.ArtimationActionInvocations.CountAsync(ct)); Assert.Equal(1,await outside.ArtimationInvocationEvents.CountAsync(ct));
        Assert.Equal(stageWins?0:1,f.Provider.BeginCalls);
    });

    [Fact]
    public Task PostgreSql_same_ordinary_operation_race_has_one_owner_and_charge_with_exact_provider_identity()=>RunStorageQuotaAsync(async(f,ct)=>
    {
        var gate=new StorageQuotaSaveGate(); var waiter=new StorageQuotaBudgetWaiter();
        await using var first=f.Open(gate); await using var second=f.Open(waiter);
        var command=f.Command(50); var winner=f.Service(first).StartAsync(command,ct); Task<ArtifactUploadSessionResult>? retry=null;
        try
        {
            await WaitStorageGateAsync(winner,gate.Entered.Task,ct); retry=f.Service(second).StartAsync(command,ct);
            await WaitStorageGateAsync(retry,waiter.Entered.Task,ct); await f.Source.WaitForBlockingAsync(waiter.BackendPid,ct);
            Assert.False(retry.IsCompleted); gate.Release.TrySetResult(true);
            var result=await winner.WaitAsync(TimeSpan.FromSeconds(30),ct); var replay=await retry.WaitAsync(TimeSpan.FromSeconds(30),ct);
            Assert.Equal(result.UploadSessionId,replay.UploadSessionId);
        }
        finally { gate.Release.TrySetResult(true); if(!winner.IsCompleted) await winner; if(retry is not null&&!retry.IsCompleted) await retry; }
        await using var outside=f.Open(); Assert.Single(await outside.ArtifactUploadSessions.AsNoTracking().ToArrayAsync(ct));
        var charged=Assert.Single(await outside.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync(ct)); Assert.Equal(50,charged.ExpectedBytes);
        Assert.Single(f.Provider.Sessions); Assert.Equal(1,await outside.ArtifactLifecycleEvents.CountAsync(value=>value.EventType=="artifact.upload.started",ct));
        var persistedOwner=await outside.ArtifactUploadSessions.AsNoTracking().SingleAsync(ct);
        Assert.Equal("synthetic-provider-"+persistedOwner.Id.ToString("N"),persistedOwner.ProviderSessionId);
        Assert.Equal(f.StorageId,persistedOwner.StorageBindingId); Assert.Equal(f.StorageHash,persistedOwner.StorageBindingFingerprint);
        var before=await f.SnapshotAsync(ct); var calls=f.Provider.BeginCalls;
        var conflict=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>f.Service(second).StartAsync(command with { FileSizeBytes=51 },ct));
        Assert.Equal("artifact.upload.operation_reuse_conflict",conflict.Code); Assert.Equal(before,await f.SnapshotAsync(ct)); Assert.Equal(calls,f.Provider.BeginCalls);
    });

    [Fact]
    public Task PostgreSql_same_operation_for_distinct_artifacts_has_distinct_resource_scoped_admission()=>RunStorageQuotaAsync(async(f,ct)=>
    {
        var other=await f.AddArtifactAsync(ct); var operation=Guid.NewGuid(); await using var db=f.Open();
        var first=await f.Service(db).StartAsync(f.Command(10,operation),ct);
        var second=await f.Service(db).StartAsync(f.Command(10,operation,other.Id),ct);
        Assert.NotEqual(first.UploadSessionId,second.UploadSessionId);
        await using var outside=f.Open(); var reservations=await outside.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync(ct);
        Assert.Equal(2,reservations.Length); Assert.All(reservations,value=>Assert.Equal(operation,value.OperationId));
        Assert.Equal(new[]{f.Artifact.Id,other.Id}.Order(),reservations.Select(value=>value.OwnerResourceId).Order()); Assert.Equal(20,reservations.Sum(value=>value.ExpectedBytes));
    });

    [Fact]
    public Task PostgreSql_quota_counts_all_canonical_files_once_and_legacy_scalar_only_without_files()=>RunStorageQuotaAsync(async(f,ct)=>
    {
        await using(var seed=f.Open())
        {
            var canonical=new ArtifactVersion { ArtifactId=f.Artifact.Id,VersionNumber=1,FileName="primary.pdf",StorageObjectKey="synthetic/canonical",ContentType="application/pdf",FileSizeBytes=10,Sha256Hash=new string('a',64) };
            var legacy=new ArtifactVersion { ArtifactId=f.Artifact.Id,VersionNumber=2,FileName="legacy.pdf",StorageObjectKey="synthetic/legacy",ContentType="application/pdf",FileSizeBytes=12,Sha256Hash=new string('a',64) };
            seed.AddRange(canonical,legacy);
            seed.ArtifactFiles.AddRange(new ArtifactFile { ArtifactVersionId=canonical.Id,Ordinal=1,FileName="one.pdf",StorageObjectKey="synthetic/one",ContentType="application/pdf",FileSizeBytes=10,Sha256Hash=new string('a',64) },
                new ArtifactFile { ArtifactVersionId=canonical.Id,Ordinal=2,FileName="two.pdf",StorageObjectKey="synthetic/two",ContentType="application/pdf",FileSizeBytes=20,Sha256Hash=new string('a',64) });
            await seed.SaveChangesAsync(ct);
        }
        await using var db=f.Open(); await f.Service(db).StartAsync(f.Command(58),ct);
        var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>f.Service(db).StartAsync(f.Command(1),ct)); Assert.Equal("artifact.upload.tenant_quota_exceeded",denied.Code);
        await using var outside=f.Open(); Assert.Equal(58,(await outside.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync(ct)).ExpectedBytes); Assert.Equal(1,f.Provider.BeginCalls);
    });

    [Fact]
    public Task PostgreSql_provider_completion_outage_keeps_reserved_charge_then_exact_retry_materializes_once()=>RunStorageQuotaAsync(async(f,ct)=>
    {
        await using var db=f.Open(); var service=f.Service(db); var session=await service.StartAsync(f.Command(50),ct);
        for(var number=1;number<=session.PartCount;number++)
            session=await service.RecordPartAsync(new(f.Source.Target,null,f.Artifact.Id,session.UploadSessionId,number,10,new string('a',64),"synthetic-etag-"+number,f.Actor),ct);
        f.Provider.FailComplete=true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>service.CompleteAsync(new(f.Source.Target,null,f.Artifact.Id,session.UploadSessionId,session.ConcurrencyToken,f.Actor),ct));
        await using(var outside=f.Open())
        {
            var owner=await outside.ArtifactUploadSessions.AsNoTracking().SingleAsync(ct); Assert.Equal(ArtifactUploadSessionStates.Completing,owner.Status);
            Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,(await outside.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync(ct)).State);
            Assert.Empty(await outside.ArtifactVersions.AsNoTracking().ToArrayAsync(ct)); Assert.Empty(await outside.ArtifactFiles.AsNoTracking().ToArrayAsync(ct));
            session=session with { ConcurrencyToken=owner.ConcurrencyToken };
        }
        f.Provider.FailComplete=false;
        await service.CompleteAsync(new(f.Source.Target,null,f.Artifact.Id,session.UploadSessionId,session.ConcurrencyToken,f.Actor),ct);
        await using(var outside=f.Open())
        {
            var version=Assert.Single(await outside.ArtifactVersions.AsNoTracking().ToArrayAsync(ct)); var file=Assert.Single(await outside.ArtifactFiles.AsNoTracking().ToArrayAsync(ct));
            Assert.Equal(ArtifactStorageStates.Quarantined,version.StorageState); Assert.Equal(version.Id,file.ArtifactVersionId);
            Assert.Equal(ArtifactStorageQuotaReservationStates.Materialized,(await outside.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync(ct)).State);
            Assert.Single(await outside.ArtifactStorageAdmissionSettlements.AsNoTracking().ToArrayAsync(ct)); Assert.Single(await outside.ArtifactMalwareScans.AsNoTracking().ToArrayAsync(ct));
        }
        await f.Service(db).StartAsync(f.Command(50),ct);
        var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>f.Service(db).StartAsync(f.Command(1),ct)); Assert.Equal("artifact.upload.tenant_quota_exceeded",denied.Code);
        Assert.Equal(2,f.Provider.CompleteCalls);
    });

    [Fact]
    public Task PostgreSql_abort_is_durable_before_provider_cleanup_and_failed_delete_keeps_charge_until_verified_retry()=>RunStorageQuotaAsync(async(f,ct)=>
    {
        await using var db=f.Open(); var service=f.Service(db); var session=await service.StartAsync(f.Command(100),ct);
        f.Provider.FailDelete=true;
        f.Provider.BeforeDelete=async()=>
        {
            await using var observer=f.Open(); var owner=await observer.ArtifactUploadSessions.AsNoTracking().SingleAsync(ct);
            Assert.Equal(ArtifactUploadSessionStates.Aborted,owner.Status);
            Assert.Equal(ArtifactStorageQuotaReservationStates.CleanupPending,(await observer.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync(ct)).State);
            Assert.Equal(f.StorageId,owner.StorageBindingId); Assert.Equal(f.StorageHash,owner.StorageBindingFingerprint);
        };
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>service.AbortAsync(new(f.Source.Target,null,f.Artifact.Id,session.UploadSessionId,session.ConcurrencyToken,f.Actor),ct));
        var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>service.StartAsync(f.Command(1),ct)); Assert.Equal("artifact.upload.tenant_quota_exceeded",denied.Code);
        f.Provider.FailDelete=false;
        await using(var observer=f.Open()) session=session with { ConcurrencyToken=(await observer.ArtifactUploadSessions.AsNoTracking().SingleAsync(ct)).ConcurrencyToken };
        await service.AbortAsync(new(f.Source.Target,null,f.Artifact.Id,session.UploadSessionId,session.ConcurrencyToken,f.Actor),ct);
        await using(var observer=f.Open())
        {
            Assert.Equal(ArtifactStorageQuotaReservationStates.Released,(await observer.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync(ct)).State);
            Assert.Equal(2,await observer.ArtifactStorageAdmissionSettlements.CountAsync(ct)); Assert.Empty(await observer.ArtifactVersions.AsNoTracking().ToArrayAsync(ct));
        }
        await service.StartAsync(f.Command(100),ct); Assert.Equal(2,f.Provider.DeleteCalls);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_quota_rejects_caller_transaction_or_dirty_scope_without_owning_user_work(bool dirty)=>RunStorageQuotaAsync(async(f,ct)=>
    {
        await using var db=f.Open(); var pending=new Artifact { OwnerOrganizationId=f.Source.Target,Name="Caller pending work",Status=ArtifactLifecycleStates.Pending };
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? caller=null;
        try
        {
            if(dirty) db.Artifacts.Add(pending);
            else
            {
                caller=await db.Database.BeginTransactionAsync(ct);
                db.Artifacts.Add(pending); await db.SaveChangesAsync(ct);
                Assert.False(db.ChangeTracker.HasChanges()); Assert.Equal(EntityState.Unchanged,db.Entry(pending).State);
            }
            await Assert.ThrowsAsync<ArtifactUploadConcurrencyException>(()=>f.Scopes().OpenOrdinaryAsync(db,f.Source.Target,ct));
            if(dirty) Assert.Equal(EntityState.Added,db.Entry(pending).State);
            else { Assert.Same(caller,db.Database.CurrentTransaction); Assert.Equal(EntityState.Unchanged,db.Entry(pending).State); }
            await using(var beforeCommit=f.Open()) Assert.False(await beforeCommit.Artifacts.AsNoTracking().AnyAsync(value=>value.Id==pending.Id,ct));
            if(dirty) await db.SaveChangesAsync(ct); else await caller!.CommitAsync(ct);
            await using var observer=f.Open(); var retained=await observer.Artifacts.AsNoTracking().SingleAsync(value=>value.Id==pending.Id,ct);
            Assert.Equal(pending.OwnerOrganizationId,retained.OwnerOrganizationId); Assert.Equal(pending.Name,retained.Name); Assert.Equal(pending.Status,retained.Status);
            Assert.Empty(await observer.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync(ct));
            Assert.Equal(0,f.Provider.BeginCalls);
        }
        finally { if(caller is not null) await caller.DisposeAsync(); }
    });

    [Fact]
    public Task PostgreSql_stage_original_grant_revoked_after_save_await_rolls_back_stage_reservation_before_commit()=>RunStorageQuotaAsync(async(f,ct)=>
    {
        var admission=await f.AdmitStageDeclarationAsync(50,ct); var before=await f.SnapshotAsync(ct); var history=await RunnerOperationHistoryAsync(f.Source,ct);
        var gate=new StorageQuotaAfterSaveGate(); var pending=ReserveStorageStageAsync(f,admission,gate,ct);
        try
        {
            await WaitStorageGateAsync(pending,gate.Entered.Task,ct);
            await using(var observer=f.Open()) Assert.Empty(await observer.ArtimationInvocationOutputStages.AsNoTracking().ToArrayAsync(ct));
            await using(var writer=await f.Source.ControlPlanes.OpenAsync(ct))
            {
                var grant=await writer.Db.ThirdPartyAccessGrants.SingleAsync(value=>value.Id==f.Source.AccessGrantId,ct);
                grant.IsActive=false; grant.RevokedAtUtc=DateTime.UtcNow; await writer.Db.SaveChangesAsync(ct);
            }
            gate.Release.TrySetResult(true);
            var denied=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>pending.WaitAsync(TimeSpan.FromSeconds(30),ct)); Assert.Equal(403,denied.StatusCode);
        }
        finally { gate.Release.TrySetResult(true); if(!pending.IsCompleted) { try { await pending; } catch(ArtimationRunnerWorkloadException) { } } }
        Assert.Equal(before,await f.SnapshotAsync(ct)); Assert.Equal(history,await RunnerOperationHistoryAsync(f.Source,ct));
    });

    [Fact]
    public Task PostgreSql_unledgered_failed_aborted_expired_legacy_sessions_remain_charged_without_inferred_storage_pins()=>RunStorageQuotaAsync(async(f,ct)=>
    {
        var legacy=new List<ArtifactUploadSession>();
        await using(var seed=f.Open())
        {
            foreach(var state in new[]{ArtifactUploadSessionStates.Failed,ArtifactUploadSessionStates.Aborted,ArtifactUploadSessionStates.Expired})
            {
                var owner=new ArtifactUploadSession { OrganizationId=f.Source.Target,ArtifactId=f.Artifact.Id,OperationId=Guid.NewGuid(),
                    Status=state,OriginalFileName="legacy.pdf",NormalizedExtension=".pdf",ContentType="application/pdf",ExpectedBytes=10,
                    ExpectedSha256=new string('a',64),PartSizeBytes=10,PartCount=1,StorageObjectKey="synthetic/legacy/"+Guid.NewGuid().ToString("N"),
                    CreatedByUserId=f.Source.UserId,ActorOrganizationId=f.Source.ActorOrganizationId,AccessPath="ProviderDelegated",Designation="Consultant",
                    AccessGrantId=f.Source.AccessGrantId,CreatedAtUtc=DateTime.UtcNow.AddDays(-2),ExpiresAtUtc=DateTime.UtcNow.AddDays(-1) };
                seed.ArtifactUploadSessions.Add(owner); legacy.Add(owner);
            }
            await seed.SaveChangesAsync(ct);
        }
        await using var db=f.Open(); var service=f.Service(db);
        await service.StartAsync(f.Command(70),ct);
        var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>service.StartAsync(f.Command(1),ct)); Assert.Equal("artifact.upload.tenant_quota_exceeded",denied.Code);
        var before=await f.SnapshotAsync(ct); var begin=f.Provider.BeginCalls;
        foreach(var owner in legacy)
            await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>service.AbortAsync(new(f.Source.Target,null,f.Artifact.Id,owner.Id,owner.ConcurrencyToken,f.Actor),ct));
        Assert.Equal(before,await f.SnapshotAsync(ct)); Assert.Equal(begin,f.Provider.BeginCalls); Assert.Equal(0,f.Provider.AbortCalls); Assert.Equal(0,f.Provider.DeleteCalls);
        await using var observer=f.Open(); var old=await observer.ArtifactUploadSessions.AsNoTracking().Where(value=>legacy.Select(owner=>owner.Id).Contains(value.Id)).ToArrayAsync(ct);
        Assert.Equal(3,old.Length); Assert.All(old,value=> { Assert.Null(value.StorageBindingId); Assert.Null(value.StorageBindingFingerprint); });
        Assert.Equal(70,(await observer.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync(ct)).ExpectedBytes);
    });
    [Theory]
    [InlineData("resource")]
    [InlineData("bytes")]
    [InlineData("storage")]
    [InlineData("operation")]
    [InlineData("seal")]
    public Task PostgreSql_stage_quota_owner_cannot_substitute_original_invocation_content_storage_or_operation(string mutation)=>RunStorageQuotaAsync(async(f,ct)=>
    {
        var declaration=await f.AdmitStageDeclarationAsync(50,ct); var before=await f.SnapshotAsync(ct); var history=await RunnerOperationHistoryAsync(f.Source,ct);
        await using(var operation=await f.OpenOperationAsync(ct))
        await using(var scope=await f.Scopes().OpenInvocationAsync(operation,ct))
        {
            var quota=f.Quota(); await quota.AcquireBudgetAsync(scope,ct);
            var stage=ArtimationInvocationOutputStageReader.Create(declaration); scope.Db.ArtimationInvocationOutputStages.Add(stage);
            var request=new ArtifactStorageQuotaAdmission(stage.TargetOrganizationId,ArtifactStorageQuotaOwnerKinds.InvocationStage,
                stage.InvocationId,stage.Id,stage.UploadOperationId,null,stage.ExpectedBytes,declaration.Output.Sha256Hex,
                stage.StorageBindingId,stage.StorageBindingFingerprint,stage.AdmissionFingerprint,stage.AdmittedAtUtc);
            request=mutation switch
            {
                "resource"=>request with { OwnerResourceId=Guid.NewGuid() },
                "bytes"=>request with { ExpectedBytes=51 },
                "storage"=>request with { StorageBindingId=Guid.NewGuid() },
                "operation"=>request with { OperationId=Guid.NewGuid() },
                _=>request with { OwnerFingerprint=new string('c',64) }
            };
            await Assert.ThrowsAsync<ArtifactUploadConcurrencyException>(()=>quota.ReserveAsync(scope,request,ct));
        }
        Assert.Equal(before,await f.SnapshotAsync(ct)); Assert.Equal(history,await RunnerOperationHistoryAsync(f.Source,ct));
        Assert.Equal(0,f.Provider.BeginCalls); Assert.Equal(0,f.Provider.CompleteCalls);
    });
    private static async Task ReserveStorageStageAsync(StorageQuotaSetup f,ArtimationInvocationOutputAdmission admission,IInterceptor? gate,CancellationToken ct)
    {
        await using var operation=await f.OpenOperationAsync(ct,gate);
        await using var scope=await f.Scopes().OpenInvocationAsync(operation,ct); var quota=f.Quota(); await quota.AcquireBudgetAsync(scope,ct);
        var stage=ArtimationInvocationOutputStageReader.Create(admission); scope.Db.ArtimationInvocationOutputStages.Add(stage);
        await quota.ReserveAsync(scope,new(stage.TargetOrganizationId,ArtifactStorageQuotaOwnerKinds.InvocationStage,stage.InvocationId,stage.Id,
            stage.UploadOperationId,null,stage.ExpectedBytes,admission.Output.Sha256Hex,stage.StorageBindingId,stage.StorageBindingFingerprint,stage.AdmissionFingerprint,stage.AdmittedAtUtc),ct);
        await scope.SaveAndCommitAsync(ct);
    }
    private static async Task WaitStorageGateAsync(Task operation,Task gate,CancellationToken ct)
    {
        var first=await Task.WhenAny(operation,gate).WaitAsync(TimeSpan.FromSeconds(15),ct);
        if(ReferenceEquals(first,operation)) { await operation; throw new InvalidOperationException("Storage operation finished before its required database gate."); }
        await gate;
    }
    private sealed class StorageQuotaSaveGate : SaveChangesInterceptor
    {
        internal TaskCompletionSource<bool> Entered { get; }=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; }=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,InterceptionResult<int> result,CancellationToken ct=default)
        {
            if(data.Context!.ChangeTracker.Entries<ArtifactStorageAdmissionReservation>().Any(v=>v.State==EntityState.Added))
            { Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15),ct); }
            return result;
        }
    }
    private sealed class StorageQuotaAfterSaveGate : SaveChangesInterceptor
    {
        private bool _admitted;
        internal TaskCompletionSource<bool> Entered { get; }=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; }=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,InterceptionResult<int> result,CancellationToken ct=default)
        { _admitted=data.Context!.ChangeTracker.Entries<ArtifactStorageAdmissionReservation>().Any(v=>v.State==EntityState.Added); return ValueTask.FromResult(result); }
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData data,int result,CancellationToken ct=default)
        {
            if(_admitted) { _admitted=false; Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15),ct); }
            return result;
        }
    }
    private sealed class StorageQuotaBudgetWaiter : DbCommandInterceptor
    {
        internal TaskCompletionSource<bool> Entered { get; }=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal int BackendPid { get; private set; }
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<int> result,CancellationToken ct=default)
        {
            // Initial INSERT ON CONFLICT can wait on the winner's uncommitted budget
            // before the second SELECT FOR UPDATE. Observe either genuine SQL wait.
            if(command.CommandText.Contains("INSERT INTO artifact_storage_admission_budgets",StringComparison.Ordinal))
            { BackendPid=((NpgsqlConnection)command.Connection!).ProcessID; Entered.TrySetResult(true); }
            return ValueTask.FromResult(result);
        }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,CommandEventData data,InterceptionResult<DbDataReader> result,CancellationToken ct=default)
        {
            if(command.CommandText.Contains("artifact_storage_admission_budgets",StringComparison.Ordinal)&&command.CommandText.Contains("FOR UPDATE",StringComparison.Ordinal))
            { BackendPid=((NpgsqlConnection)command.Connection!).ProcessID; Entered.TrySetResult(true); }
            return ValueTask.FromResult(result);
        }
    }
}