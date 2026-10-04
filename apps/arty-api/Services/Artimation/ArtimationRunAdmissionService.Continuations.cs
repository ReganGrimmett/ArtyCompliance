using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunAdmissionService
{
    private sealed record ArtimationParentAdmission(ArtimationJob Job, ArtimationExecutionBinding Binding,
        Guid ExpectedConcurrencyToken, string OperationKind);

    public Task<ArtimationRunAdmissionResult> AdmitRetryAsync(TenantDbContext db, Guid targetOrganizationId,
        RetryArtimationRunCommand command, ActiveSecurityContext current, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return AdmitContinuationAsync(db, targetOrganizationId, command.ParentJobId, command.ExpectedConcurrencyToken,
            command.IdempotencyKey, "Retry", current, cancellationToken);
    }

    public Task<ArtimationRunAdmissionResult> AdmitRerunAsync(TenantDbContext db, Guid targetOrganizationId,
        RerunArtimationRunCommand command, ActiveSecurityContext current, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return AdmitContinuationAsync(db, targetOrganizationId, command.ParentJobId, command.ExpectedConcurrencyToken,
            command.IdempotencyKey, "Rerun", current, cancellationToken);
    }

    private async Task<ArtimationRunAdmissionResult> AdmitContinuationAsync(TenantDbContext db, Guid target,
        Guid parentJobId, Guid expectedConcurrencyToken, string idempotencyKey, string operationKind,
        ActiveSecurityContext current, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (current is null) throw new UnauthorizedAccessException("Artimation continuation requires an authorized current context.");
        ArtimationRunAdmissionAuthority.RequireContinuation(current, target, current.AssessmentId, operationKind);
        if (parentJobId == Guid.Empty || expectedConcurrencyToken == Guid.Empty)
            throw new ArtimationRunAdmissionException(400, "artimation.run.request.invalid",
                "An exact parent run and expected concurrency token are required.");
        string key;
        try { key = ArtimationOrchestrationRules.NormalizeIdempotencyKey(idempotencyKey); }
        catch (ArgumentException) { throw new ArtimationRunAdmissionException(400, "artimation.run.request.invalid",
            "The admission idempotency key is invalid."); }
        if (db.ChangeTracker.HasChanges()) throw new ArtimationRunAdmissionException(409,
            "artimation.run.unit_of_work_dirty", "Artimation admission requires an independent clean tenant unit of work.");
        ArtimationRunAdmissionFences.RequireProvider(db);
        if (db.Database.IsRelational() && db.Database.CurrentTransaction is not null)
            throw new ArtimationRunAdmissionException(409, "artimation.run.transaction_conflict",
                "Artimation admission requires an independently owned tenant transaction.");
        ArtimationParentAdmission parent;
        try { parent = await ReadParentAsync(db, target, parentJobId, expectedConcurrencyToken, operationKind, current, cancellationToken); }
        catch (DbException) { throw ArtimationRunAdmissionFences.Unavailable(); }
        var actor = ArtimationRunAdmissionAuthority.RequireContinuation(current, target, parent.Job.AssessmentId, operationKind);
        var command = CommandFromParent(parent, key);
        return await AdmitPreparedAsync(db, target, command, current, actor, key, parent, cancellationToken);
    }

    private static async Task<ArtimationParentAdmission> ReadParentAsync(TenantDbContext db, Guid target,
        Guid parentJobId, Guid expectedConcurrencyToken, string operationKind, ActiveSecurityContext current, CancellationToken cancellationToken)
    {
        var job = await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == parentJobId && value.TargetOrganizationId == target, cancellationToken)
            ?? throw new ArtimationRunAdmissionException(404, "artimation.run.parent.not_found",
                "The parent run was not found in this Target Organization.");
        // Enforce the caller's Assessment authority before disclosing parent concurrency or lifecycle details.
        ArtimationRunAdmissionAuthority.RequireContinuation(current, target, job.AssessmentId, operationKind);
        if (job.ConcurrencyToken != expectedConcurrencyToken)
            throw new ArtimationRunAdmissionException(409, "artimation.run.parent.concurrency_conflict",
                "The parent run changed before admission.");
        if (!ArtimationJobStates.IsTerminal(job.State) || !job.CompletedAtUtc.HasValue ||
            (operationKind == "Retry" && job.State is not (ArtimationJobStates.Failed or ArtimationJobStates.TimedOut)))
            throw new ArtimationRunAdmissionException(409, "artimation.run.parent.not_eligible",
                "The parent run is not eligible for this operation.");
        var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == job.ExecutionBindingId && value.TargetOrganizationId == target, cancellationToken)
            ?? throw InvalidParent();
        if (job.ExecutionId == Guid.Empty || job.CorrelationId == Guid.Empty ||
            job.ExecutionId != binding.ExecutionId || job.CorrelationId != binding.CorrelationId ||
            job.BindingFingerprint != binding.BindingFingerprint || job.AssessmentId != binding.AssessmentId)
            throw InvalidParent();
        return new(job, binding, expectedConcurrencyToken, operationKind);
    }

    private static AdmitManualArtimationRunCommand CommandFromParent(ArtimationParentAdmission parent, string key)
    {
        try
        {
            ArtimationSchedulingLimits? limits;
            string variables;
            if (parent.Job.WorkflowCompatibilityMode == ArtimationWorkflowCompatibilityModes.TypedGraph)
            {
                var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(parent.Job.ExecutablePlanJson!,
                    parent.Job.ExecutablePlanFingerprint!, parent.Job.RunnerType, parent.Binding.ServiceType);
                var restored = ArtimationRuntimeContextRules.Restore(plan, parent.Job.SchedulingContractVersion,
                    parent.Job.SchedulingLimitsJson, parent.Job.InitialVariablesJson,
                    parent.Job.ExecutionContractFingerprint, parent.Job.RuntimeContextFingerprint);
                limits = restored.Limits;
                variables = restored.Context.InitialVariablesJson;
            }
            else if (parent.Job.WorkflowCompatibilityMode == ArtimationWorkflowCompatibilityModes.LegacyOpaqueRecipe)
            {
                if (parent.Job.SchedulingContractVersion.HasValue || parent.Job.SchedulingLimitsJson is not null ||
                    parent.Job.InitialVariablesJson is not null || parent.Job.ExecutionContractFingerprint is not null ||
                    parent.Job.RuntimeContextFingerprint is not null) throw InvalidParent();
                limits = null;
                variables = "{}";
            }
            else throw InvalidParent();
            var policy = ArtimationOrchestrationRules.NormalizePolicy(parent.Job.RunnerType,
                parent.Job.MaxAttempts, parent.Job.RetryBaseDelaySeconds, parent.Job.TimeoutSeconds);
            return new(parent.Binding.ArtifactDefinitionId, parent.Binding.ArtifactDefinitionVersionId,
                parent.Binding.ConnectionId, parent.Binding.ConnectionVersionId, parent.Job.AssessmentId,
                key, policy.MaxAttempts, policy.RetryBaseDelaySeconds, policy.TimeoutSeconds, variables, limits);
        }
        catch (Exception exception) when (exception is ArtimationValidationException or ArgumentException or JsonException or InvalidOperationException)
        {
            throw InvalidParent();
        }
    }

    private static async Task RequireSettledParentAsync(TenantDbContext db, ArtimationParentAdmission parent,
        CancellationToken cancellationToken)
    {
        // ReviewPending is considered terminal for attempt accounting, but is suspended work, not a settled execution.
        var unsettledAttempt = await db.ArtimationJobAttempts.AsNoTracking().AnyAsync(value =>
            value.JobId == parent.Job.Id && (!value.CompletedAtUtc.HasValue ||
                (value.State != ArtimationAttemptStates.Succeeded && value.State != ArtimationAttemptStates.Failed &&
                 value.State != ArtimationAttemptStates.Cancelled && value.State != ArtimationAttemptStates.TimedOut &&
                 value.State != ArtimationAttemptStates.LeaseLost)), cancellationToken);
        var unsettledInvocation = await db.ArtimationActionInvocations.AsNoTracking().AnyAsync(value =>
            value.JobId == parent.Job.Id && (!value.CompletedAtUtc.HasValue ||
                (value.State != ArtimationInvocationStates.Succeeded && value.State != ArtimationInvocationStates.Failed)), cancellationToken);
        var pendingReview = await db.ArtimationHumanReviewRequests.AsNoTracking().AnyAsync(value =>
            value.JobId == parent.Job.Id && value.TargetOrganizationId == parent.Job.TargetOrganizationId &&
                !db.ArtimationHumanReviewDecisions.Any(decision => decision.RequestId == value.Id &&
                    decision.JobId == parent.Job.Id && decision.TargetOrganizationId == parent.Job.TargetOrganizationId), cancellationToken);
        if (unsettledAttempt || unsettledInvocation || pendingReview)
            throw new ArtimationRunAdmissionException(409, "artimation.run.parent.unsettled",
                "The parent run has unsettled execution or review history.");
        if (parent.OperationKind == "Retry" && parent.Job.RunnerType == ArtimationRunnerTypes.Web &&
            await db.ArtimationActionInvocations.AsNoTracking().AnyAsync(value => value.JobId == parent.Job.Id &&
                value.State == ArtimationInvocationStates.Succeeded, cancellationToken))
            throw new ArtimationRunAdmissionException(409, "artimation.run.parent.browser_session_committed",
                "A failed committed browser session cannot be retried.");
    }

    private async Task VerifyParentPinsAsync(TenantDbContext db, ArtimationParentAdmission parent,
        AdmitManualArtimationRunCommand command, ArtifactDefinitionVersion artifact, PublishedArtimationRecipeDescriptor recipe,
        ArtimationConnectionVersionDescriptor connection, ArtimationConnectionAuthorityLease lease,
        ArtimationJobPolicy policy, ArtimationPinnedRuntimeContext? runtime, CancellationToken cancellationToken)
    {
        var historicalActor = new ArtimationActorContext(parent.Binding.RequestedByUserId,
            parent.Binding.ActorOrganizationId, parent.Binding.TargetOrganizationId, parent.Binding.AccessPath,
            parent.Binding.Designation, parent.Binding.AccessGrantId);
        if (!historicalActor.UserId.HasValue || historicalActor.UserId == Guid.Empty) throw InvalidParent();
        try
        {
            // Historical Actor data reconstructs the parent seal only. The child is authorized separately with the current Actor.
            await VerifyPinnedJobAsync(db, parent.Job, parent.Binding, command, historicalActor,
                parent.Job.IdempotencyKey, artifact, recipe, connection, lease, policy, runtime, cancellationToken);
            await VerifyParentReceiptAsync(db, parent, command, historicalActor, artifact, recipe, connection, policy, runtime, cancellationToken);
        }
        catch (ArtimationRunAdmissionException exception) when (exception.Code == "artimation.run.idempotency_conflict")
        { throw InvalidParent(); }
        catch (Exception exception) when (exception is ArtimationConcurrencyException or ArtimationValidationException or
            ArtimationJobTenantException or ArgumentException or JsonException or InvalidOperationException)
        { throw InvalidParent(); }
    }

    private static async Task VerifyParentReceiptAsync(TenantDbContext db, ArtimationParentAdmission parent,
        AdmitManualArtimationRunCommand command, ArtimationActorContext actor, ArtifactDefinitionVersion artifact,
        PublishedArtimationRecipeDescriptor recipe, ArtimationConnectionVersionDescriptor connection,
        ArtimationJobPolicy policy, ArtimationPinnedRuntimeContext? runtime, CancellationToken cancellationToken)
    {
        var receipt = await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.JobId == parent.Job.Id && value.TargetOrganizationId == parent.Job.TargetOrganizationId, cancellationToken);
        // Legacy jobs may predate receipts. Their complete binding/job/runtime seals were verified above; never backfill history.
        if (receipt is null) return;
        if (receipt.RequestSchemaVersion != 1 || receipt.ExecutionBindingId != parent.Binding.Id ||
            receipt.IdempotencyKey != parent.Job.IdempotencyKey || receipt.RequestedByUserId != actor.UserId ||
            receipt.ActorOrganizationId != actor.ActorOrganizationId || receipt.AccessPath != actor.AccessPath ||
            receipt.Designation != actor.Designation || receipt.AccessGrantId != actor.AccessGrantId ||
            receipt.AssessmentId != command.AssessmentId || receipt.ArtifactDefinitionId != artifact.ArtifactDefinitionId ||
            receipt.ArtifactDefinitionVersionId != artifact.Id || receipt.ArtimationDefinitionId != recipe.ArtimationDefinitionId ||
            receipt.ArtimationVersionId != recipe.ArtimationVersionId || receipt.RecipeSourceType != recipe.SourceType ||
            receipt.RecipeOwnerOrganizationId != recipe.OwnerOrganizationId || receipt.ConnectionId != connection.ConnectionId ||
            receipt.ConnectionVersionId != connection.ConnectionVersionId) throw InvalidParent();
        var expected = ComputeManualFingerprint(parent.Job.TargetOrganizationId, command, actor, artifact, recipe, connection, policy, runtime);
        if (receipt.OperationKind == "Manual")
        {
            if (receipt.ParentJobId.HasValue) throw InvalidParent();
        }
        else if ((receipt.OperationKind is "Retry" or "Rerun") && receipt.ParentJobId.HasValue && receipt.ParentJobId != parent.Job.Id)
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

    private static string ComputeManualFingerprint(Guid target, AdmitManualArtimationRunCommand command,
        ArtimationActorContext actor, ArtifactDefinitionVersion artifact, PublishedArtimationRecipeDescriptor recipe,
        ArtimationConnectionVersionDescriptor connection, ArtimationJobPolicy policy, ArtimationPinnedRuntimeContext? runtime) =>
        ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion = 1, OperationKind = "Manual", TargetOrganizationId = target,
            actor.UserId, actor.ActorOrganizationId, actor.AccessPath, actor.Designation, actor.AccessGrantId,
            command.AssessmentId, ArtifactDefinitionId = artifact.ArtifactDefinitionId, ArtifactVersionId = artifact.Id,
            ArtifactFingerprint = artifact.Fingerprint, recipe.ArtimationDefinitionId, recipe.ArtimationVersionId,
            recipe.SourceType, recipe.OwnerOrganizationId, RecipeFingerprint = recipe.Fingerprint,
            recipe.ExecutablePlanFingerprint, command.ConnectionId, command.ConnectionVersionId,
            ConnectionFingerprint = connection.Fingerprint,
            policy.MaxAttempts, policy.RetryBaseDelaySeconds, policy.TimeoutSeconds,
            RuntimeContextFingerprint = runtime?.RuntimeContextFingerprint
        });

    private static ArtimationRunAdmissionException InvalidParent() => new(409,
        "artimation.run.parent.invalid", "The parent run does not match its immutable admission and execution pins.");
}
