using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunAdmissionService
{
    // Hash inputs only, never current authority or a publication/delivery lease.
    private sealed record ArtimationAdmissionSealPins(Guid ArtifactDefinitionId, Guid ArtifactVersionId,
        string ArtifactFingerprint, Guid ArtimationDefinitionId, Guid ArtimationVersionId, string SourceType,
        Guid? OwnerOrganizationId, string RecipeFingerprint, string? ExecutablePlanFingerprint,
        Guid ConnectionId, Guid ConnectionVersionId, string ConnectionFingerprint);
    private static ArtimationAdmissionSealPins AdmissionSealPins(ArtifactDefinitionVersion artifact,
        PublishedArtimationRecipeDescriptor recipe, ArtimationConnectionVersionDescriptor connection) =>
        new(artifact.ArtifactDefinitionId, artifact.Id, artifact.Fingerprint, recipe.ArtimationDefinitionId,
            recipe.ArtimationVersionId, recipe.SourceType, recipe.OwnerOrganizationId, recipe.Fingerprint,
            recipe.ExecutablePlanFingerprint, connection.ConnectionId, connection.ConnectionVersionId, connection.Fingerprint);
    private static ArtimationAdmissionSealPins AdmissionSealPins(ArtimationExecutionBinding binding) =>
        new(binding.ArtifactDefinitionId, binding.ArtifactDefinitionVersionId, binding.ArtifactDefinitionFingerprint,
            binding.ArtimationDefinitionId, binding.ArtimationVersionId, binding.RecipeSourceType,
            binding.RecipeOwnerOrganizationId, binding.RecipeFingerprint, binding.ExecutablePlanFingerprint,
            binding.ConnectionId, binding.ConnectionVersionId, binding.ConnectionFingerprint);
    internal static async Task RequireHistoricalReceiptAsync(TenantDbContext db, ArtimationJob job,
        ArtimationExecutionBinding binding, ArtimationJobPolicy policy, ArtimationPinnedRuntimeContext? runtime, CancellationToken ct)
    {
        if (job.Id == Guid.Empty || job.TargetOrganizationId != binding.TargetOrganizationId || job.ExecutionBindingId != binding.Id ||
            job.ExecutionId != binding.ExecutionId || job.CorrelationId != binding.CorrelationId ||
            ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
            job.BindingFingerprint != binding.BindingFingerprint || job.AssessmentId != binding.AssessmentId ||
            job.MaxAttempts != policy.MaxAttempts || job.RetryBaseDelaySeconds != policy.RetryBaseDelaySeconds ||
            job.TimeoutSeconds != policy.TimeoutSeconds || ArtimationOrchestrationRules.NormalizeIdempotencyKey(job.IdempotencyKey) != job.IdempotencyKey)
            throw InvalidParent();
        var actor = new ArtimationActorContext(binding.RequestedByUserId, binding.ActorOrganizationId, binding.TargetOrganizationId,
            binding.AccessPath, binding.Designation, binding.AccessGrantId);
        await VerifyReceiptSealAsync(db, new(job, binding, job.ConcurrencyToken, "Historical"), job.AssessmentId,
            actor, AdmissionSealPins(binding), policy, runtime?.RuntimeContextFingerprint, ct);
    }

    private static async Task VerifyReceiptSealAsync(TenantDbContext db, ArtimationParentAdmission parent,
        Guid? assessmentId, ArtimationActorContext actor, ArtimationAdmissionSealPins pins,
        ArtimationJobPolicy policy, string? runtimeFingerprint, CancellationToken cancellationToken)
    {
        var receipt = await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.JobId == parent.Job.Id && value.TargetOrganizationId == parent.Job.TargetOrganizationId, cancellationToken);
        // Legacy jobs may predate receipts. Their complete binding/job/runtime seals were verified above; never backfill history.
        if (receipt is null)
        {
            // Genuine pre-receipt jobs have no private admission event. Missing modern history must not become legacy authority.
            if (await db.ArtimationAuditEvents.AsNoTracking().AnyAsync(value => value.EventType == "artimation.run.admitted" &&
                value.ExecutionBindingId == parent.Binding.Id && value.TargetOrganizationId == parent.Job.TargetOrganizationId, cancellationToken) ||
                await db.ArtimationRunScheduleOccurrences.AsNoTracking().AnyAsync(value => value.JobId == parent.Job.Id &&
                    value.TargetOrganizationId == parent.Job.TargetOrganizationId, cancellationToken) ||
                await db.ArtimationRunBatchIntents.AsNoTracking().AnyAsync(value => value.JobId == parent.Job.Id &&
                    value.TargetOrganizationId == parent.Job.TargetOrganizationId, cancellationToken)) throw InvalidParent();
            return;
        }
        if (receipt.RequestSchemaVersion != 1 || receipt.ExecutionBindingId != parent.Binding.Id ||
            receipt.IdempotencyKey != parent.Job.IdempotencyKey || receipt.RequestedByUserId != actor.UserId ||
            receipt.ActorOrganizationId != actor.ActorOrganizationId || receipt.AccessPath != actor.AccessPath ||
            receipt.Designation != actor.Designation || receipt.AccessGrantId != actor.AccessGrantId ||
            receipt.AssessmentId != assessmentId || receipt.ArtifactDefinitionId != pins.ArtifactDefinitionId ||
            receipt.ArtifactDefinitionVersionId != pins.ArtifactVersionId || receipt.ArtimationDefinitionId != pins.ArtimationDefinitionId ||
            receipt.ArtimationVersionId != pins.ArtimationVersionId || receipt.RecipeSourceType != pins.SourceType ||
            receipt.RecipeOwnerOrganizationId != pins.OwnerOrganizationId || receipt.ConnectionId != pins.ConnectionId ||
            receipt.ConnectionVersionId != pins.ConnectionVersionId) throw InvalidParent();
        var expected = ComputeManualFingerprint(parent.Job.TargetOrganizationId, assessmentId, actor, pins, policy, runtimeFingerprint);
        if (receipt.OperationKind != "Bulk" && (receipt.BatchId.HasValue || receipt.BatchItemId.HasValue ||
            receipt.BatchFingerprint is not null || receipt.BatchItemFingerprint is not null)) throw InvalidParent();
        if (receipt.OperationKind == "Bulk")
        {
            expected = await VerifyHistoricalBulkReceiptAsync(db, receipt, expected, cancellationToken);
        }
        else if (receipt.OperationKind == "Manual")
        {
            if (receipt.ParentJobId.HasValue || receipt.ScheduleId.HasValue || receipt.ScheduleVersionId.HasValue ||
                receipt.ScheduleFingerprint is not null || receipt.ScheduledForUtc.HasValue) throw InvalidParent();
        }
        else if (receipt.OperationKind == "Scheduled")
        {
            expected = await VerifyHistoricalScheduledReceiptAsync(db, receipt, assessmentId, actor, pins, policy, runtimeFingerprint, cancellationToken);
        }
        else if ((receipt.OperationKind is "Retry" or "Rerun") && receipt.ParentJobId.HasValue && receipt.ParentJobId != parent.Job.Id &&
            !receipt.ScheduleId.HasValue && !receipt.ScheduleVersionId.HasValue && receipt.ScheduleFingerprint is null && !receipt.ScheduledForUtc.HasValue)
        {
            var audit = await db.ArtimationAuditEvents.AsNoTracking().SingleOrDefaultAsync(value =>
                value.EventType == "artimation.run.admitted" && value.ExecutionBindingId == parent.Binding.Id &&
                value.TargetOrganizationId == parent.Job.TargetOrganizationId, cancellationToken) ?? throw InvalidParent();
            using var metadata = JsonDocument.Parse(audit.MetadataJson);
            var root = metadata.RootElement;
            if (!root.TryGetProperty("admissionId", out var admissionId) || !admissionId.TryGetGuid(out var admitted) || admitted != receipt.Id ||
                !root.TryGetProperty("parentJobId", out var parentId) || !parentId.TryGetGuid(out var ancestorId) || ancestorId != receipt.ParentJobId ||
                !root.TryGetProperty("expectedParentConcurrencyToken", out var token) || !token.TryGetGuid(out var ancestorToken) || ancestorToken == Guid.Empty)
                throw InvalidParent();
            var ancestor = await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == ancestorId && value.TargetOrganizationId == parent.Job.TargetOrganizationId, cancellationToken) ?? throw InvalidParent();
            var ancestorBinding = await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == ancestor.ExecutionBindingId && value.TargetOrganizationId == parent.Job.TargetOrganizationId, cancellationToken) ?? throw InvalidParent();
            if (ArtimationExecutionBindingFingerprint.Compute(ancestorBinding) != ancestorBinding.BindingFingerprint ||
                ancestor.BindingFingerprint != ancestorBinding.BindingFingerprint) throw InvalidParent();
            expected = ArtimationFingerprint.ComputeObject(new
            {
                SchemaVersion = 1, receipt.OperationKind, ParentJobId = ancestor.Id,
                ExpectedParentConcurrencyToken = ancestorToken, ParentBindingFingerprint = ancestorBinding.BindingFingerprint,
                ParentRuntimeContextFingerprint = ancestor.RuntimeContextFingerprint, RequestFingerprint = expected
            });
        }
        else throw InvalidParent();
        if (receipt.RequestFingerprint != expected) throw InvalidParent();
    }

    private static string ComputeManualFingerprint(Guid target, Guid? assessmentId, ArtimationActorContext actor,
        ArtimationAdmissionSealPins pins, ArtimationJobPolicy policy, string? runtimeFingerprint) =>
        ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion = 1, OperationKind = "Manual", TargetOrganizationId = target,
            actor.UserId, actor.ActorOrganizationId, actor.AccessPath, actor.Designation, actor.AccessGrantId,
            AssessmentId = assessmentId, ArtifactDefinitionId = pins.ArtifactDefinitionId, ArtifactVersionId = pins.ArtifactVersionId,
            ArtifactFingerprint = pins.ArtifactFingerprint, pins.ArtimationDefinitionId, pins.ArtimationVersionId,
            pins.SourceType, pins.OwnerOrganizationId, RecipeFingerprint = pins.RecipeFingerprint,
            pins.ExecutablePlanFingerprint, pins.ConnectionId, pins.ConnectionVersionId,
            ConnectionFingerprint = pins.ConnectionFingerprint,
            policy.MaxAttempts, policy.RetryBaseDelaySeconds, policy.TimeoutSeconds,
            RuntimeContextFingerprint = runtimeFingerprint
        });

}
