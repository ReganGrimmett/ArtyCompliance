using System.Data;
using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Assessments;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Arty.Api.Services.Artimation;

/// <summary>One server-resolved immutable request, owned authority fence, target transaction and durable receipt.</summary>
public sealed partial class ArtimationRunAdmissionService(
    IArtimationConnectionExecutionAuthority connectionAuthority,
    IArtimationPublishedRecipeAdmissionResolver recipes,
    ArtimationJobTenantService jobs)
{
    public async Task<ArtimationRunAdmissionResult> AdmitManualAsync(TenantDbContext db, Guid targetOrganizationId,
        AdmitManualArtimationRunCommand command, ActiveSecurityContext current, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);
        var actor = ArtimationRunAdmissionAuthority.Require(current, targetOrganizationId, command.AssessmentId);
        if (command.ArtifactDefinitionId == Guid.Empty || command.ArtifactDefinitionVersionId == Guid.Empty ||
            command.ConnectionId == Guid.Empty || command.ConnectionVersionId == Guid.Empty ||
            command.InitialVariablesJson is null || command.InitialVariablesJson.Length > 1048576)
            throw new ArtimationRunAdmissionException(400, "artimation.run.request.invalid", "Exact published Artifact and Connection identifiers and bounded scheduling inputs are required.");
        string key;
        try { key = ArtimationOrchestrationRules.NormalizeIdempotencyKey(command.IdempotencyKey); }
        catch (ArgumentException) { throw new ArtimationRunAdmissionException(400, "artimation.run.request.invalid", "The manual admission idempotency key is invalid."); }
        if (db.ChangeTracker.HasChanges()) throw new ArtimationRunAdmissionException(409,
            "artimation.run.unit_of_work_dirty", "Manual admission requires an independent clean tenant unit of work.");
        ArtimationRunAdmissionFences.RequireProvider(db);
        if (db.Database.IsRelational() && db.Database.CurrentTransaction is not null)
            throw new ArtimationRunAdmissionException(409, "artimation.run.transaction_conflict", "Manual admission requires an independently owned tenant transaction.");

        return await AdmitPreparedAsync(db, targetOrganizationId, command, current, actor, key, null, cancellationToken);
    }

    private async Task<ArtimationRunAdmissionResult> AdmitPreparedAsync(TenantDbContext db, Guid targetOrganizationId,
        AdmitManualArtimationRunCommand command, ActiveSecurityContext current, ArtimationActorContext actor,
        string key, ArtimationParentAdmission? parent, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                return await AdmitOwnedAsync(db, targetOrganizationId, command, current, actor, key, parent, cancellationToken);
            }
            catch (DbUpdateException exception) when (attempt == 0 && IsAdmissionKeyRace(db, exception))
            {
                // Owned transactions have been disposed/rolled back before this fresh read; the loser stages nothing durable.
                db.ChangeTracker.Clear();
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                throw new ArtimationRunAdmissionException(409, "artimation.run.persistence_conflict", "Artimation admission changed concurrently.");
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                throw new ArtimationRunAdmissionException(409, "artimation.run.persistence_conflict", "Artimation admission conflicts with existing immutable target records.");
            }
            catch (DbException)
            {
                db.ChangeTracker.Clear();
                throw ArtimationRunAdmissionFences.Unavailable();
            }
            catch
            {
                // No caller changes/transaction were admitted. Remove only this operation's uncommitted tracking state.
                db.ChangeTracker.Clear();
                throw;
            }
        }
        throw new ArtimationRunAdmissionException(409, "artimation.run.persistence_conflict", "Artimation admission changed concurrently.");
    }

    private async Task<ArtimationRunAdmissionResult> AdmitOwnedAsync(TenantDbContext db, Guid target,
        AdmitManualArtimationRunCommand command, ActiveSecurityContext current, ArtimationActorContext actor,
        string key, ArtimationParentAdmission? parent, CancellationToken cancellationToken)
    {
        await using var connection = await connectionAuthority.AcquireAsync(db, target,
            command.ConnectionId, command.ConnectionVersionId, parent?.Binding.ConnectionFingerprint, cancellationToken);
        await using var localTransaction = !connection.OwnsTenantTransaction && db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        if (!connection.OwnsTenantTransaction)
        {
            // Legacy authority has no owned destination fence. Hold its lifecycle lock and reread after waiting.
            await ArtimationRunAdmissionFences.LockAsync<ArtimationConnection>(db, command.ConnectionId, cancellationToken);
            await connectionAuthority.RequireAsync(db, target, command.ConnectionId, command.ConnectionVersionId,
                connection.State.Descriptor.Fingerprint, cancellationToken);
        }
        if (parent is not null)
        {
            await ArtimationRunAdmissionFences.LockAsync<ArtimationJob>(db, parent.Job.Id, cancellationToken);
            parent = await ReadParentAsync(db, target, parent.Job.Id, parent.ExpectedConcurrencyToken,
                parent.OperationKind, current, cancellationToken);
            if (parent.Binding.ConnectionId != connection.State.Descriptor.ConnectionId ||
                parent.Binding.ConnectionVersionId != connection.State.Descriptor.ConnectionVersionId ||
                parent.Binding.ConnectionFingerprint != connection.State.Descriptor.Fingerprint)
                throw InvalidParent();
            command = CommandFromParent(parent, key);
            actor = ArtimationRunAdmissionAuthority.RequireContinuation(current, target,
                command.AssessmentId, parent.OperationKind);
            await RequireSettledParentAsync(db, parent, cancellationToken);
        }
        await using var publication = await recipes.AcquireAsync(db, target,
            command.ArtifactDefinitionId, command.ArtifactDefinitionVersionId, connection, cancellationToken);
        var artifact = publication.State.Artifact;
        var recipe = publication.State.Recipe;
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(recipe.ExecutablePlanJson!,
            recipe.ExecutablePlanFingerprint!, recipe.RunnerType, recipe.ServiceType);
        if (parent is null)
            ArtimationRunAdmissionAuthority.Require(current, target, command.AssessmentId, RequiresScript(plan));
        else
            ArtimationRunAdmissionAuthority.RequireContinuation(current, target, command.AssessmentId,
                parent.OperationKind, RequiresScript(plan));
        await RequireAssessmentAsync(db, command.AssessmentId, artifact, recipe, cancellationToken);
        ArtimationJobPolicy policy;
        try { policy = ArtimationOrchestrationRules.NormalizePolicy(recipe.RunnerType,
            command.MaxAttempts, command.RetryBaseDelaySeconds, command.TimeoutSeconds); }
        catch (ArgumentException) { throw new ArtimationRunAdmissionException(400,
            "artimation.run.request.invalid", "The manual admission retry and execution policy is invalid."); }
        var jobCommand = new CreateArtimationJobCommand(Guid.Empty, key, policy.MaxAttempts,
            policy.RetryBaseDelaySeconds, policy.TimeoutSeconds, actor)
        { InitialVariablesJson = command.InitialVariablesJson, SchedulingLimits = command.SchedulingLimits };
        var runtime = ArtimationJobTenantService.ResolveRuntimeContext(plan, jobCommand);
        var fingerprint = ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion = 1, OperationKind = "Manual", TargetOrganizationId = target,
            actor.UserId, actor.ActorOrganizationId, actor.AccessPath, actor.Designation, actor.AccessGrantId,
            command.AssessmentId, ArtifactDefinitionId = artifact.ArtifactDefinitionId, ArtifactVersionId = artifact.Id,
            ArtifactFingerprint = artifact.Fingerprint, recipe.ArtimationDefinitionId, recipe.ArtimationVersionId,
            recipe.SourceType, recipe.OwnerOrganizationId, RecipeFingerprint = recipe.Fingerprint,
            recipe.ExecutablePlanFingerprint, command.ConnectionId, command.ConnectionVersionId,
            ConnectionFingerprint = connection.State.Descriptor.Fingerprint,
            policy.MaxAttempts, policy.RetryBaseDelaySeconds, policy.TimeoutSeconds,
            RuntimeContextFingerprint = runtime?.RuntimeContextFingerprint
        });
        if (parent is not null)
        {
            await VerifyParentPinsAsync(db, parent, command, artifact, recipe, connection.State.Descriptor,
                connection, policy, runtime, cancellationToken);
            fingerprint = ArtimationFingerprint.ComputeObject(new
            {
                SchemaVersion = 1, parent.OperationKind, ParentJobId = parent.Job.Id,
                ExpectedParentConcurrencyToken = parent.ExpectedConcurrencyToken,
                ParentBindingFingerprint = parent.Binding.BindingFingerprint,
                ParentRuntimeContextFingerprint = parent.Job.RuntimeContextFingerprint,
                RequestFingerprint = fingerprint
            });
        }
        var existing = await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.TargetOrganizationId == target && value.IdempotencyKey == key, cancellationToken);
        if (existing is not null)
        {
            var state = await VerifyReplayAsync(db, existing, command, actor, fingerprint, artifact, recipe,
                connection.State.Descriptor, connection, policy, runtime, parent, cancellationToken);
            await CommitAsync(connection, localTransaction, cancellationToken);
            return new(existing.Id, state, true);
        }
        if (await db.ArtimationJobs.AsNoTracking().AnyAsync(value => value.TargetOrganizationId == target &&
            value.IdempotencyKey == key, cancellationToken)) throw IdempotencyConflict();

        var bindingState = await new ArtimationExecutionBindingTenantService(db, connectionAuthority).StageCreateAsync(
            new CreateArtimationExecutionBindingCommand(Guid.NewGuid(), Guid.NewGuid(), target, command.AssessmentId,
                artifact.ArtifactDefinitionId, artifact.Id, command.ConnectionId, command.ConnectionVersionId,
                recipe, actor), connection, cancellationToken);
        var binding = db.ArtimationExecutionBindings.Local.Single(value => value.Id == bindingState.Id);
        var job = await jobs.StageCreateAsync(db, target, jobCommand with { ExecutionBindingId = binding.Id },
            binding, connection, cancellationToken);
        var receipt = new ArtimationRunAdmission
        {
            TargetOrganizationId = target, IdempotencyKey = key, RequestFingerprint = fingerprint,
            OperationKind = parent?.OperationKind ?? "Manual", ParentJobId = parent?.Job.Id,
            RequestedByUserId = actor.UserId!.Value, ActorOrganizationId = actor.ActorOrganizationId,
            AccessPath = actor.AccessPath, Designation = actor.Designation, AccessGrantId = actor.AccessGrantId,
            ArtifactDefinitionId = artifact.ArtifactDefinitionId, ArtifactDefinitionVersionId = artifact.Id,
            ArtimationDefinitionId = recipe.ArtimationDefinitionId, ArtimationVersionId = recipe.ArtimationVersionId,
            RecipeSourceType = recipe.SourceType, RecipeOwnerOrganizationId = recipe.OwnerOrganizationId,
            ConnectionId = command.ConnectionId, ConnectionVersionId = command.ConnectionVersionId,
            AssessmentId = command.AssessmentId, ExecutionBindingId = binding.Id, JobId = job.Id, CreatedAtUtc = DateTime.UtcNow
        };
        db.ArtimationRunAdmissions.Add(receipt);
        db.ArtimationAuditEvents.Add(new ArtimationAuditEvent
        {
            EventType = "artimation.run.admitted", ExecutionBindingId = binding.Id,
            ArtimationDefinitionId = recipe.ArtimationDefinitionId, ArtimationVersionId = recipe.ArtimationVersionId,
            ConnectionId = command.ConnectionId, ConnectionVersionId = command.ConnectionVersionId,
            AssessmentId = command.AssessmentId, UserId = actor.UserId, ActorOrganizationId = actor.ActorOrganizationId,
            TargetOrganizationId = target, AccessPath = actor.AccessPath, Designation = actor.Designation,
            AccessGrantId = actor.AccessGrantId, OccurredAtUtc = receipt.CreatedAtUtc,
            MetadataJson = JsonSerializer.Serialize(new { AdmissionId = receipt.Id, JobId = job.Id,
                receipt.RequestSchemaVersion, receipt.RequestFingerprint, receipt.OperationKind, receipt.ParentJobId,
                ExpectedParentConcurrencyToken = parent?.ExpectedConcurrencyToken,
                recipe.Fingerprint, recipe.ExecutablePlanFingerprint }, new JsonSerializerOptions(JsonSerializerDefaults.Web))
        });
        await db.SaveChangesAsync(cancellationToken);
        await CommitAsync(connection, localTransaction, cancellationToken);
        return new(receipt.Id, job, false);
    }
    private static async Task CommitAsync(ArtimationConnectionAuthorityLease connection,
        IDbContextTransaction? localTransaction, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (localTransaction is not null) await localTransaction.CommitAsync(cancellationToken);
        await connection.CommitAsync(cancellationToken);
    }

    private static bool RequiresScript(ArtimationExecutablePlan plan)
    {
        foreach (var node in plan.Nodes)
        {
            using var configuration = JsonDocument.Parse(node.ConfigurationJson);
            if (node.Type == ArtimationWorkflowNodeTypes.Action &&
                configuration.RootElement.TryGetProperty("actionType", out var action) &&
                action.ValueKind == JsonValueKind.String && action.GetString() == "script.powershell") return true;
            if (node.Type == ArtimationWorkflowNodeTypes.Legacy && LegacyContainsScript(configuration.RootElement)) return true;
        }
        return false;
    }

    private static bool LegacyContainsScript(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("actionType", out var action) && action.ValueKind == JsonValueKind.String &&
                action.GetString() == "script.powershell") return true;
            return element.EnumerateObject().Any(value => LegacyContainsScript(value.Value));
        }
        return element.ValueKind == JsonValueKind.Array && element.EnumerateArray().Any(LegacyContainsScript);
    }

    private static async Task RequireAssessmentAsync(TenantDbContext db, Guid? assessmentId,
        ArtifactDefinitionVersion artifact, PublishedArtimationRecipeDescriptor recipe, CancellationToken cancellationToken)
    {
        if (!assessmentId.HasValue) return;
        await ArtimationRunAdmissionFences.LockAsync<Assessment>(db, assessmentId.Value, cancellationToken);
        var assessment = await db.Assessments.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == assessmentId.Value, cancellationToken) ?? throw new ArtimationNotFoundException("Assessment was not found in the Target Organization.");
        if (assessment.IsFinalized || assessment.WorkflowState == AssessmentWorkflowStates.Archived ||
            !AssessmentWorkflowStates.All.Contains(assessment.WorkflowState))
            throw new ArtimationRunAdmissionException(409, "artimation.run.assessment.read_only", "The selected Assessment is unavailable for new collection.");
        var requirementId = await db.Set<AssessmentArtifactRequirement>().AsNoTracking()
            .Where(value => value.AssessmentId == assessmentId.Value && value.ArtifactDefinitionId == artifact.ArtifactDefinitionId)
            .Select(value => (Guid?)value.Id).SingleOrDefaultAsync(cancellationToken);
        if (!requirementId.HasValue) throw AssessmentMismatch();
        await ArtimationRunAdmissionFences.LockAsync<AssessmentArtifactRequirement>(db, requirementId.Value, cancellationToken);
        var requirement = await db.Set<AssessmentArtifactRequirement>().AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == requirementId.Value, cancellationToken);
        if (requirement is null || requirement.AssessmentId != assessmentId.Value ||
            requirement.ArtifactDefinitionId != artifact.ArtifactDefinitionId || requirement.ArtifactDefinitionVersionId != artifact.Id ||
            requirement.ArtimationDefinitionId != recipe.ArtimationDefinitionId || requirement.ArtimationVersionId != recipe.ArtimationVersionId)
            throw AssessmentMismatch();
    }

    private async Task<ArtimationJobState> VerifyReplayAsync(TenantDbContext db, ArtimationRunAdmission receipt,
        AdmitManualArtimationRunCommand command, ArtimationActorContext actor, string fingerprint,
        ArtifactDefinitionVersion artifact, PublishedArtimationRecipeDescriptor recipe,
        ArtimationConnectionVersionDescriptor connection, ArtimationConnectionAuthorityLease lease, ArtimationJobPolicy policy,
        ArtimationPinnedRuntimeContext? runtime, ArtimationParentAdmission? parent, CancellationToken cancellationToken)
    {
        if (receipt.RequestSchemaVersion != 1 || receipt.OperationKind != (parent?.OperationKind ?? "Manual") ||
            receipt.ParentJobId != parent?.Job.Id ||
            receipt.RequestFingerprint != fingerprint || receipt.RequestedByUserId != actor.UserId ||
            receipt.ActorOrganizationId != actor.ActorOrganizationId || receipt.TargetOrganizationId != actor.TargetOrganizationId ||
            receipt.AccessPath != actor.AccessPath || receipt.Designation != actor.Designation || receipt.AccessGrantId != actor.AccessGrantId ||
            receipt.ArtifactDefinitionId != artifact.ArtifactDefinitionId || receipt.ArtifactDefinitionVersionId != artifact.Id ||
            receipt.ArtimationDefinitionId != recipe.ArtimationDefinitionId || receipt.ArtimationVersionId != recipe.ArtimationVersionId ||
            receipt.RecipeSourceType != recipe.SourceType || receipt.RecipeOwnerOrganizationId != recipe.OwnerOrganizationId ||
            receipt.ConnectionId != connection.ConnectionId || receipt.ConnectionVersionId != connection.ConnectionVersionId ||
            receipt.AssessmentId != command.AssessmentId) throw IdempotencyConflict();
        var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == receipt.ExecutionBindingId && value.TargetOrganizationId == receipt.TargetOrganizationId, cancellationToken);
        var job = await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == receipt.JobId && value.TargetOrganizationId == receipt.TargetOrganizationId, cancellationToken);
        if (binding is null || job is null) throw IdempotencyConflict();
        return await VerifyPinnedJobAsync(db, job, binding, command, actor, receipt.IdempotencyKey,
            artifact, recipe, connection, lease, policy, runtime, cancellationToken);
    }

    private async Task<ArtimationJobState> VerifyPinnedJobAsync(TenantDbContext db, ArtimationJob job,
        ArtimationExecutionBinding binding, AdmitManualArtimationRunCommand command, ArtimationActorContext actor,
        string idempotencyKey, ArtifactDefinitionVersion artifact, PublishedArtimationRecipeDescriptor recipe,
        ArtimationConnectionVersionDescriptor connection, ArtimationConnectionAuthorityLease lease,
        ArtimationJobPolicy policy, ArtimationPinnedRuntimeContext? runtime, CancellationToken cancellationToken)
    {
        if (job.TargetOrganizationId != actor.TargetOrganizationId || binding.TargetOrganizationId != actor.TargetOrganizationId ||
            job.ExecutionBindingId != binding.Id || job.IdempotencyKey != idempotencyKey ||
            ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
            binding.RequestedByUserId != actor.UserId || binding.ActorOrganizationId != actor.ActorOrganizationId ||
            binding.AccessPath != actor.AccessPath || binding.Designation != actor.Designation || binding.AccessGrantId != actor.AccessGrantId ||
            binding.AssessmentId != command.AssessmentId || job.AssessmentId != command.AssessmentId ||
            binding.ArtifactDefinitionId != artifact.ArtifactDefinitionId || binding.ArtifactDefinitionVersionId != artifact.Id ||
            binding.ArtifactDefinitionFingerprint != artifact.Fingerprint || binding.ArtimationDefinitionId != recipe.ArtimationDefinitionId ||
            binding.ArtimationVersionId != recipe.ArtimationVersionId || binding.RecipeSourceType != recipe.SourceType ||
            binding.RecipeOwnerOrganizationId != recipe.OwnerOrganizationId || binding.RecipeFingerprint != recipe.Fingerprint ||
            binding.ConnectionId != connection.ConnectionId || binding.ConnectionVersionId != connection.ConnectionVersionId ||
            binding.ConnectionFingerprint != connection.Fingerprint || binding.RunnerType != recipe.RunnerType ||
            binding.ServiceType != recipe.ServiceType || binding.CloudEnvironment != connection.CloudEnvironment ||
            job.ExecutionId != binding.ExecutionId || job.CorrelationId != binding.CorrelationId ||
            job.BindingFingerprint != binding.BindingFingerprint || job.RunnerType != binding.RunnerType ||
            job.CloudEnvironment != binding.CloudEnvironment || job.MaxAttempts != policy.MaxAttempts ||
            job.RetryBaseDelaySeconds != policy.RetryBaseDelaySeconds || job.TimeoutSeconds != policy.TimeoutSeconds ||
            binding.ExecutablePlanSchemaVersion != recipe.ExecutablePlanSchemaVersion ||
            binding.ExecutablePlanFingerprint != recipe.ExecutablePlanFingerprint || binding.WorkflowCompatibilityMode != recipe.WorkflowCompatibilityMode ||
            job.ExecutablePlanSchemaVersion != binding.ExecutablePlanSchemaVersion || job.ExecutablePlanFingerprint != binding.ExecutablePlanFingerprint ||
            job.WorkflowCompatibilityMode != binding.WorkflowCompatibilityMode ||
            !SameJson(binding.ExecutablePlanJson, recipe.ExecutablePlanJson) || !SameJson(job.ExecutablePlanJson, binding.ExecutablePlanJson) ||
            job.RuntimeContextFingerprint != runtime?.RuntimeContextFingerprint || job.ExecutionContractFingerprint != runtime?.ExecutionContractFingerprint ||
            job.SchedulingContractVersion != runtime?.SchedulingContractVersion ||
            !SameJson(job.SchedulingLimitsJson, runtime?.SchedulingLimitsJson) || !SameJson(job.InitialVariablesJson, runtime?.InitialVariablesJson))
            throw IdempotencyConflict();
        // Reconstruct the complete binding seal using the same server staging path; exact existing execution identity makes this a read-only replay.
        // The lease is owned by AdmitOwnedAsync and never reacquired here.
        var verifiedBinding = await new ArtimationExecutionBindingTenantService(db, connectionAuthority).StageCreateAsync(
            new CreateArtimationExecutionBindingCommand(binding.ExecutionId, binding.CorrelationId,
                actor.TargetOrganizationId, command.AssessmentId, artifact.ArtifactDefinitionId, artifact.Id,
                connection.ConnectionId, connection.ConnectionVersionId, recipe, actor), lease, cancellationToken);
        if (verifiedBinding.Id != binding.Id || db.ChangeTracker.HasChanges()) throw IdempotencyConflict();
        return ArtimationJobTenantService.State(job);
    }

    private static bool SameJson(string? left, string? right)
    {
        if (left is null || right is null) return left == right;
        try { return ArtimationFingerprint.CanonicalizeJson(left) == ArtimationFingerprint.CanonicalizeJson(right); }
        catch (JsonException) { return false; }
        catch (ArgumentException) { return false; }
    }

    private static bool IsAdmissionKeyRace(TenantDbContext db, DbUpdateException exception)
    {
        if (exception.InnerException is not PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres) return false;
        foreach (var type in new[] { typeof(ArtimationRunAdmission), typeof(ArtimationJob) })
        {
            var entity = db.Model.FindEntityType(type);
            var index = entity?.GetIndexes().SingleOrDefault(value => value.IsUnique &&
                value.Properties.Select(property => property.Name).SequenceEqual(new[] { "TargetOrganizationId", "IdempotencyKey" }));
            if (index is not null && postgres.ConstraintName == index.GetDatabaseName()) return true;
        }
        return false;
    }

    private static ArtimationRunAdmissionException IdempotencyConflict() => new(409,
        "artimation.run.idempotency_conflict", "The admission key identifies a different immutable request or Actor authority.");
    private static ArtimationRunAdmissionException AssessmentMismatch() => new(409,
        "artimation.run.assessment.requirement_mismatch", "The Assessment requirement does not pin the exact selected Artifact and Recipe publication.");
}