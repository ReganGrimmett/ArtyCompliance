using System.Data;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services.Artimation;

public sealed class ArtimationRunBatchService(IArtimationConnectionControlPlaneScopeFactory controlPlanes,
    IArtimationConnectionRuntimeTenantScopeFactory tenants, ArtimationStoredActorAuthority authority,
    ArtimationRunAdmissionService admission, TimeProvider clock)
{
    public async Task<ArtimationRunBatchState> CreateAsync(Guid owner,CreateArtimationRunBatchCommand command,
        ActiveSecurityContext current,CancellationToken token=default)
    {
        ArtimationRunBatchRules.RequireOwner(current,owner);var key=ArtimationRunBatchRules.RequireRequest(command);
        var request=ArtimationRunBatchRules.Request(owner,current.UserId,command.Items);
        for(var attempt=0;attempt<2;attempt++)
        {
            try
            {
                await using var held=await authority.AcquireBatchOwnerAsync(owner,current.UserId,token);var db=held.Db;
                var existing=await db.ArtimationRunBatches.AsNoTracking().SingleOrDefaultAsync(x=>x.OwnerOrganizationId==owner && x.Key==key,token);
                if(existing is not null)
                {
                    if(existing.RequestedByUserId!=current.UserId || existing.RequestFingerprint!=request) throw ArtimationRunBatchRules.Conflict();
                    var prior=await ReadItemsAsync(db,existing,token);await held.RequireForCommitAsync(token);return State(existing,prior);
                }
                var batch=new ArtimationRunBatch{OwnerOrganizationId=owner,RequestedByUserId=current.UserId,Key=key,RequestFingerprint=request,
                    ItemCount=command.Items.Count,CreatedAtUtc=ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime)};
                var items=new List<ArtimationRunBatchItem>();
                for(var i=0;i<command.Items.Count;i++)
                {
                    var selected=command.Items[i];var actor=await authority.SelectBatchChildAsync(db,owner,current.UserId,selected,token);
                    var item=new ArtimationRunBatchItem{BatchId=batch.Id,OwnerOrganizationId=owner,Ordinal=i,TargetOrganizationId=selected.TargetOrganizationId,
                        ArtifactDefinitionId=selected.ArtifactDefinitionId,ArtifactDefinitionVersionId=selected.ArtifactDefinitionVersionId,
                        ConnectionId=selected.ConnectionId,ConnectionVersionId=selected.ConnectionVersionId,AssessmentId=selected.AssessmentId,
                        MaxAttempts=selected.MaxAttempts,RetryBaseDelaySeconds=selected.RetryBaseDelaySeconds,TimeoutSeconds=selected.TimeoutSeconds,
                        AccessPath=actor.AccessPath,Designation=actor.Designation,AccessGrantId=actor.GrantId,AuthorizerAssessmentId=actor.AssessmentId};
                    item.Fingerprint=ArtimationRunBatchRules.Item(item);items.Add(item);
                }
                batch.Fingerprint=ArtimationRunBatchRules.Manifest(batch,items);ArtimationRunBatchRules.RequireSeal(batch,items);
                db.Add(batch);db.AddRange(items);db.SecurityAuditEvents.Add(Audit(batch,"Created"));
                await db.SaveChangesAsync(token);await held.RequireForCommitAsync(token);await held.CommitAsync(token);
                return State(batch,items);
            }
            catch(DbUpdateException exception) when(attempt==0 && exception.InnerException is PostgresException{SqlState:PostgresErrorCodes.UniqueViolation,
                ConstraintName:"IX_artimation_run_batches_OwnerOrganizationId_Key"}) { }
        }
        throw ArtimationRunBatchRules.Conflict();
    }
    public async Task<ArtimationRunBatchState> GetAsync(Guid owner,Guid batchId,ActiveSecurityContext current,CancellationToken token=default)
    {
        ArtimationRunBatchRules.RequireOwner(current,owner);
        await using var held=await authority.AcquireBatchOwnerAsync(owner,current.UserId,token);
        var batch=await RequireBatchAsync(held.Db,owner,batchId,current.UserId,token);var items=await ReadItemsAsync(held.Db,batch,token);
        await held.RequireForCommitAsync(token);return State(batch,items);
    }
    public async Task<ArtimationRunBatchState> CancelAsync(Guid owner,Guid batchId,Guid expectedToken,ActiveSecurityContext current,CancellationToken token=default)
    {
        ArtimationRunBatchRules.RequireOwner(current,owner);
        await using var held=await authority.AcquireBatchOwnerAsync(owner,current.UserId,token);var db=held.Db;
        // This writer serializes against every child admission's SHARE on the exact root.
        if(db.Database.IsRelational()) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_run_batches WHERE \"Id\"={batchId} FOR UPDATE",token);
        var batch=await RequireBatchAsync(db,owner,batchId,current.UserId,token);var items=await ReadItemsAsync(db,batch,token);
        if(batch.CancelledAtUtc.HasValue)return State(batch,items);
        if(expectedToken==Guid.Empty || batch.ConcurrencyToken!=expectedToken)throw new ArtimationRunAdmissionException(409,"artimation.batch.concurrency_conflict","The batch changed concurrently.");
        db.ArtimationRunBatches.Attach(batch);batch.CancelledAtUtc=ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime);batch.ConcurrencyToken=Guid.NewGuid();
        db.SecurityAuditEvents.Add(Audit(batch,"Cancelled"));await db.SaveChangesAsync(token);await held.RequireForCommitAsync(token);await held.CommitAsync(token);
        // Cancellation stops future admission. Already committed jobs retain their independent Target cancellation authority.
        return State(batch,items);
    }
    internal async Task<int> SweepAsync(ArtimationRunScheduleWorkerOptions options,CancellationToken sweepToken)
    {
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(sweepToken);deadline.CancelAfter(TimeSpan.FromSeconds(options.SweepTimeoutSeconds));
        var token=deadline.Token;IReadOnlyList<(ArtimationRunBatch Batch,ArtimationRunBatchItem Item)> page;
        await using(var control=await controlPlanes.OpenAsync(token))
        {
            var db=control.Db;ArtimationRunAdmissionFences.RequireProvider(db);
            await using var transaction=db.Database.IsRelational()?await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token):null;
            var now=ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime);
            var count=Math.Min(16,options.TargetsPerSweep);
            // Rotating attempt time advances before opening any tenant. Unavailable tenants cannot pin a prefix.
            var pending=db.Database.IsRelational()?db.ArtimationRunBatchItems.FromSqlInterpolated($"SELECT * FROM artimation_run_batch_items WHERE \"Outcome\" <> 'Queued' AND (\"NextAttemptAtUtc\" IS NULL OR \"NextAttemptAtUtc\" <= {now}) ORDER BY \"LastAttemptAtUtc\" NULLS FIRST, \"Id\" LIMIT {count} FOR UPDATE SKIP LOCKED"):
                db.ArtimationRunBatchItems.Where(x=>x.Outcome!="Queued" && (!x.NextAttemptAtUtc.HasValue || x.NextAttemptAtUtc<=now)).OrderBy(x=>x.LastAttemptAtUtc).ThenBy(x=>x.Id).Take(count);
            var items=await pending.ToArrayAsync(token);var list=new List<(ArtimationRunBatch,ArtimationRunBatchItem)>();
            foreach(var item in items)
            {
                var batch=await db.ArtimationRunBatches.AsNoTracking().SingleAsync(x=>x.Id==item.BatchId,token);
                item.LastAttemptAtUtc=now;item.NextAttemptAtUtc=now.AddSeconds(options.CandidateClaimSeconds);item.ConcurrencyToken=Guid.NewGuid();list.Add((batch,item));
            }
            await db.SaveChangesAsync(token);if(transaction is not null)await transaction.CommitAsync(token);page=list;
        }
        foreach(var candidate in page)
        {
            token.ThrowIfCancellationRequested();await ProcessAsync(candidate.Batch,candidate.Item,options,token);
        }
        return page.Count;
    }
    internal async Task ProcessAsync(ArtimationRunBatch batch,ArtimationRunBatchItem item,ArtimationRunScheduleWorkerOptions options,CancellationToken sweepToken)
    {
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(sweepToken);deadline.CancelAfter(TimeSpan.FromSeconds(options.CandidateTimeoutSeconds));
        ArtimationJobState? proof=null;Exception? failure=null;
        // A damaged manifest cannot monopolize the claimed page or become execution authority.
        try
        {
            await using var control=await controlPlanes.OpenAsync(deadline.Token);
            var current=await control.Db.ArtimationRunBatches.AsNoTracking().SingleAsync(x=>x.Id==batch.Id,deadline.Token);
            var items=await ReadItemsAsync(control.Db,current,deadline.Token);
            if(current.Fingerprint!=batch.Fingerprint || !items.Any(x=>x.Id==item.Id && x.Fingerprint==item.Fingerprint))throw ArtimationRunBatchRules.Conflict();
            batch=current;
        }
        catch(OperationCanceledException)when(sweepToken.IsCancellationRequested){throw;}
        catch(Exception){await ObserveAsync(item,"Uncertain","ManifestUnavailable",null,sweepToken);return;}
        try
        {
            await using(var target=await tenants.OpenAsync(item.TargetOrganizationId,deadline.Token))
                proof=await ArtimationRunAdmissionService.ReadCommittedBulkAsync(target.Db,batch,item,deadline.Token);
            if(proof is null && !batch.CancelledAtUtc.HasValue)
            {
                await using var target=await tenants.OpenAsync(item.TargetOrganizationId,deadline.Token);
                await admission.AdmitBulkAsync(target.Db,batch,item,authority,deadline.Token);
            }
        }
        catch(OperationCanceledException)when(sweepToken.IsCancellationRequested){throw;}
        catch(Exception exception){failure=exception;}
        // Commit or scope disposal may have succeeded before a lost response. Always obtain a fresh exact historical proof.
        if(proof is null)
        {
            try
            {
                using var acknowledge=CancellationTokenSource.CreateLinkedTokenSource(sweepToken);acknowledge.CancelAfter(TimeSpan.FromSeconds(options.CandidateTimeoutSeconds));
                await using var target=await tenants.OpenAsync(item.TargetOrganizationId,acknowledge.Token);
                proof=await ArtimationRunAdmissionService.ReadCommittedBulkAsync(target.Db,batch,item,acknowledge.Token);
            }
            catch(OperationCanceledException)when(sweepToken.IsCancellationRequested){throw;}
            catch(Exception){await ObserveAsync(item,"Uncertain","HistoryUnavailable",null,sweepToken);return;}
        }
        if(proof is not null){await ObserveAsync(item,"Queued","None",proof,sweepToken);return;}
        var denied=failure is UnauthorizedAccessException or ArtimationStoredActorAuthorityException;
        var code=batch.CancelledAtUtc.HasValue?"BatchCancelled":denied?"AuthorityDenied":failure is ArtimationRunAdmissionException?"AdmissionDenied":"TenantUnavailable";
        await ObserveAsync(item,"Blocked",code,null,sweepToken);
    }
    private async Task ObserveAsync(ArtimationRunBatchItem candidate,string outcome,string diagnostic,ArtimationJobState? proof,CancellationToken token)
    {
        await using var control=await controlPlanes.OpenAsync(token);var db=control.Db;
        var item=await db.ArtimationRunBatchItems.SingleOrDefaultAsync(x=>x.Id==candidate.Id,token)??throw ArtimationRunBatchRules.Conflict();
        // A stale observation cannot clobber a newer claim, immutable intent, or verified outcome.
        if(item.ConcurrencyToken!=candidate.ConcurrencyToken || item.Outcome=="Queued")return;
        if(item.Fingerprint!=candidate.Fingerprint)throw ArtimationRunBatchRules.Conflict();
        item.Outcome=outcome;item.DiagnosticCode=diagnostic;item.NextAttemptAtUtc=proof is null?
            ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime).AddMinutes(5):null;
        if(proof is not null)
        {
            await using var target=await tenants.OpenAsync(item.TargetOrganizationId,token);
            var receipt=await target.Db.ArtimationRunAdmissions.AsNoTracking().SingleAsync(x=>x.TargetOrganizationId==item.TargetOrganizationId && x.JobId==proof.Id,token);
            item.AdmissionId=receipt.Id;item.JobId=proof.Id;item.ExecutionBindingId=proof.ExecutionBindingId;
        }
        item.ConcurrencyToken=Guid.NewGuid();await db.SaveChangesAsync(token);
    }
    private static async Task<ArtimationRunBatch> RequireBatchAsync(ArtyDbContext db,Guid owner,Guid id,Guid user,CancellationToken token)=>
        await db.ArtimationRunBatches.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id && x.OwnerOrganizationId==owner && x.RequestedByUserId==user,token)
            ??throw new ArtimationRunAdmissionException(404,"artimation.batch.not_found","The batch was not found in the authorized owner scope.");
    private static async Task<ArtimationRunBatchItem[]> ReadItemsAsync(ArtyDbContext db,ArtimationRunBatch batch,CancellationToken token)
    {
        var items=await db.ArtimationRunBatchItems.AsNoTracking().Where(x=>x.BatchId==batch.Id).OrderBy(x=>x.Ordinal).Take(101).ToArrayAsync(token);
        ArtimationRunBatchRules.RequireSeal(batch,items);return items;
    }
    private static ArtimationRunBatchState State(ArtimationRunBatch batch,IEnumerable<ArtimationRunBatchItem> items)=>new(batch.Id,batch.OwnerOrganizationId,
        batch.Key,batch.CancelledAtUtc.HasValue,batch.ConcurrencyToken,items.OrderBy(x=>x.Ordinal).Select(x=>new ArtimationRunBatchItemState(x.Id,x.Ordinal,
            x.TargetOrganizationId,x.Outcome,x.DiagnosticCode,x.AdmissionId,x.JobId,x.NextAttemptAtUtc)).ToArray());
    private static SecurityAuditEvent Audit(ArtimationRunBatch batch,string operation)=>new(){EventType="artimation.batch."+operation.ToLowerInvariant(),
        Outcome="Allowed",UserId=batch.RequestedByUserId.ToString("D"),ActorOrganizationId=batch.OwnerOrganizationId,TargetOrganizationId=batch.OwnerOrganizationId,
        AccessPath="DirectMember",Permission=ArtyPermissions.Artimation.Collection.BulkCollect,OccurredAtUtc=batch.CancelledAtUtc??batch.CreatedAtUtc,
        Reason=$"BatchId={batch.Id};Fingerprint={batch.Fingerprint}"};
}
