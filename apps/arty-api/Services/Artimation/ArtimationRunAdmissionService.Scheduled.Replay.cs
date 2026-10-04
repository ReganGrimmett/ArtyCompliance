using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunAdmissionService
{
    private async Task<ArtimationScheduledRunAdmissionResult> VerifyScheduledReplayAsync(TenantDbContext db,
        ArtimationRunScheduleOccurrence occurrence, ArtimationRunScheduleVersion version, ArtimationActorContext actor,
        ArtimationPublishedRecipeAdmissionLease publication, ArtimationConnectionAuthorityLease connection, CancellationToken token)
    {
        RequireOccurrenceSeal(occurrence, version);
        if (occurrence.RequestedByUserId != actor.UserId || occurrence.ActorOrganizationId != actor.ActorOrganizationId ||
            occurrence.AccessPath != actor.AccessPath || occurrence.Designation != actor.Designation || occurrence.AccessGrantId != actor.AccessGrantId)
            throw ScheduledConflict();
        ArtimationRunAdmissionResult? admission = null;
        if (occurrence.Outcome == "Queued")
        {
            var receipt = await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == occurrence.RunAdmissionId && value.TargetOrganizationId == occurrence.TargetOrganizationId, token) ?? throw ScheduledConflict();
            var manual = ScheduledCommand(version, occurrence.ScheduledForUtc);
            var recipe = publication.State.Recipe; var artifact = publication.State.Artifact;
            var policy = ArtimationOrchestrationRules.NormalizePolicy(recipe.RunnerType, manual.MaxAttempts,
                manual.RetryBaseDelaySeconds, manual.TimeoutSeconds);
            var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(recipe.ExecutablePlanJson!, recipe.ExecutablePlanFingerprint!, recipe.RunnerType, recipe.ServiceType);
            var runtime = ArtimationJobTenantService.ResolveRuntimeContext(plan,
                new CreateArtimationJobCommand(Guid.Empty, manual.IdempotencyKey, policy.MaxAttempts, policy.RetryBaseDelaySeconds, policy.TimeoutSeconds, actor)
                { InitialVariablesJson = manual.InitialVariablesJson, SchedulingLimits = manual.SchedulingLimits });
            var expected = await VerifyHistoricalScheduledReceiptAsync(db, receipt, manual, actor, artifact, recipe,
                connection.State.Descriptor, policy, runtime, token);
            if (receipt.RequestFingerprint != expected || receipt.JobId != occurrence.JobId ||
                receipt.ExecutionBindingId != occurrence.ExecutionBindingId || receipt.CreatedAtUtc != occurrence.CreatedAtUtc)
                throw ScheduledConflict();
            var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == receipt.ExecutionBindingId && value.TargetOrganizationId == occurrence.TargetOrganizationId, token) ?? throw ScheduledConflict();
            var job = await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == receipt.JobId && value.TargetOrganizationId == occurrence.TargetOrganizationId, token) ?? throw ScheduledConflict();
            var state = await VerifyPinnedJobAsync(db, job, binding, manual, actor, receipt.IdempotencyKey,
                artifact, recipe, connection.State.Descriptor, connection, policy, runtime, token);
            admission = new(receipt.Id, state, true);
        }
        return new(occurrence.Id, occurrence.Outcome, occurrence.ScheduledForUtc, occurrence.SkippedThroughUtc,
            occurrence.NextOccurrenceUtc, admission, true);
    }

    private static void RequireOccurrenceSeal(ArtimationRunScheduleOccurrence value, ArtimationRunScheduleVersion version)
    {
        if (value.TargetOrganizationId != version.TargetOrganizationId || value.ScheduleId != version.ScheduleId || value.ScheduleVersionId != version.Id ||
            value.ScheduleFingerprint != version.Fingerprint || value.Id == Guid.Empty ||
            value.PreviousScheduleConcurrencyToken == Guid.Empty || value.ResultScheduleConcurrencyToken == Guid.Empty ||
            value.PreviousScheduleConcurrencyToken == value.ResultScheduleConcurrencyToken ||
            value.EvaluationFromUtc.Kind != DateTimeKind.Utc || value.ScheduledForUtc.Kind != DateTimeKind.Utc || value.CreatedAtUtc.Kind != DateTimeKind.Utc ||
            value.EvaluationFromUtc.Ticks % 10 != 0 || value.ScheduledForUtc.Ticks % 10 != 0 || value.CreatedAtUtc.Ticks % 10 != 0 ||
            value.SkippedThroughUtc is { } skipped && (skipped.Kind != DateTimeKind.Utc || skipped.Ticks % 10 != 0) ||
            value.NextOccurrenceUtc is { } next && (next.Kind != DateTimeKind.Utc || next.Ticks % 10 != 0) ||
            value.RequestedByUserId != version.RequestedByUserId || value.ActorOrganizationId != version.ActorOrganizationId ||
            value.AccessPath != version.AccessPath || value.Designation != version.Designation || value.AccessGrantId != version.AccessGrantId ||
            value.Fingerprint != ArtimationRunScheduleOccurrenceFingerprint.Compute(value) ||
            value.Outcome is not ("Queued" or "SkippedMisfire" or "SkippedOverlap") ||
            (value.Outcome == "Queued" && (!value.RunAdmissionId.HasValue || !value.JobId.HasValue || !value.ExecutionBindingId.HasValue)) ||
            (value.Outcome != "Queued" && (value.RunAdmissionId.HasValue || value.JobId.HasValue || value.ExecutionBindingId.HasValue)))
            throw ScheduledConflict();
        try
        {
            var decision = ArtimationRunOccurrenceRules.Decide(ArtimationRunScheduleService.OccurrenceRecurrence(version), value.EvaluationFromUtc, value.CreatedAtUtc);
            if (decision.ScheduledForUtc != value.ScheduledForUtc || decision.SkippedThroughUtc != value.SkippedThroughUtc ||
                decision.RangeDisposition != value.RangeDisposition || decision.NextOccurrenceUtc != value.NextOccurrenceUtc ||
                decision.SkipMisfire != (value.Outcome == "SkippedMisfire")) throw ScheduledConflict();
        }
        catch (ArgumentException) { throw ScheduledConflict(); }
    }

    // Historical reconstruction grants no authority: the caller has separately verified the parent binding/Job and current public Actor.
    // It accepts retired/paused/older schedule versions without changing their hashes or requiring a still-live creator grant.
    private static Task<string> VerifyHistoricalScheduledReceiptAsync(TenantDbContext db, ArtimationRunAdmission receipt,
        AdmitManualArtimationRunCommand command, ArtimationActorContext actor, ArtifactDefinitionVersion artifact,
        PublishedArtimationRecipeDescriptor recipe, ArtimationConnectionVersionDescriptor connection,
        ArtimationJobPolicy policy, ArtimationPinnedRuntimeContext? runtime, CancellationToken token) =>
        VerifyHistoricalScheduledReceiptAsync(db, receipt, command.AssessmentId, actor, AdmissionSealPins(artifact, recipe, connection),
            policy, runtime?.RuntimeContextFingerprint, token);

    private static async Task<string> VerifyHistoricalScheduledReceiptAsync(TenantDbContext db, ArtimationRunAdmission receipt,
        Guid? assessmentId, ArtimationActorContext actor, ArtimationAdmissionSealPins pins,
        ArtimationJobPolicy policy, string? runtimeFingerprint, CancellationToken token)
    {
        if (receipt.RequestSchemaVersion != 1 || receipt.OperationKind != "Scheduled" || receipt.ParentJobId.HasValue ||
            !receipt.ScheduleId.HasValue || !receipt.ScheduleVersionId.HasValue || !receipt.ScheduledForUtc.HasValue ||
            receipt.ScheduleId == Guid.Empty || receipt.ScheduleVersionId == Guid.Empty ||
            !ArtimationGovernanceRules.IsSha256(receipt.ScheduleFingerprint) || receipt.ScheduledForUtc.Value.Kind != DateTimeKind.Utc ||
            receipt.ScheduledForUtc.Value.Ticks % 10 != 0 || receipt.RequestedByUserId != actor.UserId ||
            receipt.ActorOrganizationId != actor.ActorOrganizationId || receipt.TargetOrganizationId != actor.TargetOrganizationId ||
            receipt.AccessPath != actor.AccessPath || receipt.Designation != actor.Designation || receipt.AccessGrantId != actor.AccessGrantId ||
            receipt.AssessmentId != assessmentId || receipt.ArtifactDefinitionId != pins.ArtifactDefinitionId ||
            receipt.ArtifactDefinitionVersionId != pins.ArtifactVersionId || receipt.ArtimationDefinitionId != pins.ArtimationDefinitionId ||
            receipt.ArtimationVersionId != pins.ArtimationVersionId || receipt.RecipeSourceType != pins.SourceType ||
            receipt.RecipeOwnerOrganizationId != pins.OwnerOrganizationId || receipt.ConnectionId != pins.ConnectionId ||
            receipt.ConnectionVersionId != pins.ConnectionVersionId) throw ScheduledConflict();
        var root = await db.ArtimationRunSchedules.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == receipt.ScheduleId && value.TargetOrganizationId == receipt.TargetOrganizationId, token) ?? throw ScheduledConflict();
        var version = await ArtimationRunScheduleService.RequireHistoricalOccurrenceVersionAsync(db, root,
            receipt.ScheduleVersionId.Value, receipt.ScheduleFingerprint!, token);
        var occurrence = await db.ArtimationRunScheduleOccurrences.AsNoTracking().SingleOrDefaultAsync(value =>
            value.TargetOrganizationId == receipt.TargetOrganizationId && value.RunAdmissionId == receipt.Id, token) ?? throw ScheduledConflict();
        RequireOccurrenceSeal(occurrence, version);
        if (occurrence.Outcome != "Queued" || occurrence.JobId != receipt.JobId || occurrence.ExecutionBindingId != receipt.ExecutionBindingId ||
            occurrence.ScheduledForUtc != receipt.ScheduledForUtc || occurrence.CreatedAtUtc != receipt.CreatedAtUtc ||
            receipt.CreatedAtUtc.Kind != DateTimeKind.Utc || receipt.CreatedAtUtc.Ticks % 10 != 0) throw ScheduledConflict();
        var due = receipt.ScheduledForUtc.Value;
        if (version.RequestedByUserId != actor.UserId || version.ActorOrganizationId != actor.ActorOrganizationId ||
            version.AccessPath != actor.AccessPath || version.Designation != actor.Designation || version.AccessGrantId != actor.AccessGrantId ||
            version.AssessmentId != assessmentId || version.ArtifactDefinitionId != pins.ArtifactDefinitionId ||
            version.ArtifactDefinitionVersionId != pins.ArtifactVersionId || version.ArtifactFingerprint != pins.ArtifactFingerprint ||
            version.ArtimationDefinitionId != pins.ArtimationDefinitionId || version.ArtimationVersionId != pins.ArtimationVersionId ||
            version.RecipeSourceType != pins.SourceType || version.RecipeOwnerOrganizationId != pins.OwnerOrganizationId || version.RecipeFingerprint != pins.RecipeFingerprint ||
            version.ConnectionId != pins.ConnectionId || version.ConnectionVersionId != pins.ConnectionVersionId || version.ConnectionFingerprint != pins.ConnectionFingerprint ||
            version.MaxAttempts != policy.MaxAttempts || version.RetryBaseDelaySeconds != policy.RetryBaseDelaySeconds || version.TimeoutSeconds != policy.TimeoutSeconds ||
            version.RuntimeContextFingerprint != runtimeFingerprint ||
            receipt.IdempotencyKey != ArtimationRunScheduleOccurrenceFingerprint.Key(receipt.TargetOrganizationId, version.Id, due) ||
            ArtimationRunOccurrenceRules.FirstAtOrAfter(ArtimationRunScheduleService.OccurrenceRecurrence(version), due) != due)
            throw ScheduledConflict();
        return ArtimationRunScheduleOccurrenceFingerprint.Request(ComputeManualFingerprint(receipt.TargetOrganizationId,
            assessmentId, actor, pins, policy, runtimeFingerprint), root.Id, version.Id, version.Fingerprint, due);
    }
}