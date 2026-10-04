using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Tests.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactStorageQuotaAdmissionTests
{
    [Fact]
    public async Task Successful_upload_converts_one_exact_reservation_to_existing_quarantine_scan_and_version_pipeline()
    {
        await using var f = await ArtifactStorageQuotaFixture.CreateAsync();
        var uploaded = await f.StartAndRecordAsync();
        var result = await f.Service().CompleteAsync(new(f.Target,null,f.Artifact.Id,uploaded.UploadSessionId,uploaded.ConcurrencyToken,f.Actor));
        await using var read = f.Open();
        var reservation = Assert.Single(await read.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync());
        var settled = Assert.Single(await read.ArtifactStorageAdmissionSettlements.AsNoTracking().ToArrayAsync());
        var version = Assert.Single(await read.ArtifactVersions.AsNoTracking().ToArrayAsync());
        var file = Assert.Single(await read.ArtifactFiles.AsNoTracking().ToArrayAsync());
        Assert.Equal(ArtifactStorageQuotaReservationStates.Materialized,reservation.State);
        Assert.Equal(result.ArtifactVersionId,reservation.ArtifactVersionId); Assert.Equal(reservation.ArtifactVersionId,version.Id);
        Assert.Equal(version.StorageObjectKey,file.StorageObjectKey); Assert.Equal(version.FileSizeBytes,file.FileSizeBytes);
        Assert.Equal(ArtifactStorageStates.Quarantined,version.StorageState); Assert.Equal(ArtifactStorageStates.Quarantined,file.StorageState);
        Assert.Equal("Pending",(await read.ArtifactMalwareScans.AsNoTracking().SingleAsync()).Status);
        Assert.Equal(reservation.AdmissionFingerprint,settled.AdmissionFingerprint);
        Assert.Equal(ArtifactStorageQuotaRules.SettlementFingerprint(settled),settled.SettlementFingerprint);
        Assert.Equal(1,f.Storage.CompleteCalls); Assert.Equal(1,await read.ArtifactLifecycleEvents.CountAsync(value=>value.EventType=="artifact.upload.quarantined"));
        Assert.DoesNotContain("https://",System.Text.Json.JsonSerializer.Serialize(reservation),StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Exact_restart_replay_keeps_original_registration_after_current_storage_selection_changes()
    {
        await using var f = await ArtifactStorageQuotaFixture.CreateAsync(); var command=f.Command();
        var first=await f.Service().StartAsync(command); var before=await f.SnapshotAsync();
        var original=f.Storage.CurrentBinding; f.Storage.CurrentBinding=Guid.NewGuid(); f.Storage.Pins[f.Storage.CurrentBinding]=new string('c',64);
        await using var restart=f.Open(); var replay=await f.Service(restart).StartAsync(command);
        Assert.Equal(first,replay); Assert.Equal(before,await f.SnapshotAsync()); Assert.Equal(1,f.Storage.BeginCalls);
        Assert.All(f.Storage.UsedBindings,id=>Assert.Equal(original,id));
    }

    [Fact]
    public async Task Same_operation_for_distinct_artifacts_has_distinct_owner_resource_and_charge()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var secondArtifact=await f.AddArtifactAsync(); var operation=Guid.NewGuid();
        var first=await f.Service().StartAsync(f.Command(operation:operation));
        var second=await f.Service().StartAsync(f.Command(operation:operation,artifact:secondArtifact.Id));
        Assert.NotEqual(first.UploadSessionId,second.UploadSessionId); Assert.Equal(2,f.Storage.BeginCalls);
        await using var read=f.Open(); var rows=await read.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync();
        Assert.Equal(2,rows.Length); Assert.Equal(2,rows.Select(value=>value.OwnerResourceId).Distinct().Count());
        Assert.All(rows,row=>Assert.Equal(operation,row.OperationId)); Assert.Equal(20,rows.Sum(row=>row.ExpectedBytes));
    }

    [Theory]
    [InlineData("bytes")]
    [InlineData("file-name")]
    [InlineData("content-type")]
    [InlineData("hash")]
    [InlineData("batch")]
    public async Task Mismatched_operation_replay_changes_no_owner_charge_or_audit(string change)
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var original=f.Command();
        if(change=="content-type")original=original with {FileName="evidence.txt",ContentType="text/plain"};
        await f.Service().StartAsync(original);
        var changed=change switch
        {
            "bytes"=>original with { FileSizeBytes=20 }, "file-name"=>original with {FileName="another.pdf"},
            "content-type"=>original with {ContentType="application/octet-stream"}, "hash"=>original with {ExpectedSha256=new string('c',64)},
            _=>original with {BatchId=Guid.NewGuid()}
        };
        var before=await f.SnapshotAsync(); var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>f.Service().StartAsync(changed));
        Assert.Equal("artifact.upload.operation_reuse_conflict",denied.Code); Assert.Equal(before,await f.SnapshotAsync()); Assert.Equal(1,f.Storage.BeginCalls);
    }

    [Fact]
    public async Task Failed_begin_retains_charge_and_retry_recovers_same_generated_identity()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); f.Storage.FailBegin=true; var command=f.Command();
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>f.Service(limits:f.Limits with {SessionLifetime=TimeSpan.FromMilliseconds(10)}).StartAsync(command));
        Guid ownerId; string chargeSeal; DateTime expired;
        await using (var read=f.Open())
        {
            var failed=await read.ArtifactUploadSessions.AsNoTracking().SingleAsync();
            Assert.Equal(ArtifactUploadSessionStates.Failed,failed.Status); ownerId=failed.Id; expired=failed.ExpiresAtUtc;
            await Task.Delay(TimeSpan.FromMilliseconds(15));
            Assert.True(expired<=DateTime.UtcNow);
            var reservation=await read.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync();
            Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,reservation.State); chargeSeal=reservation.AdmissionFingerprint;
        }
        f.Storage.FailBegin=false; await using var restart=f.Open(); var recovered=await f.Service(restart).StartAsync(command);
        Assert.Equal(ownerId,recovered.UploadSessionId); Assert.Equal(ArtifactUploadSessionStates.Uploading,recovered.Status);
        Assert.Single(f.Storage.Sessions); Assert.Equal(2,f.Storage.BeginCalls);
        var finalOwner=await restart.ArtifactUploadSessions.AsNoTracking().SingleAsync();
        Assert.True(finalOwner.ExpiresAtUtc>expired); Assert.True(finalOwner.ExpiresAtUtc>DateTime.UtcNow);
        var unchangedCharge=Assert.Single(await restart.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync());
        Assert.Equal(chargeSeal,unchangedCharge.AdmissionFingerprint); Assert.Equal(10,unchangedCharge.ExpectedBytes);
    }

    [Fact]
    public async Task Uncertain_completion_is_durably_resumable_and_converts_charge_once()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var uploaded=await f.StartAndRecordAsync(); f.Storage.FailComplete=true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>f.Service().CompleteAsync(new(f.Target,null,f.Artifact.Id,
            uploaded.UploadSessionId,uploaded.ConcurrencyToken,f.Actor)));
        await using var restart=f.Open(); var current=await f.Service(restart).GetAsync(f.Target,null,f.Artifact.Id,uploaded.UploadSessionId);
        Assert.Equal(ArtifactUploadSessionStates.Completing,current.Status); Assert.Empty(await restart.ArtifactVersions.ToArrayAsync());
        Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,(await restart.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
        f.Storage.FailComplete=false;
        var command=new CompleteArtifactUploadCommand(f.Target,null,f.Artifact.Id,current.UploadSessionId,current.ConcurrencyToken,f.Actor);
        var finished=await f.Service(restart).CompleteAsync(command); var before=await f.SnapshotAsync();
        var replay=await f.Service(restart).CompleteAsync(command);
        Assert.Equal(finished,replay); Assert.Equal(before,await f.SnapshotAsync()); Assert.Equal(2,f.Storage.CompleteCalls);
        Assert.Single(await restart.ArtifactStorageAdmissionSettlements.AsNoTracking().ToArrayAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Provider_key_or_hash_disagreement_never_creates_artifact_or_releases_charge(bool wrongKey)
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var uploaded=await f.StartAndRecordAsync();
        f.Storage.WrongCompleteKey=wrongKey; f.Storage.WrongCompleteHash=!wrongKey;
        var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>f.Service().CompleteAsync(new(f.Target,null,f.Artifact.Id,
            uploaded.UploadSessionId,uploaded.ConcurrencyToken,f.Actor)));
        Assert.Equal("artifact.storage_quota.provenance.invalid",denied.Code);
        await using var read=f.Open(); Assert.Empty(await read.ArtifactVersions.ToArrayAsync()); Assert.Empty(await read.ArtifactFiles.ToArrayAsync());
        Assert.Empty(await read.ArtifactStorageAdmissionSettlements.ToArrayAsync());
        Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,(await read.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
        Assert.Equal(ArtifactUploadSessionStates.Completing,(await read.ArtifactUploadSessions.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Failed_cleanup_keeps_durable_abort_charge_until_exact_retry_proves_abort_and_delete()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var started=await f.Service().StartAsync(f.Command()); f.Storage.FailDelete=true;
        var command=new AbortArtifactUploadCommand(f.Target,null,f.Artifact.Id,started.UploadSessionId,started.ConcurrencyToken,f.Actor);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>f.Service().AbortAsync(command));
        await using var restart=f.Open(); var aborted=await f.Service(restart).GetAsync(f.Target,null,f.Artifact.Id,started.UploadSessionId);
        Assert.Equal(ArtifactUploadSessionStates.Aborted,aborted.Status);
        Assert.Equal(ArtifactStorageQuotaReservationStates.CleanupPending,(await restart.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
        Assert.Single(await restart.ArtifactStorageAdmissionSettlements.AsNoTracking().ToArrayAsync());
        f.Storage.FailDelete=false; await f.Service(restart).AbortAsync(command); var before=await f.SnapshotAsync();
        await f.Service(restart).AbortAsync(command); Assert.Equal(before,await f.SnapshotAsync());
        Assert.Equal(2,f.Storage.AbortCalls); Assert.Equal(2,f.Storage.DeleteCalls);
        var observations=await restart.ArtifactStorageAdmissionSettlements.AsNoTracking().OrderBy(value=>value.SequenceNumber).ToArrayAsync();
        Assert.Equal(new[]{"CleanupPending","Released"},observations.Select(value=>value.ToState));
        Assert.Equal(ArtifactStorageQuotaReservationStates.Released,(await restart.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
    }

    [Fact]
    public async Task Lost_inflight_begin_is_recovered_and_fenced_before_late_response_can_revive_upload()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync();
        var entered=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Storage.OnBegin=async()=> { if(f.Storage.BeginCalls==1){entered.TrySetResult(true);await release.Task.WaitAsync(TimeSpan.FromSeconds(10));} };
        var pending=f.Service().StartAsync(f.Command());
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10)); await using var outside=f.Open();
            var owner=await outside.ArtifactUploadSessions.AsNoTracking().SingleAsync();
            await f.Service(outside).AbortAsync(new(f.Target,null,f.Artifact.Id,owner.Id,owner.ConcurrencyToken,f.Actor));
            release.TrySetResult(true);
            await Assert.ThrowsAsync<ArtifactUploadConcurrencyException>(()=>pending);
        }
        finally {release.TrySetResult(true);if(!pending.IsCompleted)await pending;}
        await using var read=f.Open(); Assert.Equal(ArtifactUploadSessionStates.Aborted,(await read.ArtifactUploadSessions.AsNoTracking().SingleAsync()).Status);
        Assert.Equal(ArtifactStorageQuotaReservationStates.Released,(await read.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
        Assert.Single(f.Storage.Sessions); Assert.Equal(2,f.Storage.BeginCalls); Assert.Equal(1,f.Storage.AbortCalls); Assert.Equal(1,f.Storage.DeleteCalls);
        Assert.Empty(await read.ArtifactVersions.ToArrayAsync());
    }

    [Fact]
    public async Task Abort_fences_inflight_completion_without_false_artifact_or_double_settlement()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var uploaded=await f.StartAndRecordAsync();
        var entered=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); var release=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Storage.OnComplete=async()=> {entered.TrySetResult(true);await release.Task.WaitAsync(TimeSpan.FromSeconds(10));};
        var pending=f.Service().CompleteAsync(new(f.Target,null,f.Artifact.Id,uploaded.UploadSessionId,uploaded.ConcurrencyToken,f.Actor));
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10)); await using var outside=f.Open(); var owner=await outside.ArtifactUploadSessions.AsNoTracking().SingleAsync();
            await f.Service(outside).AbortAsync(new(f.Target,null,f.Artifact.Id,owner.Id,owner.ConcurrencyToken,f.Actor));
            release.TrySetResult(true); await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>pending);
        }
        finally{release.TrySetResult(true);if(!pending.IsCompleted)await pending;}
        await using var read=f.Open(); Assert.Empty(await read.ArtifactVersions.ToArrayAsync()); Assert.Empty(await read.ArtifactFiles.ToArrayAsync());
        Assert.Equal(ArtifactUploadSessionStates.Aborted,(await read.ArtifactUploadSessions.AsNoTracking().SingleAsync()).Status);
        Assert.Equal(2,await read.ArtifactStorageAdmissionSettlements.CountAsync());
    }

    [Fact]
    public async Task Declared_part_capability_must_use_actual_provider_expiry_within_original_deadline()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var started=await f.Service().StartAsync(f.Command()); var before=await f.SnapshotAsync();
        f.Storage.PartLifetime=TimeSpan.FromDays(2);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>f.Service().AuthorizePartAsync(new(f.Target,null,f.Artifact.Id,started.UploadSessionId,1,f.Actor)));
        Assert.Equal(before,await f.SnapshotAsync()); Assert.Equal(1,f.Storage.PartCalls);
    }

    [Fact]
    public async Task Disabled_original_storage_blocks_completion_after_remote_await_without_redirect_or_version()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var uploaded=await f.StartAndRecordAsync(); var original=f.Storage.CurrentBinding;
        f.Storage.OnComplete=()=>{f.Storage.Disabled.Add(original);return Task.CompletedTask;};
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>f.Service().CompleteAsync(new(f.Target,null,f.Artifact.Id,
            uploaded.UploadSessionId,uploaded.ConcurrencyToken,f.Actor)));
        Assert.All(f.Storage.UsedBindings,id=>Assert.Equal(original,id)); await using var read=f.Open();
        Assert.Empty(await read.ArtifactVersions.ToArrayAsync()); Assert.Equal("Reserved",(await read.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
    }

    [Fact]
    public async Task Caller_dirty_work_is_preserved_before_any_owned_scope_or_provider_call()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var artifact=await f.Db.Artifacts.SingleAsync(); artifact.Name="Pending caller change";
        await Assert.ThrowsAsync<ArtifactUploadConcurrencyException>(()=>f.Service().StartAsync(f.Command()));
        Assert.Equal(EntityState.Modified,f.Db.Entry(artifact).State); Assert.Equal("Pending caller change",artifact.Name);
        Assert.False(f.Scopes.Held(f.Db)); Assert.Equal(0,f.Storage.BeginCalls); await using var read=f.Open(); Assert.Empty(await read.ArtifactUploadSessions.ToArrayAsync());
    }

    [Fact]
    public async Task Raw_storage_constructor_cannot_bypass_quota_and_legacy_metadata_has_no_remote_continuation()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var legacy=await AddLegacyAsync(f,ArtifactUploadSessionStates.Uploading,10);
        var reader=new ArtifactUploadTenantService(f.Db,new DisabledArtifactObjectStorage(),f.Limits);
        Assert.Equal(legacy.Id,(await reader.GetAsync(f.Target,null,f.Artifact.Id,legacy.Id)).UploadSessionId);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>reader.StartAsync(f.Command()));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>f.Service().AuthorizePartAsync(new(f.Target,null,f.Artifact.Id,legacy.Id,1,f.Actor)));
        Assert.Equal(0,f.Storage.PartCalls); Assert.Null((await f.Db.ArtifactUploadSessions.AsNoTracking().SingleAsync()).StorageBindingId);
    }

    [Fact]
    public async Task Reduced_current_limits_do_not_invalidate_original_seal_or_prevent_verified_cleanup()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var started=await f.Service().StartAsync(f.Command(20));
        var row=await f.Db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync();
        var reduced=f.Limits with {MaxFileBytes=1,TenantQuotaBytes=1,MaxBatchBytes=1};
        Assert.Equal(20,f.Quota(reduced).RequireAdmission(row).ExpectedBytes);
        await f.Service(limits:reduced).AbortAsync(new(f.Target,null,f.Artifact.Id,started.UploadSessionId,started.ConcurrencyToken,f.Actor));
        await using var read=f.Open(); Assert.Equal("Released",(await read.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
        Assert.Equal(1,f.Storage.DeleteCalls);
    }

    [Theory]
    [InlineData("Failed")]
    [InlineData("Aborted")]
    [InlineData("Expired")]
    public async Task Unledgered_legacy_status_or_expiry_cannot_claim_provider_cleanup(string status)
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); await AddLegacyAsync(f,status,95);
        var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>f.Service().StartAsync(f.Command()));
        Assert.Equal("artifact.upload.tenant_quota_exceeded",denied.Code); Assert.Equal(0,f.Storage.BeginCalls);
        await using var read=f.Open(); Assert.Single(await read.ArtifactUploadSessions.ToArrayAsync()); Assert.Empty(await read.ArtifactStorageAdmissionReservations.ToArrayAsync());
    }

    [Theory]
    [InlineData(false,70,true)]
    [InlineData(false,71,false)]
    [InlineData(true,70,true)]
    [InlineData(true,71,false)]
    public async Task Canonical_multifile_is_charged_once_and_legacy_scalar_is_only_fallback(bool canonical,long requested,bool accepted)
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var version=new ArtifactVersion{ArtifactId=f.Artifact.Id,VersionNumber=1,FileName="prior.pdf",
            StorageObjectKey="prior-object",ContentType="application/pdf",FileSizeBytes=canonical?10:30,Sha256Hash=new string('a',64)};
        f.Db.ArtifactVersions.Add(version);
        if(canonical)
            f.Db.ArtifactFiles.AddRange(new ArtifactFile{ArtifactVersionId=version.Id,Ordinal=1,FileName="first.pdf",StorageObjectKey="prior-first",ContentType="application/pdf",FileSizeBytes=10,Sha256Hash=new string('a',64)},
                new ArtifactFile{ArtifactVersionId=version.Id,Ordinal=2,FileName="second.pdf",StorageObjectKey="prior-second",ContentType="application/pdf",FileSizeBytes=20,Sha256Hash=new string('a',64)});
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        if(accepted)Assert.Equal("Uploading",(await f.Service().StartAsync(f.Command(requested))).Status);
        else Assert.Equal("artifact.upload.tenant_quota_exceeded",(await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>f.Service().StartAsync(f.Command(requested)))).Code);
        Assert.Equal(accepted?1:0,f.Storage.BeginCalls);
    }

    [Fact]
    public async Task Sibling_reservations_staged_before_one_save_cannot_oversubscribe_budget()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var quota=f.Quota();
        await using(var scope=await f.Scopes.OpenOrdinaryAsync(f.Db,f.Target,CancellationToken.None))
        {
            await quota.AcquireBudgetAsync(scope,CancellationToken.None);
            await quota.ReserveAsync(scope,AddOwner(f,70),CancellationToken.None);
            var denied=await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>quota.ReserveAsync(scope,AddOwner(f,40),CancellationToken.None));
            Assert.Equal("artifact.upload.tenant_quota_exceeded",denied.Code);
        }
        await using var read=f.Open(); Assert.Empty(await read.ArtifactStorageAdmissionReservations.ToArrayAsync()); Assert.Empty(await read.ArtifactUploadSessions.ToArrayAsync());
        Assert.Equal(0,f.Storage.BeginCalls);
    }

    [Theory]
    [InlineData("key")]
    [InlineData("bytes")]
    [InlineData("hash")]
    [InlineData("parts")]
    [InlineData("actor")]
    [InlineData("storage")]
    [InlineData("created")]
    public async Task Initial_owner_must_match_whole_reservation_seal_before_first_save(string change)
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var quota=f.Quota();
        await using(var scope=await f.Scopes.OpenOrdinaryAsync(f.Db,f.Target,CancellationToken.None))
        {
            await quota.AcquireBudgetAsync(scope,CancellationToken.None); await quota.ReserveAsync(scope,AddOwner(f,10),CancellationToken.None);
            var owner=f.Db.ArtifactUploadSessions.Local.Single();
            switch(change){case "key":owner.StorageObjectKey="another-key";break;case "bytes":owner.ExpectedBytes=20;break;
                case "hash":owner.ExpectedSha256=new string('c',64);break;case "parts":owner.PartSizeBytes=5;owner.PartCount=2;break;
                case "actor":owner.ActorOrganizationId=Guid.NewGuid();break;case "storage":owner.StorageBindingId=Guid.NewGuid();break;
                case "created":owner.CreatedAtUtc=owner.CreatedAtUtc.AddMilliseconds(1);break;}
            await Assert.ThrowsAsync<InvalidOperationException>(()=>scope.SaveAndCommitAsync(CancellationToken.None));
        }
        await using var read=f.Open(); Assert.Empty(await read.ArtifactUploadSessions.ToArrayAsync()); Assert.Empty(await read.ArtifactStorageAdmissionReservations.ToArrayAsync());
    }

    [Fact]
    public async Task Sibling_batch_admissions_are_charged_before_same_save_as_well_as_tenant_quota()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var quota=f.Quota(); var batch=Guid.NewGuid();
        await using(var scope=await f.Scopes.OpenOrdinaryAsync(f.Db,f.Target,CancellationToken.None))
        {
            await quota.AcquireBudgetAsync(scope,CancellationToken.None); await quota.ReserveAsync(scope,AddOwner(f,40,batch),CancellationToken.None);
            Assert.Equal("artifact.upload.batch_quota_exceeded",(await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>
                quota.ReserveAsync(scope,AddOwner(f,30,batch),CancellationToken.None))).Code);
        }
        await using var read=f.Open(); Assert.Empty(await read.ArtifactUploadSessions.ToArrayAsync()); Assert.Empty(await read.ArtifactStorageAdmissionReservations.ToArrayAsync());
    }

    [Fact]
    public async Task Atomic_sibling_save_preserves_both_charges_and_next_request_cannot_exceed_combined_total()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var quota=f.Quota(); var checks=0;
        f.Scopes.FinalCheck=_=>{checks++;return Task.CompletedTask;};
        await using(var scope=await f.Scopes.OpenOrdinaryAsync(f.Db,f.Target,CancellationToken.None))
        {
            await quota.AcquireBudgetAsync(scope,CancellationToken.None);
            await quota.ReserveAsync(scope,AddOwner(f,70),CancellationToken.None); await quota.ReserveAsync(scope,AddOwner(f,20),CancellationToken.None);
            await scope.SaveAndCommitAsync(CancellationToken.None);
        }
        Assert.Equal(2,checks); // Mandatory checks surround Save, not only the pre-Save handoff.
        Assert.Equal("artifact.upload.tenant_quota_exceeded",(await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>f.Service().StartAsync(f.Command(11)))).Code);
        await using var read=f.Open(); Assert.Equal(90,(await read.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync()).Sum(value=>value.ExpectedBytes));
        Assert.Equal(2,await read.ArtifactUploadSessions.CountAsync()); Assert.Equal(0,f.Storage.BeginCalls);
    }

    [Fact]
    public async Task Handcrafted_public_object_observation_and_hash_cannot_settle_reserved_bytes()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var uploaded=await f.StartAndRecordAsync(); f.Storage.FailComplete=true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>f.Service().CompleteAsync(new(f.Target,null,f.Artifact.Id,
            uploaded.UploadSessionId,uploaded.ConcurrencyToken,f.Actor)));
        var before=await f.SnapshotAsync(); var quota=f.Quota();
        await using(var scope=await f.Scopes.OpenOrdinaryAsync(f.Db,f.Target,CancellationToken.None))
        {
            await quota.AcquireBudgetAsync(scope,CancellationToken.None);
            var owner=await f.Db.ArtifactUploadSessions.SingleAsync();
            var row=await f.Db.ArtifactStorageAdmissionReservations.SingleAsync(); var now=ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
            var fake=new ArtifactVersion{ArtifactId=f.Artifact.Id,VersionNumber=1,StorageState="Quarantined",FileName="evidence.pdf",ContentType="application/pdf",
                StorageObjectKey=owner.StorageObjectKey,FileSizeBytes=owner.ExpectedBytes,Sha256Hash=owner.ExpectedSha256};
            f.Db.ArtifactVersions.Add(fake); f.Db.ArtifactFiles.Add(new(){ArtifactVersionId=fake.Id,Ordinal=1,FileName=fake.FileName,ContentType=fake.ContentType,
                StorageObjectKey=fake.StorageObjectKey,FileSizeBytes=fake.FileSizeBytes,Sha256Hash=fake.Sha256Hash,StorageState=fake.StorageState});
            owner.Status="Quarantined";owner.ArtifactVersionId=fake.Id;owner.CompletedAtUtc=now;owner.ConcurrencyToken=Guid.NewGuid();
            row.State="Materialized";row.ArtifactVersionId=fake.Id;row.SettledAtUtc=now;row.ConcurrencyToken=Guid.NewGuid();
            var observation=new ArtifactStorageAdmissionSettlement{ReservationId=row.Id,TargetOrganizationId=f.Target,SequenceNumber=1,FromState="Reserved",ToState="Materialized",
                AdmissionFingerprint=row.AdmissionFingerprint,ObservationFingerprint=new string('f',64),ArtifactVersionId=fake.Id,OccurredAtUtc=now,ResultingConcurrencyToken=row.ConcurrencyToken};
            observation.SettlementFingerprint=ArtifactStorageQuotaRules.SettlementFingerprint(observation); f.Db.ArtifactStorageAdmissionSettlements.Add(observation);
            await Assert.ThrowsAsync<ArtifactUploadConcurrencyException>(()=>scope.SaveAndCommitAsync(CancellationToken.None));
        }
        Assert.Equal(before,await f.SnapshotAsync()); Assert.Equal(1,f.Storage.CompleteCalls);
    }

    [Fact]
    public async Task Initial_storage_pin_cannot_be_added_to_historical_unpinned_session()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var legacy=await AddLegacyAsync(f,"Failed",10); var before=await f.SnapshotAsync();
        await using(var scope=await f.Scopes.OpenOrdinaryAsync(f.Db,f.Target,CancellationToken.None))
        {
            await f.Quota().AcquireBudgetAsync(scope,CancellationToken.None); var row=await f.Db.ArtifactUploadSessions.SingleAsync(value=>value.Id==legacy.Id);
            row.StorageBindingId=f.Storage.CurrentBinding;row.StorageBindingFingerprint=f.Storage.Pins[f.Storage.CurrentBinding];
            await Assert.ThrowsAsync<InvalidOperationException>(()=>scope.SaveAndCommitAsync(CancellationToken.None));
        }
        Assert.Equal(before,await f.SnapshotAsync()); Assert.Equal(0,f.Storage.BeginCalls);
    }

    [Fact]
    public async Task Reservation_admission_cannot_be_rewritten_after_initial_owned_save()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); await f.Service().StartAsync(f.Command()); var before=await f.SnapshotAsync();
        await using(var scope=await f.Scopes.OpenOrdinaryAsync(f.Db,f.Target,CancellationToken.None))
        {
            await f.Quota().AcquireBudgetAsync(scope,CancellationToken.None); var row=await f.Db.ArtifactStorageAdmissionReservations.SingleAsync();
            row.OwnerResourceId=Guid.NewGuid();row.ConcurrencyToken=Guid.NewGuid();
            await Assert.ThrowsAsync<InvalidOperationException>(()=>scope.SaveAndCommitAsync(CancellationToken.None));
        }
        Assert.Equal(before,await f.SnapshotAsync());
        // The immutable reservation cannot outlive a deleted original pinned owner,
        // even on the test provider that does not enforce relational restrictive FKs.
        await using(var scope=await f.Scopes.OpenOrdinaryAsync(f.Db,f.Target,CancellationToken.None))
        {
            await f.Quota().AcquireBudgetAsync(scope,CancellationToken.None);
            f.Db.ArtifactUploadSessions.Remove(await f.Db.ArtifactUploadSessions.SingleAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(()=>scope.SaveAndCommitAsync(CancellationToken.None));
        }
        Assert.Equal(before,await f.SnapshotAsync());
    }

    [Fact]
    public async Task Current_storage_change_cannot_redirect_original_completion_or_delete()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var uploaded=await f.StartAndRecordAsync(); var original=f.Storage.CurrentBinding;
        f.Storage.CurrentBinding=Guid.NewGuid();f.Storage.Pins[f.Storage.CurrentBinding]=new string('c',64);
        await f.Service().CompleteAsync(new(f.Target,null,f.Artifact.Id,uploaded.UploadSessionId,uploaded.ConcurrencyToken,f.Actor));
        Assert.All(f.Storage.UsedBindings,id=>Assert.Equal(original,id));
        await using var read=f.Open(); var row=await read.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync();
        Assert.Equal(original,row.StorageBindingId); Assert.Equal(new string('b',64),row.StorageBindingFingerprint);
    }

    [Fact]
    public async Task Cancellation_after_durable_abort_never_releases_uncertain_provider_cleanup_charge()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync(); var started=await f.Service().StartAsync(f.Command()); using var cancellation=new CancellationTokenSource();
        f.Storage.OnDelete=()=>{cancellation.Cancel();return Task.CompletedTask;};
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>f.Service().AbortAsync(new(f.Target,null,f.Artifact.Id,
            started.UploadSessionId,started.ConcurrencyToken,f.Actor),cancellation.Token));
        await using var read=f.Open(); Assert.Equal("Aborted",(await read.ArtifactUploadSessions.AsNoTracking().SingleAsync()).Status);
        Assert.Equal("CleanupPending",(await read.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
        Assert.Single(await read.ArtifactStorageAdmissionSettlements.ToArrayAsync());
    }

    [Fact]
    public async Task Wrong_target_never_uses_storage_registration_or_adds_any_owner_history()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync();var before=await f.SnapshotAsync();
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>f.Service().StartAsync(f.Command() with {OrganizationId=Guid.NewGuid()}));
        Assert.Equal(before,await f.SnapshotAsync());Assert.Equal(0,f.Storage.BeginCalls);
    }

    [Fact]
    public async Task Aborted_owner_cannot_accept_late_part_receipt_or_resurrect_materialization()
    {
        await using var f=await ArtifactStorageQuotaFixture.CreateAsync();var started=await f.Service().StartAsync(f.Command());
        await f.Service().AbortAsync(new(f.Target,null,f.Artifact.Id,started.UploadSessionId,started.ConcurrencyToken,f.Actor));var before=await f.SnapshotAsync();
        Assert.Equal("artifact.upload.session_not_uploadable",(await Assert.ThrowsAsync<ArtifactUploadValidationException>(()=>
            f.Service().RecordPartAsync(new(f.Target,null,f.Artifact.Id,started.UploadSessionId,1,10,new string('a',64),"late-etag",f.Actor)))).Code);
        Assert.Equal(before,await f.SnapshotAsync());Assert.Equal(0,f.Storage.CompleteCalls);
    }
    [Fact]
    public async Task Genuine_original_workload_stage_cannot_borrow_an_ordinary_upload_quota_scope()
    {
        await using var execution=await ArtimationInvocationOutputStageFixture.CreateAsync();
        await using var ordinary=await ArtifactStorageQuotaFixture.CreateAsync();
        var original=ArtimationFingerprint.ComputeObject(new
        {
            Jobs=await execution.Db.ArtimationJobs.AsNoTracking().ToArrayAsync(),Attempts=await execution.Db.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(),
            Invocations=await execution.Db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(),Events=await execution.Db.ArtimationInvocationEvents.AsNoTracking().ToArrayAsync()
        });
        var quota=ordinary.Quota();
        await using(var scope=await ordinary.Scopes.OpenOrdinaryAsync(execution.Db,execution.Target,CancellationToken.None))
        {
            await quota.AcquireBudgetAsync(scope,CancellationToken.None);
            var stage=ArtimationInvocationOutputStageReader.Create(execution.Admission);execution.Db.ArtimationInvocationOutputStages.Add(stage);
            var request=new ArtifactStorageQuotaAdmission(execution.Target,ArtifactStorageQuotaOwnerKinds.InvocationStage,stage.InvocationId,stage.Id,stage.UploadOperationId,
                null,stage.ExpectedBytes,execution.Admission.Output.Sha256Hex,stage.StorageBindingId,stage.StorageBindingFingerprint,stage.AdmissionFingerprint,stage.AdmittedAtUtc);
            await Assert.ThrowsAsync<ArtifactUploadConcurrencyException>(()=>quota.ReserveAsync(scope,request,CancellationToken.None));
        }
        await using var read=execution.Open();Assert.Empty(await read.ArtimationInvocationOutputStages.ToArrayAsync());Assert.Empty(await read.ArtifactStorageAdmissionReservations.ToArrayAsync());
        Assert.Equal(original,ArtimationFingerprint.ComputeObject(new
        {
            Jobs=await read.ArtimationJobs.AsNoTracking().ToArrayAsync(),Attempts=await read.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(),
            Invocations=await read.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(),Events=await read.ArtimationInvocationEvents.AsNoTracking().ToArrayAsync()
        }));
        Assert.Equal(0,ordinary.Storage.BeginCalls); // Model storage IDs are never treated as live provider authority.
    }
    private static ArtifactStorageQuotaAdmission AddOwner(ArtifactStorageQuotaFixture f,long bytes,Guid? batch=null)
    {
        var now=ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
        var row=new ArtifactUploadSession{OrganizationId=f.Target,ArtifactId=f.Artifact.Id,OperationId=Guid.NewGuid(),BatchId=batch,OriginalFileName="evidence.pdf",
            NormalizedExtension=".pdf",ContentType="application/pdf",ExpectedBytes=bytes,ExpectedSha256=new string('a',64),PartSizeBytes=10,
            PartCount=checked((int)((bytes-1)/10+1)),StorageObjectKey="quarantine/"+Guid.NewGuid().ToString("N"),StorageBindingId=f.Storage.CurrentBinding,
            StorageBindingFingerprint=f.Storage.Pins[f.Storage.CurrentBinding],CreatedAtUtc=now,ExpiresAtUtc=now.AddMinutes(30),
            CreatedByUserId=f.Actor.UserId,ActorOrganizationId=f.Target,AccessPath="DirectMember"};
        f.Db.ArtifactUploadSessions.Add(row);
        return new(f.Target,ArtifactStorageQuotaOwnerKinds.OrdinaryUpload,row.ArtifactId,row.Id,row.OperationId,batch,bytes,row.ExpectedSha256,
            row.StorageBindingId.Value,row.StorageBindingFingerprint!,ArtifactStorageQuotaRules.OrdinaryOwnerFingerprint(row),now);
    }
    private static async Task<ArtifactUploadSession> AddLegacyAsync(ArtifactStorageQuotaFixture f,string status,long bytes)
    {
        var row=new ArtifactUploadSession{OrganizationId=f.Target,ArtifactId=f.Artifact.Id,OperationId=Guid.NewGuid(),Status=status,OriginalFileName="legacy.pdf",
            NormalizedExtension=".pdf",ContentType="application/pdf",ExpectedBytes=bytes,ExpectedSha256=new string('a',64),PartSizeBytes=10,
            PartCount=checked((int)((bytes-1)/10+1)),StorageObjectKey="legacy-quarantine/"+Guid.NewGuid().ToString("N"),ProviderSessionId="legacy-provider",
            ExpiresAtUtc=DateTime.UtcNow.AddMinutes(-1),CreatedByUserId=f.Actor.UserId,ActorOrganizationId=f.Target,AccessPath="DirectMember"};
        f.Db.ArtifactUploadSessions.Add(row); await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear(); return row;
    }
}