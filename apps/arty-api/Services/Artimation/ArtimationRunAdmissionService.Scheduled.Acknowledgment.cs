using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunAdmissionService
{
    // Acknowledgment is metadata-only historical reconstruction. No current grant, publication acquisition,
    // private Script read, credential resolution, staging, SaveChanges or cursor update occurs here.
    internal async Task<ArtimationScheduledOccurrenceAcknowledgment?> ReadCommittedScheduledOccurrenceAsync(
        TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken token)
    {
        if (candidate.TargetOrganizationId != target) throw ScheduledConflict();
        return await ReadCommittedScheduledOccurrenceAsync(db, target, candidate.ScheduleId, candidate.ScheduleVersionId,
            candidate.ScheduleFingerprint, candidate.EvaluationFromUtc, token);
    }
    internal static async Task<ArtimationScheduledOccurrenceAcknowledgment?> ReadCommittedScheduledOccurrenceAsync(
        TenantDbContext db, Guid target, Guid scheduleId, Guid versionId, string fingerprint, DateTime evaluationFromUtc, CancellationToken token)
    {
        if(target==Guid.Empty||scheduleId==Guid.Empty||versionId==Guid.Empty||db.ChangeTracker.HasChanges()||
            db.Database.CurrentTransaction is not null||System.Transactions.Transaction.Current is not null)throw ScheduledConflict();
        var root=await db.ArtimationRunSchedules.AsNoTracking().SingleOrDefaultAsync(value=>value.Id==scheduleId&&value.TargetOrganizationId==target,token)??throw ScheduledConflict();
        var version=await ArtimationRunScheduleService.RequireHistoricalOccurrenceVersionAsync(db,root,versionId,fingerprint,token);
        var occurrence=await db.ArtimationRunScheduleOccurrences.AsNoTracking().SingleOrDefaultAsync(value=>value.TargetOrganizationId==target&&
            value.ScheduleVersionId==version.Id&&value.EvaluationFromUtc==evaluationFromUtc,token);
        if(occurrence is null)return null;
        RequireOccurrenceSeal(occurrence,version);
        if(occurrence.Outcome=="Queued")
        {
            var receipt=await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(value=>value.Id==occurrence.RunAdmissionId&&value.TargetOrganizationId==target,token)??throw ScheduledConflict();
            var binding=await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(value=>value.Id==occurrence.ExecutionBindingId&&value.TargetOrganizationId==target,token)??throw ScheduledConflict();
            var job=await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(value=>value.Id==occurrence.JobId&&value.TargetOrganizationId==target,token)??throw ScheduledConflict();
            var actor=new ArtimationActorContext(version.RequestedByUserId,version.ActorOrganizationId,target,version.AccessPath,version.Designation,version.AccessGrantId);
            var command=ScheduledCommand(version,occurrence.ScheduledForUtc);
            var policy=ArtimationOrchestrationRules.NormalizePolicy(version.RunnerType,version.MaxAttempts,version.RetryBaseDelaySeconds,version.TimeoutSeconds);
            if(receipt.RequestSchemaVersion!=1||receipt.OperationKind!="Scheduled"||receipt.ParentJobId.HasValue||receipt.ScheduleId!=root.Id||
                receipt.ScheduleVersionId!=version.Id||receipt.ScheduleFingerprint!=version.Fingerprint||receipt.ScheduledForUtc!=occurrence.ScheduledForUtc||
                receipt.IdempotencyKey!=command.IdempotencyKey||receipt.JobId!=job.Id||receipt.ExecutionBindingId!=binding.Id||
                receipt.CreatedAtUtc!=occurrence.CreatedAtUtc||receipt.RequestedByUserId!=version.RequestedByUserId||receipt.ActorOrganizationId!=version.ActorOrganizationId||
                receipt.AccessPath!=version.AccessPath||receipt.Designation!=version.Designation||receipt.AccessGrantId!=version.AccessGrantId||
                receipt.AssessmentId!=version.AssessmentId||receipt.ArtifactDefinitionId!=version.ArtifactDefinitionId||receipt.ArtifactDefinitionVersionId!=version.ArtifactDefinitionVersionId||
                receipt.ArtimationDefinitionId!=version.ArtimationDefinitionId||receipt.ArtimationVersionId!=version.ArtimationVersionId||receipt.RecipeSourceType!=version.RecipeSourceType||
                receipt.RecipeOwnerOrganizationId!=version.RecipeOwnerOrganizationId||receipt.ConnectionId!=version.ConnectionId||receipt.ConnectionVersionId!=version.ConnectionVersionId||
                binding.BindingFingerprint!=ArtimationExecutionBindingFingerprint.Compute(binding)||binding.RequestedByUserId!=version.RequestedByUserId||
                binding.ActorOrganizationId!=version.ActorOrganizationId||binding.AccessPath!=version.AccessPath||binding.Designation!=version.Designation||binding.AccessGrantId!=version.AccessGrantId||
                binding.AssessmentId!=version.AssessmentId||binding.ArtifactDefinitionId!=version.ArtifactDefinitionId||binding.ArtifactDefinitionVersionId!=version.ArtifactDefinitionVersionId||
                binding.ArtifactDefinitionFingerprint!=version.ArtifactFingerprint||binding.ArtimationDefinitionId!=version.ArtimationDefinitionId||binding.ArtimationVersionId!=version.ArtimationVersionId||
                binding.RecipeSourceType!=version.RecipeSourceType||binding.RecipeOwnerOrganizationId!=version.RecipeOwnerOrganizationId||binding.RecipeFingerprint!=version.RecipeFingerprint||
                binding.ConnectionId!=version.ConnectionId||binding.ConnectionVersionId!=version.ConnectionVersionId||binding.ConnectionFingerprint!=version.ConnectionFingerprint||
                binding.RunnerType!=version.RunnerType||binding.ServiceType!=version.ServiceType||binding.ExecutablePlanFingerprint!=version.ExecutablePlanFingerprint||
                job.ExecutionBindingId!=binding.Id||job.ExecutionId!=binding.ExecutionId||job.CorrelationId!=binding.CorrelationId||job.BindingFingerprint!=binding.BindingFingerprint||
                job.AssessmentId!=version.AssessmentId||job.IdempotencyKey!=command.IdempotencyKey||job.MaxAttempts!=policy.MaxAttempts||job.RetryBaseDelaySeconds!=policy.RetryBaseDelaySeconds||
                job.TimeoutSeconds!=policy.TimeoutSeconds||job.RunnerType!=binding.RunnerType||job.CloudEnvironment!=binding.CloudEnvironment||
                job.ExecutablePlanSchemaVersion!=binding.ExecutablePlanSchemaVersion||job.ExecutablePlanFingerprint!=binding.ExecutablePlanFingerprint||
                job.WorkflowCompatibilityMode!=binding.WorkflowCompatibilityMode||!SameJson(job.ExecutablePlanJson,binding.ExecutablePlanJson))throw ScheduledConflict();
            var plan=ArtimationWorkflowCompiler.ValidateCompiledPlan(binding.ExecutablePlanJson!,binding.ExecutablePlanFingerprint!,binding.RunnerType,binding.ServiceType);
            if(binding.ExecutablePlanSchemaVersion!=plan.PlanSchemaVersion)throw ScheduledConflict();
            var runtime=ArtimationJobTenantService.ResolveRuntimeContext(plan,new CreateArtimationJobCommand(Guid.Empty,command.IdempotencyKey,
                policy.MaxAttempts,policy.RetryBaseDelaySeconds,policy.TimeoutSeconds,actor){InitialVariablesJson=command.InitialVariablesJson,SchedulingLimits=command.SchedulingLimits});
            if(runtime?.RuntimeContextFingerprint!=version.RuntimeContextFingerprint||job.RuntimeContextFingerprint!=runtime?.RuntimeContextFingerprint||
                job.ExecutionContractFingerprint!=runtime?.ExecutionContractFingerprint||job.SchedulingContractVersion!=runtime?.SchedulingContractVersion||
                !SameJson(job.SchedulingLimitsJson,runtime?.SchedulingLimitsJson)||!SameJson(job.InitialVariablesJson,runtime?.InitialVariablesJson))throw ScheduledConflict();
            var manual=ArtimationRunAdmissionFingerprint.Manual(target,actor,command,version.ArtifactDefinitionId,version.ArtifactDefinitionVersionId,
                version.ArtifactFingerprint,version.ArtimationDefinitionId,version.ArtimationVersionId,version.RecipeSourceType,version.RecipeOwnerOrganizationId,
                version.RecipeFingerprint,version.ExecutablePlanFingerprint,version.ConnectionFingerprint,policy.MaxAttempts,policy.RetryBaseDelaySeconds,policy.TimeoutSeconds,runtime?.RuntimeContextFingerprint);
            if(receipt.RequestFingerprint!=ArtimationRunScheduleOccurrenceFingerprint.Request(manual,root.Id,version.Id,version.Fingerprint,occurrence.ScheduledForUtc))throw ScheduledConflict();
            var audits=await db.ArtimationAuditEvents.AsNoTracking().Where(value=>value.TargetOrganizationId==target&&value.ExecutionBindingId==binding.Id&&
                (value.EventType=="artimation.run.admitted"||value.EventType=="artimation.execution.authorized")).ToArrayAsync(token);
            if(audits.Length!=2||audits.Count(value=>value.EventType=="artimation.run.admitted")!=1||audits.Any(value=>value.UserId!=version.RequestedByUserId||
                value.ActorOrganizationId!=version.ActorOrganizationId||value.AccessPath!=version.AccessPath||value.Designation!=version.Designation||value.AccessGrantId!=version.AccessGrantId||
                value.AssessmentId!=version.AssessmentId||value.ArtimationDefinitionId!=version.ArtimationDefinitionId||value.ArtimationVersionId!=version.ArtimationVersionId||
                value.ConnectionId!=version.ConnectionId||value.ConnectionVersionId!=version.ConnectionVersionId))throw ScheduledConflict();
            var json=new JsonSerializerOptions(JsonSerializerDefaults.Web);
            var runAudit=audits.Single(value=>value.EventType=="artimation.run.admitted");
            if(runAudit.OccurredAtUtc!=receipt.CreatedAtUtc||!SameJson(runAudit.MetadataJson,JsonSerializer.Serialize(new
            {AdmissionId=receipt.Id,JobId=job.Id,receipt.RequestSchemaVersion,receipt.RequestFingerprint,receipt.OperationKind,receipt.ParentJobId,
                receipt.ScheduleId,receipt.ScheduleVersionId,receipt.ScheduleFingerprint,receipt.ScheduledForUtc,
                Fingerprint=version.RecipeFingerprint,ExecutablePlanFingerprint=version.ExecutablePlanFingerprint},json)))throw ScheduledConflict();
            var bindingAudit=audits.Single(value=>value.EventType=="artimation.execution.authorized");
            if(bindingAudit.OccurredAtUtc!=binding.AuthorizedAtUtc||!SameJson(bindingAudit.MetadataJson,JsonSerializer.Serialize(new
            {binding.ExecutionId,binding.CorrelationId,binding.ArtifactDefinitionId,binding.ArtifactDefinitionVersionId,binding.ArtifactDefinitionFingerprint,
                binding.ArtifactMappingFingerprint,binding.RecipeFingerprint,binding.ExecutablePlanSchemaVersion,binding.ExecutablePlanFingerprint,
                binding.WorkflowCompatibilityMode,binding.ConnectionFingerprint,binding.DestinationProfileFingerprint,binding.BindingFingerprint,
                binding.RunnerType,binding.ServiceType,binding.CloudEnvironment},json)))throw ScheduledConflict();
        }
        token.ThrowIfCancellationRequested();
        return new(occurrence.Id,occurrence.Outcome,occurrence.EvaluationFromUtc,occurrence.ScheduledForUtc,occurrence.NextOccurrenceUtc,
            occurrence.RunAdmissionId,occurrence.JobId,occurrence.ExecutionBindingId);
    }
}