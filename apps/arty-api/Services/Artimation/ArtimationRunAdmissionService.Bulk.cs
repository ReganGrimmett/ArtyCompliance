using System.Data;
using System.Text.Json;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunAdmissionService
{
    internal async Task<ArtimationRunAdmissionResult> AdmitBulkAsync(TenantDbContext db, ArtimationRunBatch batch,
        ArtimationRunBatchItem item, ArtimationStoredActorAuthority authority, CancellationToken token)
    {
        if(db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null)
            throw new ArtimationRunAdmissionException(409,"artimation.run.unit_of_work_dirty","Batch admission requires an independently owned clean Target scope.");
        ArtimationRunAdmissionFences.RequireProvider(db);
        if(item.BatchId!=batch.Id || item.OwnerOrganizationId!=batch.OwnerOrganizationId || item.Fingerprint!=ArtimationRunBatchRules.Item(item))
            throw ArtimationRunBatchRules.Conflict();
        var target=item.TargetOrganizationId;
        try
        {
            await using var connection=await connectionAuthority.AcquireAsync(db,target,item.ConnectionId,item.ConnectionVersionId,null,token);
            await using var local=!connection.OwnsTenantTransaction && db.Database.IsRelational()
                ?await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token):null;
            if(!connection.OwnsTenantTransaction)
            {
                await ArtimationRunAdmissionFences.LockAsync<ArtimationConnection>(db,item.ConnectionId,token);
                await connectionAuthority.RequireAsync(db,target,item.ConnectionId,item.ConnectionVersionId,connection.State.Descriptor.Fingerprint,token);
            }
            await using var publication=await recipes.AcquireAsync(db,target,item.ArtifactDefinitionId,item.ArtifactDefinitionVersionId,connection,token);
            var artifact=publication.State.Artifact;var recipe=publication.State.Recipe;
            var plan=ArtimationWorkflowCompiler.ValidateCompiledPlan(recipe.ExecutablePlanJson!,recipe.ExecutablePlanFingerprint!,recipe.RunnerType,recipe.ServiceType);
            await using var authorizer=await authority.AcquireBatchChildAsync(batch,item,RequiresScript(plan),connection,publication,token);
            var actor=ArtimationRunAdmissionAuthority.Require(authorizer.Context,target,item.AssessmentId,RequiresScript(plan));
            await RequireAssessmentAsync(db,item.AssessmentId,artifact,recipe,token);
            var command=BulkCommand(item);
            var policy=ArtimationOrchestrationRules.NormalizePolicy(recipe.RunnerType,item.MaxAttempts,item.RetryBaseDelaySeconds,item.TimeoutSeconds);
            var jobCommand=new CreateArtimationJobCommand(Guid.Empty,command.IdempotencyKey,policy.MaxAttempts,policy.RetryBaseDelaySeconds,policy.TimeoutSeconds,actor);
            var runtime=ArtimationJobTenantService.ResolveRuntimeContext(plan,jobCommand);
            var manual=ComputeManualFingerprint(target,command,actor,artifact,recipe,connection.State.Descriptor,policy,runtime);
            var fingerprint=ArtimationRunBatchRules.ChildRequest(manual,batch.Id,item.Id,batch.Fingerprint,item.Fingerprint);
            var existing=await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target && x.IdempotencyKey==command.IdempotencyKey,token);
            if(existing is not null)
            {
                if(existing.OperationKind!="Bulk" || existing.RequestFingerprint!=fingerprint) throw ArtimationRunBatchRules.Conflict();
                var job=await RequireBulkHistoryAsync(db,batch,item,token)??throw ArtimationRunBatchRules.Conflict();
                await authorizer.RequireForCommitAsync(token);await CommitAsync(connection,local,token);
                return new(existing.Id,job,true);
            }
            if(await db.ArtimationJobs.AsNoTracking().AnyAsync(x=>x.TargetOrganizationId==target && x.IdempotencyKey==command.IdempotencyKey,token) ||
                await db.ArtimationRunBatchIntents.AsNoTracking().AnyAsync(x=>x.TargetOrganizationId==target && x.BatchId==batch.Id && x.BatchItemId==item.Id,token))
                throw ArtimationRunBatchRules.Conflict();
            var now=ArtimationRunScheduleRules.Microseconds(_scheduleClock.GetUtcNow().UtcDateTime);
            var run=await StagePreparedRunAsync(db,target,command,actor,command.IdempotencyKey,fingerprint,jobCommand,artifact,recipe,connection,
                new("Bulk",CreatedAtUtc:now,BatchId:batch.Id,BatchItemId:item.Id,BatchFingerprint:batch.Fingerprint,BatchItemFingerprint:item.Fingerprint),token);
            var intent=new ArtimationRunBatchIntent{TargetOrganizationId=target,BatchId=batch.Id,BatchItemId=item.Id,
                BatchFingerprint=batch.Fingerprint,BatchItemFingerprint=item.Fingerprint,AdmissionId=run.AdmissionId,JobId=run.Job.Id,
                ExecutionBindingId=run.Job.ExecutionBindingId,RequestFingerprint=fingerprint,CreatedAtUtc=now};
            intent.Fingerprint=BulkIntentFingerprint(intent);db.ArtimationRunBatchIntents.Add(intent);
            await db.SaveChangesAsync(token);await authorizer.RequireForCommitAsync(token);await CommitAsync(connection,local,token);
            return run;
        }
        catch { db.ChangeTracker.Clear();throw; }
    }
    private static AdmitManualArtimationRunCommand BulkCommand(ArtimationRunBatchItem item)=>new(item.ArtifactDefinitionId,
        item.ArtifactDefinitionVersionId,item.ConnectionId,item.ConnectionVersionId,item.AssessmentId,
        ArtimationRunBatchRules.ChildKey(item.BatchId,item.Id),item.MaxAttempts,item.RetryBaseDelaySeconds,item.TimeoutSeconds);
    internal static string BulkIntentFingerprint(ArtimationRunBatchIntent x)=>ArtimationFingerprint.ComputeObject(new{SchemaVersion=1,
        x.Id,x.TargetOrganizationId,x.BatchId,x.BatchItemId,x.BatchFingerprint,x.BatchItemFingerprint,x.AdmissionId,x.ExecutionBindingId,x.JobId,
        x.RequestFingerprint,x.CreatedAtUtc});
    private static async Task<string> VerifyHistoricalBulkReceiptAsync(TenantDbContext db,ArtimationRunAdmission receipt,string manual,CancellationToken token)
    {
        if(!receipt.BatchId.HasValue || !receipt.BatchItemId.HasValue || receipt.ParentJobId.HasValue || receipt.ScheduleId.HasValue ||
            receipt.ScheduleVersionId.HasValue || receipt.ScheduleFingerprint is not null || receipt.ScheduledForUtc.HasValue ||
            !ArtimationGovernanceRules.IsSha256(receipt.BatchFingerprint) || !ArtimationGovernanceRules.IsSha256(receipt.BatchItemFingerprint)) throw InvalidParent();
        var intent=await db.ArtimationRunBatchIntents.AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==receipt.TargetOrganizationId &&
            x.BatchId==receipt.BatchId && x.BatchItemId==receipt.BatchItemId,token)??throw InvalidParent();
        if(intent.Fingerprint!=BulkIntentFingerprint(intent) || intent.AdmissionId!=receipt.Id || intent.JobId!=receipt.JobId ||
            intent.ExecutionBindingId!=receipt.ExecutionBindingId || intent.RequestFingerprint!=receipt.RequestFingerprint ||
            intent.BatchFingerprint!=receipt.BatchFingerprint || intent.BatchItemFingerprint!=receipt.BatchItemFingerprint || intent.CreatedAtUtc!=receipt.CreatedAtUtc ||
            receipt.IdempotencyKey!=ArtimationRunBatchRules.ChildKey(intent.BatchId,intent.BatchItemId)) throw InvalidParent();
        var binding=await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==receipt.ExecutionBindingId && x.TargetOrganizationId==receipt.TargetOrganizationId,token)??throw InvalidParent();
        var audit=await db.ArtimationAuditEvents.AsNoTracking().SingleOrDefaultAsync(x=>x.EventType=="artimation.run.admitted" &&
            x.TargetOrganizationId==receipt.TargetOrganizationId && x.ExecutionBindingId==receipt.ExecutionBindingId,token)??throw InvalidParent();
        if(audit.OccurredAtUtc!=receipt.CreatedAtUtc || audit.UserId!=receipt.RequestedByUserId || audit.ActorOrganizationId!=receipt.ActorOrganizationId ||
            audit.AccessPath!=receipt.AccessPath || audit.Designation!=receipt.Designation || audit.AccessGrantId!=receipt.AccessGrantId ||
            audit.AssessmentId!=receipt.AssessmentId || audit.ArtimationDefinitionId!=receipt.ArtimationDefinitionId || audit.ArtimationVersionId!=receipt.ArtimationVersionId ||
            audit.ConnectionId!=receipt.ConnectionId || audit.ConnectionVersionId!=receipt.ConnectionVersionId ||
            !SameJson(audit.MetadataJson,JsonSerializer.Serialize(new{AdmissionId=receipt.Id,JobId=receipt.JobId,receipt.RequestSchemaVersion,receipt.RequestFingerprint,
                receipt.OperationKind,receipt.ParentJobId,receipt.BatchId,receipt.BatchItemId,receipt.BatchFingerprint,receipt.BatchItemFingerprint,
                Fingerprint=binding.RecipeFingerprint,binding.ExecutablePlanFingerprint},new JsonSerializerOptions(JsonSerializerDefaults.Web)))) throw InvalidParent();
        return ArtimationRunBatchRules.ChildRequest(manual,intent.BatchId,intent.BatchItemId,intent.BatchFingerprint,intent.BatchItemFingerprint);
    }
    // Exact historical proof is read-only and can acknowledge a commit after subsequent source/Actor retirement.
    internal static async Task<ArtimationJobState?> ReadCommittedBulkAsync(TenantDbContext db,ArtimationRunBatch batch,ArtimationRunBatchItem item,CancellationToken token)
    {
        if(db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null) throw ArtimationRunBatchRules.Conflict();
        return await RequireBulkHistoryAsync(db,batch,item,token);
    }
    private static async Task<ArtimationJobState?> RequireBulkHistoryAsync(TenantDbContext db,ArtimationRunBatch batch,ArtimationRunBatchItem item,CancellationToken token)
    {
        var target=item.TargetOrganizationId;var key=ArtimationRunBatchRules.ChildKey(batch.Id,item.Id);
        var receipt=await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target && x.IdempotencyKey==key,token);
        var intent=await db.ArtimationRunBatchIntents.AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target && x.BatchId==batch.Id && x.BatchItemId==item.Id,token);
        if(receipt is null && intent is null)
        {
            if(await db.ArtimationJobs.AsNoTracking().AnyAsync(x=>x.TargetOrganizationId==target && x.IdempotencyKey==key,token)) throw ArtimationRunBatchRules.Conflict();
            return null;
        }
        if(receipt is null || intent is null || receipt.OperationKind!="Bulk" || receipt.BatchId!=batch.Id || receipt.BatchItemId!=item.Id ||
            receipt.BatchFingerprint!=batch.Fingerprint || receipt.BatchItemFingerprint!=item.Fingerprint || receipt.RequestedByUserId!=batch.RequestedByUserId ||
            receipt.ActorOrganizationId!=batch.OwnerOrganizationId || receipt.AccessPath!=item.AccessPath || receipt.Designation!=item.Designation ||
            receipt.AccessGrantId!=item.AccessGrantId || receipt.AssessmentId!=item.AssessmentId || receipt.ArtifactDefinitionId!=item.ArtifactDefinitionId ||
            receipt.ArtifactDefinitionVersionId!=item.ArtifactDefinitionVersionId || receipt.ConnectionId!=item.ConnectionId || receipt.ConnectionVersionId!=item.ConnectionVersionId)
            throw ArtimationRunBatchRules.Conflict();
        var job=await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target && x.Id==receipt.JobId,token)??throw ArtimationRunBatchRules.Conflict();
        var binding=await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target && x.Id==receipt.ExecutionBindingId,token)??throw ArtimationRunBatchRules.Conflict();
        if(job.RunnerType!=binding.RunnerType || job.CloudEnvironment!=binding.CloudEnvironment || job.ExecutablePlanSchemaVersion!=binding.ExecutablePlanSchemaVersion ||
            job.ExecutablePlanFingerprint!=binding.ExecutablePlanFingerprint || job.WorkflowCompatibilityMode!=binding.WorkflowCompatibilityMode || !SameJson(job.ExecutablePlanJson,binding.ExecutablePlanJson))
            throw ArtimationRunBatchRules.Conflict();
        var plan=ArtimationWorkflowCompiler.ValidateCompiledPlan(binding.ExecutablePlanJson!,binding.ExecutablePlanFingerprint!,binding.RunnerType,binding.ServiceType);
        if(binding.ExecutablePlanSchemaVersion!=plan.PlanSchemaVersion) throw ArtimationRunBatchRules.Conflict();
        var policy=ArtimationOrchestrationRules.NormalizePolicy(binding.RunnerType,item.MaxAttempts,item.RetryBaseDelaySeconds,item.TimeoutSeconds);
        var actor=new ArtimationActorContext(batch.RequestedByUserId,batch.OwnerOrganizationId,target,item.AccessPath,item.Designation,item.AccessGrantId);
        var runtime=ArtimationJobTenantService.ResolveRuntimeContext(plan,new CreateArtimationJobCommand(Guid.Empty,key,policy.MaxAttempts,policy.RetryBaseDelaySeconds,policy.TimeoutSeconds,actor));
        if(job.RuntimeContextFingerprint!=runtime?.RuntimeContextFingerprint || job.ExecutionContractFingerprint!=runtime?.ExecutionContractFingerprint ||
            job.SchedulingContractVersion!=runtime?.SchedulingContractVersion || !SameJson(job.SchedulingLimitsJson,runtime?.SchedulingLimitsJson) ||
            !SameJson(job.InitialVariablesJson,runtime?.InitialVariablesJson)) throw ArtimationRunBatchRules.Conflict();
        await RequireHistoricalReceiptAsync(db,job,binding,policy,runtime,token);
        var audits=await db.ArtimationAuditEvents.AsNoTracking().Where(x=>x.TargetOrganizationId==target && x.ExecutionBindingId==binding.Id &&
            (x.EventType=="artimation.run.admitted" || x.EventType=="artimation.execution.authorized")).ToArrayAsync(token);
        if(audits.Length!=2 || audits.Any(x=>x.UserId!=actor.UserId || x.ActorOrganizationId!=actor.ActorOrganizationId || x.AccessPath!=actor.AccessPath ||
            x.Designation!=actor.Designation || x.AccessGrantId!=actor.AccessGrantId || x.AssessmentId!=binding.AssessmentId || x.ArtimationDefinitionId!=binding.ArtimationDefinitionId ||
            x.ArtimationVersionId!=binding.ArtimationVersionId || x.ConnectionId!=binding.ConnectionId || x.ConnectionVersionId!=binding.ConnectionVersionId)) throw ArtimationRunBatchRules.Conflict();
        var json=new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var runAudit=audits.SingleOrDefault(x=>x.EventType=="artimation.run.admitted")??throw ArtimationRunBatchRules.Conflict();
        if(runAudit.OccurredAtUtc!=receipt.CreatedAtUtc || !SameJson(runAudit.MetadataJson,JsonSerializer.Serialize(new{AdmissionId=receipt.Id,JobId=job.Id,
            receipt.RequestSchemaVersion,receipt.RequestFingerprint,receipt.OperationKind,receipt.ParentJobId,receipt.BatchId,receipt.BatchItemId,receipt.BatchFingerprint,receipt.BatchItemFingerprint,
            Fingerprint=binding.RecipeFingerprint,binding.ExecutablePlanFingerprint},json))) throw ArtimationRunBatchRules.Conflict();
        var bindingAudit=audits.SingleOrDefault(x=>x.EventType=="artimation.execution.authorized")??throw ArtimationRunBatchRules.Conflict();
        if(bindingAudit.OccurredAtUtc!=binding.AuthorizedAtUtc || !SameJson(bindingAudit.MetadataJson,JsonSerializer.Serialize(new{binding.ExecutionId,binding.CorrelationId,
            binding.ArtifactDefinitionId,binding.ArtifactDefinitionVersionId,binding.ArtifactDefinitionFingerprint,binding.ArtifactMappingFingerprint,binding.RecipeFingerprint,
            binding.ExecutablePlanSchemaVersion,binding.ExecutablePlanFingerprint,binding.WorkflowCompatibilityMode,binding.ConnectionFingerprint,binding.DestinationProfileFingerprint,
            binding.BindingFingerprint,binding.RunnerType,binding.ServiceType,binding.CloudEnvironment},json))) throw ArtimationRunBatchRules.Conflict();
        return ArtimationJobTenantService.State(job);
    }
}
