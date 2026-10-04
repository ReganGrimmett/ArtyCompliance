using System.Data;
using System.Data.Common;
using System.Text.Json;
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
    private readonly IArtimationStoredActorAuthority _storedActorAuthority = ArtimationStoredActorAuthorityUnavailable.Instance;
    private readonly TimeProvider _scheduleClock = TimeProvider.System;
    public ArtimationRunAdmissionService(IArtimationConnectionExecutionAuthority connections,
        IArtimationPublishedRecipeAdmissionResolver publications, ArtimationJobTenantService jobService,
        IArtimationStoredActorAuthority storedActorAuthority, TimeProvider scheduleClock) : this(connections, publications, jobService)
    {
        _storedActorAuthority = storedActorAuthority ?? throw new ArgumentNullException(nameof(storedActorAuthority));
        _scheduleClock = scheduleClock ?? throw new ArgumentNullException(nameof(scheduleClock));
    }

    internal async Task<ArtimationScheduledRunAdmissionResult> AdmitScheduledAsync(TenantDbContext db, Guid target,
        AdmitScheduledArtimationRunCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db); ArgumentNullException.ThrowIfNull(command);
        cancellationToken.ThrowIfCancellationRequested();
        if (target == Guid.Empty || command.ScheduleId == Guid.Empty || command.ScheduleVersionId == Guid.Empty ||
            !ArtimationGovernanceRules.IsSha256(command.ExpectedScheduleFingerprint) || command.ScheduledForUtc.Kind != DateTimeKind.Utc ||
            command.ScheduledForUtc.Ticks % 10 != 0)
            throw new ArtimationRunAdmissionException(400, "artimation.schedule.occurrence.request_invalid", "An exact immutable schedule and UTC due cursor are required.");
        // Rejection occurs before owned resources or tracker changes; caller transaction/work survives.
        if (System.Transactions.Transaction.Current is not null)
            throw new ArtimationRunAdmissionException(409, "artimation.run.transaction_conflict", "Scheduled admission requires one independently owned target transaction.");
        if (db.ChangeTracker.HasChanges()) throw new ArtimationRunAdmissionException(409, "artimation.run.unit_of_work_dirty", "Scheduled admission requires an independent clean target unit of work.");
        ArtimationRunAdmissionFences.RequireProvider(db);
        if (db.Database.IsRelational() && db.Database.CurrentTransaction is not null)
            throw new ArtimationRunAdmissionException(409, "artimation.run.transaction_conflict", "Scheduled admission requires one independently owned target transaction.");
        try { return await AdmitScheduledOwnedAsync(db, target, command, cancellationToken); }
        catch (DbException) { db.ChangeTracker.Clear(); throw ArtimationRunAdmissionFences.Unavailable(); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); throw new ArtimationRunAdmissionException(409, "artimation.run.persistence_conflict", "Immutable scheduled admission changed concurrently."); }
        catch { db.ChangeTracker.Clear(); throw; }
    }

    private async Task<ArtimationScheduledRunAdmissionResult> AdmitScheduledOwnedAsync(TenantDbContext db, Guid target,
        AdmitScheduledArtimationRunCommand command, CancellationToken token)
    {
        // This pre-read only selects exact saved Connection pins. Authority and cursor are freshly checked after acquiring fences.
        var before = await ArtimationRunScheduleService.ReadOccurrenceSelectionAsync(db, target, command, token);
        await using var connection = await connectionAuthority.AcquireAsync(db, target, before.Version.ConnectionId,
            before.Version.ConnectionVersionId, before.Version.ConnectionFingerprint, token);
        await using var local = !connection.OwnsTenantTransaction && db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token) : null;
        if (!connection.OwnsTenantTransaction)
        {
            await ArtimationRunAdmissionFences.LockAsync<ArtimationConnection>(db, before.Version.ConnectionId, token);
            await connectionAuthority.RequireAsync(db, target, before.Version.ConnectionId, before.Version.ConnectionVersionId,
                before.Version.ConnectionFingerprint, token);
        }
        var selected = await ArtimationRunScheduleService.LockOccurrenceSelectionAsync(db, target, command, token);
        var root = selected.Root; var version = selected.Version;
        if (!db.ArtimationRunScheduleVersions.Local.Any(value => value.Id == version.Id)) db.ArtimationRunScheduleVersions.Attach(version);
        await using var publication = await recipes.AcquireAsync(db, target, version.ArtifactDefinitionId,
            version.ArtifactDefinitionVersionId, connection, token);
        await using var authorizer = await _storedActorAuthority.AcquireAsync(db, target, root.Id, version.Id, version.Fingerprint,
            connection, publication, token);
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(publication.State.Recipe.ExecutablePlanJson!,
            publication.State.Recipe.ExecutablePlanFingerprint!, publication.State.Recipe.RunnerType, publication.State.Recipe.ServiceType);
        var actor = ArtimationRunAdmissionAuthority.Require(authorizer.Context, target, version.AssessmentId, RequiresScript(plan));
        await RequireAssessmentAsync(db, version.AssessmentId, publication.State.Artifact, publication.State.Recipe, token);
        var existing = await db.ArtimationRunScheduleOccurrences.AsNoTracking().SingleOrDefaultAsync(value =>
            value.TargetOrganizationId == target && value.ScheduleVersionId == version.Id && value.EvaluationFromUtc == command.ScheduledForUtc, token);
        if (existing is not null)
        {
            var replay = await VerifyScheduledReplayAsync(db, existing, version, actor, publication, connection, token);
            await authorizer.RequireForCommitAsync(token); await CommitAsync(connection, local, token);
            return replay;
        }
        var dueCursor = root.CursorInitialized ? root.NextOccurrenceUtc :
            ArtimationRunOccurrenceRules.FirstAtOrAfter(ArtimationRunScheduleService.OccurrenceRecurrence(version), version.AnchorUtc);
        if (dueCursor != command.ScheduledForUtc)
            throw new ArtimationRunAdmissionException(409, "artimation.schedule.occurrence.cursor_conflict", "The exact schedule due cursor has changed.");
        var now = ArtimationRunScheduleRules.Microseconds(_scheduleClock.GetUtcNow().UtcDateTime);
        if (command.ScheduledForUtc > now || root.NextEvaluationAtUtc > now)
            throw new ArtimationRunAdmissionException(409, "artimation.schedule.occurrence.not_due", "The schedule cursor is not due.");
        var recurrence = ArtimationRunScheduleService.OccurrenceRecurrence(version);
        var decision = ArtimationRunOccurrenceRules.Decide(recurrence, command.ScheduledForUtc, now);
        var outcome = decision.SkipMisfire ? "SkippedMisfire" :
            await HasScheduledOverlapAsync(db, target, root.Id, version.MaximumConcurrentRuns, token) ? "SkippedOverlap" : "Queued";
        ArtimationRunAdmissionResult? run = null;
        if (outcome == "Queued")
        {
            var manual = ScheduledCommand(version, decision.ScheduledForUtc);
            var policy = ArtimationOrchestrationRules.NormalizePolicy(version.RunnerType, version.MaxAttempts,
                version.RetryBaseDelaySeconds, version.TimeoutSeconds);
            var jobCommand = new CreateArtimationJobCommand(Guid.Empty, manual.IdempotencyKey, policy.MaxAttempts,
                policy.RetryBaseDelaySeconds, policy.TimeoutSeconds, actor)
                { InitialVariablesJson = manual.InitialVariablesJson, SchedulingLimits = manual.SchedulingLimits };
            var runtime = ArtimationJobTenantService.ResolveRuntimeContext(plan, jobCommand);
            if (runtime?.RuntimeContextFingerprint != version.RuntimeContextFingerprint) throw ScheduledConflict();
            var fingerprint = ArtimationRunScheduleOccurrenceFingerprint.Request(
                ComputeManualFingerprint(target, manual, actor, publication.State.Artifact, publication.State.Recipe,
                    connection.State.Descriptor, policy, runtime), root.Id, version.Id, version.Fingerprint, decision.ScheduledForUtc);
            if (await db.ArtimationRunAdmissions.AsNoTracking().AnyAsync(value => value.TargetOrganizationId == target && value.IdempotencyKey == manual.IdempotencyKey, token) ||
                await db.ArtimationJobs.AsNoTracking().AnyAsync(value => value.TargetOrganizationId == target && value.IdempotencyKey == manual.IdempotencyKey, token))
                throw IdempotencyConflict();
            run = await StagePreparedRunAsync(db, target, manual, actor, manual.IdempotencyKey, fingerprint, jobCommand,
                publication.State.Artifact, publication.State.Recipe, connection, new("Scheduled", ScheduleId: root.Id,
                    ScheduleVersionId: version.Id, ScheduleFingerprint: version.Fingerprint, ScheduledForUtc: decision.ScheduledForUtc, CreatedAtUtc: now), token);
        }
        var priorToken = root.ConcurrencyToken;
        root.CursorInitialized = true; root.NextOccurrenceUtc = decision.NextOccurrenceUtc; root.NextEvaluationAtUtc = decision.NextOccurrenceUtc;
        root.ConcurrencyToken = Guid.NewGuid(); root.UpdatedAtUtc = now;
        var occurrence = new ArtimationRunScheduleOccurrence
        {
            TargetOrganizationId = target, ScheduleId = root.Id, ScheduleVersionId = version.Id, ScheduleFingerprint = version.Fingerprint,
            EvaluationFromUtc = decision.EvaluationFromUtc, ScheduledForUtc = decision.ScheduledForUtc, SkippedThroughUtc = decision.SkippedThroughUtc,
            RangeDisposition = decision.RangeDisposition, Outcome = outcome, NextOccurrenceUtc = decision.NextOccurrenceUtc,
            PreviousScheduleConcurrencyToken = priorToken, ResultScheduleConcurrencyToken = root.ConcurrencyToken,
            RequestedByUserId = actor.UserId!.Value, ActorOrganizationId = actor.ActorOrganizationId, AccessPath = actor.AccessPath,
            Designation = actor.Designation, AccessGrantId = actor.AccessGrantId, RunAdmissionId = run?.AdmissionId,
            JobId = run?.Job.Id, ExecutionBindingId = run?.Job.ExecutionBindingId, CreatedAtUtc = now
        };
        occurrence.Fingerprint = ArtimationRunScheduleOccurrenceFingerprint.Compute(occurrence);
        db.ArtimationRunScheduleOccurrences.Add(occurrence);
        // The single write includes Binding, Job, receipt, run audit, immutable occurrence and cursor.
        await db.SaveChangesAsync(token); await authorizer.RequireForCommitAsync(token); await CommitAsync(connection, local, token);
        return new(occurrence.Id, outcome, occurrence.ScheduledForUtc, occurrence.SkippedThroughUtc, occurrence.NextOccurrenceUtc, run, false);
    }

    private static AdmitManualArtimationRunCommand ScheduledCommand(ArtimationRunScheduleVersion version, DateTime dueUtc) =>
        new(version.ArtifactDefinitionId, version.ArtifactDefinitionVersionId, version.ConnectionId, version.ConnectionVersionId,
            version.AssessmentId, ArtimationRunScheduleOccurrenceFingerprint.Key(version.TargetOrganizationId, version.Id, dueUtc),
            version.MaxAttempts, version.RetryBaseDelaySeconds, version.TimeoutSeconds, version.InitialVariablesJson,
            version.SchedulingLimitsJson is null ? null : JsonSerializer.Deserialize<ArtimationSchedulingLimits>(version.SchedulingLimitsJson,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? throw ScheduledConflict());

    private static async Task<bool> HasScheduledOverlapAsync(TenantDbContext db, Guid target, Guid schedule, int maximum, CancellationToken token)
    {
        var terminal = ArtimationJobStates.Terminal.ToArray();
        var settledAttempts = ArtimationAttemptStates.Terminal.Where(value => value != ArtimationAttemptStates.ReviewPending).ToArray();
        var active = from receipt in db.ArtimationRunAdmissions.AsNoTracking()
            join job in db.ArtimationJobs.AsNoTracking() on new { receipt.TargetOrganizationId, Id = receipt.JobId }
                equals new { job.TargetOrganizationId, job.Id }
            where receipt.TargetOrganizationId == target && receipt.OperationKind == "Scheduled" && receipt.ScheduleId == schedule &&
                (!terminal.Contains(job.State) || !job.CompletedAtUtc.HasValue || db.ArtimationJobAttempts.Any(attempt => attempt.JobId == job.Id && (!attempt.CompletedAtUtc.HasValue || !settledAttempts.Contains(attempt.State))) ||
                    db.ArtimationActionInvocations.Any(invocation => invocation.JobId == job.Id && (!invocation.CompletedAtUtc.HasValue ||
                        (invocation.State != ArtimationInvocationStates.Succeeded && invocation.State != ArtimationInvocationStates.Failed))) ||
                    db.ArtimationHumanReviewRequests.Any(review => review.JobId == job.Id &&
                        !db.ArtimationHumanReviewDecisions.Any(decision => decision.RequestId == review.Id)))
            select job.Id;
        return await active.Take(maximum).CountAsync(token) >= maximum;
    }
    private static ArtimationRunAdmissionException ScheduledConflict() => new(409,
        "artimation.schedule.occurrence.invalid", "The occurrence does not match its immutable schedule and execution history.");
}