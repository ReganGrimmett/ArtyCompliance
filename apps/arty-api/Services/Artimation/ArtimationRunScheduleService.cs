using System.Data;
using System.Data.Common;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Arty.Api.Services.Artimation;

/// <summary>Single-target immutable scheduling intent. No timer, occurrence, Job or saved permission authority is created.</summary>
public sealed partial class ArtimationRunScheduleService(IArtimationConnectionExecutionAuthority connectionAuthority,
    IArtimationPublishedRecipeAdmissionResolver recipes, TimeProvider clock)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ArtimationRunScheduleState> CreateAsync(TenantDbContext db, Guid target,
        CreateArtimationRunScheduleCommand command, ActiveSecurityContext current, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = ArtimationRunScheduleAuthority.Require(current, target, command.Draft?.Selection?.AssessmentId, "Create");
        var draft = NormalizeDraft(command.Draft);
        var key = command.Key?.Trim().ToLowerInvariant();
        if (key is null || !Regex.IsMatch(key, "^[a-z][a-z0-9._-]{0,127}$", RegexOptions.CultureInvariant)) throw InvalidRequest();
        RequireIndependent(db);
        return await OwnedAsync(db, async () =>
        {
            await using var connection = await AcquireConnectionAsync(db, target, draft.Selection, null, cancellationToken);
            await using var local = await BeginLegacyAsync(db, connection, cancellationToken);
            await RequireLegacyAsync(db, target, connection, cancellationToken);
            if (await db.ArtimationRunSchedules.AsNoTracking().AnyAsync(value => value.TargetOrganizationId == target && value.Key == key, cancellationToken))
                throw Conflict("artimation.schedule.key_conflict", "The Target Organization already has this schedule key.");
            var now = ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime);
            var schedule = new ArtimationRunSchedule { TargetOrganizationId = target, Key = key, CreatedAtUtc = now, UpdatedAtUtc = now };
            await using var publication = await recipes.AcquireAsync(db, target, draft.Selection.ArtifactDefinitionId,
                draft.Selection.ArtifactDefinitionVersionId, connection, cancellationToken);
            var version = await PrepareVersionAsync(db, schedule, 1, draft, current, actor, "Create", connection, publication, now, current.AssessmentId, cancellationToken);
            StagePublishedCursor(schedule, version);
            db.ArtimationRunSchedules.Add(schedule); db.ArtimationRunScheduleVersions.Add(version);
            AddAudit(db, schedule, version, actor, "Created", now);
            await db.SaveChangesAsync(cancellationToken); await CommitAsync(connection, local, cancellationToken);
            return State(schedule, version);
        });
    }

    public async Task<ArtimationRunScheduleState> PublishVersionAsync(TenantDbContext db, Guid target,
        PublishArtimationRunScheduleVersionCommand command, ActiveSecurityContext current, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = ArtimationRunScheduleAuthority.Require(current, target, command.Draft?.Selection?.AssessmentId, "Publish");
        var draft = NormalizeDraft(command.Draft); RequireIndependent(db);
        return await OwnedAsync(db, async () =>
        {
            // Connection then schedule then publication/assessment: pause and publication wait on this exact root.
            await using var connection = await AcquireConnectionAsync(db, target, draft.Selection, null, cancellationToken);
            await using var local = await BeginLegacyAsync(db, connection, cancellationToken);
            await RequireLegacyAsync(db, target, connection, cancellationToken);
            var schedule = await LockRootAsync(db, target, command.ScheduleId, cancellationToken);
            var previous = await ReadCurrentVersionAsync(db, schedule, current, "Publish", cancellationToken);
            RequireToken(schedule, command.ExpectedConcurrencyToken);
            if (schedule.Status == "Retired") throw Conflict("artimation.schedule.retired", "A retired schedule cannot publish another version.");
            await using var publication = await recipes.AcquireAsync(db, target, draft.Selection.ArtifactDefinitionId,
                draft.Selection.ArtifactDefinitionVersionId, connection, cancellationToken);
            var now = ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime);
            var version = await PrepareVersionAsync(db, schedule, checked(previous.VersionNumber + 1), draft,
                current, actor, "Publish", connection, publication, now, current.AssessmentId, cancellationToken);
            schedule.CurrentVersionNumber = version.VersionNumber; schedule.ConcurrencyToken = Guid.NewGuid(); schedule.UpdatedAtUtc = now;
            StagePublishedCursor(schedule, version);
            db.ArtimationRunScheduleVersions.Add(version); AddAudit(db, schedule, version, actor, "VersionPublished", now);
            await db.SaveChangesAsync(cancellationToken); await CommitAsync(connection, local, cancellationToken);
            return State(schedule, version);
        });
    }

    public async Task<ArtimationRunSchedulePreviewResult> PreviewAsync(TenantDbContext db, Guid target,
        ArtimationRunScheduleDraft draft, ActiveSecurityContext current, DateTime fromUtc, int take = 25,
        CancellationToken cancellationToken = default)
    {
        var actor = ArtimationRunScheduleAuthority.Require(current, target, draft?.Selection?.AssessmentId, "Preview");
        draft = NormalizeDraft(draft); RequireIndependent(db);
        return await OwnedAsync(db, async () =>
        {
            await using var connection = await AcquireConnectionAsync(db, target, draft.Selection, null, cancellationToken);
            await using var local = await BeginLegacyAsync(db, connection, cancellationToken);
            await RequireLegacyAsync(db, target, connection, cancellationToken);
            await using var publication = await recipes.AcquireAsync(db, target, draft.Selection.ArtifactDefinitionId,
                draft.Selection.ArtifactDefinitionVersionId, connection, cancellationToken);
            // Stable preview seal: no random IDs, timestamp or target record is persisted.
            var root = new ArtimationRunSchedule { Id = Guid.Empty, TargetOrganizationId = target };
            var version = await PrepareVersionAsync(db, root, 1, draft, current, actor, "Preview", connection,
                publication, DateTime.UnixEpoch, current.AssessmentId, cancellationToken);
            IReadOnlyList<DateTime> occurrences;
            try { occurrences = ArtimationRunScheduleRules.Preview(draft.Recurrence, fromUtc, take); }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
            { throw InvalidRequest(); }
            await CommitAsync(connection, local, cancellationToken);
            return new ArtimationRunSchedulePreviewResult(version.Fingerprint, draft.Recurrence, occurrences);
        });
    }

    public Task<ArtimationRunScheduleState> PauseAsync(TenantDbContext db, Guid target, ChangeArtimationRunScheduleStatusCommand command,
        ActiveSecurityContext current, CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(db, target, command, current, "Paused", "Pause", cancellationToken);
    public Task<ArtimationRunScheduleState> RetireAsync(TenantDbContext db, Guid target, ChangeArtimationRunScheduleStatusCommand command,
        ActiveSecurityContext current, CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(db, target, command, current, "Retired", "Retire", cancellationToken);

    public async Task<ArtimationRunScheduleState> ResumeAsync(TenantDbContext db, Guid target,
        ChangeArtimationRunScheduleStatusCommand command, ActiveSecurityContext current, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArtimationRunScheduleAuthority.Require(current, target, current.AssessmentId, "Resume"); RequireIndependent(db);
        // Pre-read only identifies exact connection pins. The same version/token is reread under the root fence.
        var initial = await ReadRootAsync(db, target, command.ScheduleId, cancellationToken);
        var selected = await ReadCurrentVersionAsync(db, initial, current, "Resume", cancellationToken);
        return await OwnedAsync(db, async () =>
        {
            await using var connection = await AcquireConnectionAsync(db, target, Selection(selected), selected.ConnectionFingerprint, cancellationToken);
            await using var local = await BeginLegacyAsync(db, connection, cancellationToken);
            await RequireLegacyAsync(db, target, connection, cancellationToken);
            var schedule = await LockRootAsync(db, target, command.ScheduleId, cancellationToken);
            var version = await ReadCurrentVersionAsync(db, schedule, current, "Resume", cancellationToken);
            RequireToken(schedule, command.ExpectedConcurrencyToken);
            if (schedule.Status != "Paused" || version.Id != selected.Id)
                throw Conflict("artimation.schedule.state_conflict", "Only the same pinned paused schedule may resume.");
            await using var publication = await recipes.AcquireAsync(db, target, version.ArtifactDefinitionId,
                version.ArtifactDefinitionVersionId, connection, cancellationToken);
            var actor = ArtimationRunScheduleAuthority.Require(current, target, version.AssessmentId, "Resume");
            // Reconstruct the complete immutable seal with fresh policy, publication and runtime validation.
            var originalActor = new ArtimationActorContext(version.RequestedByUserId, version.ActorOrganizationId,
                target, version.AccessPath, version.Designation, version.AccessGrantId);
            var verified = await PrepareVersionAsync(db, schedule, version.VersionNumber, Draft(version), current,
                originalActor, "Resume", connection, publication, version.CreatedAtUtc, version.AuthorizerAssessmentId, cancellationToken);
            if (verified.Fingerprint != version.Fingerprint) throw InvalidPersisted();
            var now = ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime);
            schedule.Status = "Active"; schedule.ConcurrencyToken = Guid.NewGuid(); schedule.UpdatedAtUtc = now;
            StageStatusCursor(schedule);
            AddAudit(db, schedule, version, actor, "Resumed", now);
            await db.SaveChangesAsync(cancellationToken); await CommitAsync(connection, local, cancellationToken);
            return State(schedule, version);
        });
    }

    private async Task<ArtimationRunScheduleState> ChangeStatusAsync(TenantDbContext db, Guid target,
        ChangeArtimationRunScheduleStatusCommand command, ActiveSecurityContext current, string status, string operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArtimationRunScheduleAuthority.Require(current, target, current.AssessmentId, operation); RequireIndependent(db);
        return await OwnedAsync(db, async () =>
        {
            await using var local = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
            var schedule = await LockRootAsync(db, target, command.ScheduleId, cancellationToken);
            var version = await ReadCurrentVersionAsync(db, schedule, current, operation, cancellationToken);
            var actor = ArtimationRunScheduleAuthority.Require(current, target, version.AssessmentId, operation);
            RequireToken(schedule, command.ExpectedConcurrencyToken);
            if (schedule.Status == "Retired" || schedule.Status == status)
                throw Conflict("artimation.schedule.state_conflict", "The schedule lifecycle does not permit this change.");
            var now = ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime);
            schedule.Status = status; schedule.ConcurrencyToken = Guid.NewGuid(); schedule.UpdatedAtUtc = now;
            StageStatusCursor(schedule);
            AddAudit(db, schedule, version, actor, status == "Paused" ? "Paused" : "Retired", now);
            await db.SaveChangesAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested(); if (local is not null) await local.CommitAsync(cancellationToken);
            return State(schedule, version);
        });
    }

    private async Task<ArtimationRunScheduleVersion> PrepareVersionAsync(TenantDbContext db, ArtimationRunSchedule schedule, int number,
        ArtimationRunScheduleDraft draft, ActiveSecurityContext current, ArtimationActorContext storedActor, string operation,
        ArtimationConnectionAuthorityLease connection, ArtimationPublishedRecipeAdmissionLease publication, DateTime now, Guid? authorizerAssessmentId, CancellationToken cancellationToken)
    {
        var recipe = publication.State.Recipe; var artifact = publication.State.Artifact;
        var state = connection.State;
        if (recipe.ServiceType != state.Descriptor.ServiceType || !recipe.SupportedCloudEnvironments.Contains(state.Draft.CloudEnvironment, StringComparer.Ordinal) ||
            recipe.DestinationHosts.Any(host => !state.Draft.ApprovedHosts.Contains(host, StringComparer.OrdinalIgnoreCase)))
            throw Conflict("artimation.schedule.connection_mismatch", "The pinned Connection does not authorize this Recipe's service, cloud and destinations.");
        await RequireArtifactSelectionAsync(db, schedule.TargetOrganizationId, draft.Selection, artifact, recipe,
            state.Descriptor.ConnectionId, state.Descriptor.ConnectionVersionId, cancellationToken);
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(recipe.ExecutablePlanJson!, recipe.ExecutablePlanFingerprint!, recipe.RunnerType, recipe.ServiceType);
        ArtimationRunScheduleAuthority.Require(current, schedule.TargetOrganizationId, draft.Selection.AssessmentId,
            operation, ArtimationRunAdmissionService.PlanRequiresGovernedScript(plan));
        await ArtimationRunAdmissionService.RequireScheduleAssessmentAsync(db, draft.Selection.AssessmentId, artifact, recipe, cancellationToken);
        var originArtifactId = await ArtifactArtimationOriginAuthority.RequireAsync(db, schedule.TargetOrganizationId, artifact.ArtifactDefinitionId,
            draft.Selection.AssessmentId, cancellationToken, fence: db.Database.IsRelational());
        if (draft.Selection.SelectionArtifactId.HasValue && originArtifactId != draft.Selection.SelectionArtifactId)
            throw ArtifactConfigurationChanged();
        ArtimationJobPolicy policy;
        try { policy = ArtimationOrchestrationRules.NormalizePolicy(recipe.RunnerType, draft.Selection.MaxAttempts,
            draft.Selection.RetryBaseDelaySeconds, draft.Selection.TimeoutSeconds); }
        catch (ArgumentException) { throw InvalidRequest(); }
        var runtime = ArtimationJobTenantService.ResolveRuntimeContext(plan,
            new CreateArtimationJobCommand(Guid.Empty, "schedule-validation", policy.MaxAttempts, policy.RetryBaseDelaySeconds, policy.TimeoutSeconds, storedActor)
            { InitialVariablesJson = draft.Selection.InitialVariablesJson, SchedulingLimits = draft.Selection.SchedulingLimits });
        var recurrence = draft.Recurrence;
        var version = new ArtimationRunScheduleVersion
        {
            TargetOrganizationId = schedule.TargetOrganizationId, ScheduleId = schedule.Id, Schedule = schedule, VersionNumber = number,
            Name = draft.Name, ArtifactDefinitionId = artifact.ArtifactDefinitionId, ArtifactDefinitionVersionId = artifact.Id,
            ArtifactFingerprint = artifact.Fingerprint, ArtimationDefinitionId = recipe.ArtimationDefinitionId,
            ArtimationVersionId = recipe.ArtimationVersionId, RecipeSourceType = recipe.SourceType, RecipeOwnerOrganizationId = recipe.OwnerOrganizationId,
            RecipeFingerprint = recipe.Fingerprint, RunnerType = recipe.RunnerType, ServiceType = recipe.ServiceType, ExecutablePlanFingerprint = recipe.ExecutablePlanFingerprint!,
            ConnectionId = state.Descriptor.ConnectionId, ConnectionVersionId = state.Descriptor.ConnectionVersionId,
            ConnectionFingerprint = state.Descriptor.Fingerprint, AssessmentId = draft.Selection.AssessmentId, AuthorizerAssessmentId = authorizerAssessmentId,
            MaxAttempts = policy.MaxAttempts, RetryBaseDelaySeconds = policy.RetryBaseDelaySeconds, TimeoutSeconds = policy.TimeoutSeconds,
            InitialVariablesJson = runtime?.InitialVariablesJson ?? "{}", SchedulingLimitsJson = runtime?.SchedulingLimitsJson,
            RuntimeContextFingerprint = runtime?.RuntimeContextFingerprint, AnchorUtc = recurrence.AnchorUtc,
            TimeZoneId = recurrence.TimeZoneId, RecurrenceRule = recurrence.RecurrenceRule, EndsAtUtc = recurrence.EndsAtUtc,
            MisfirePolicy = recurrence.MisfirePolicy, MaximumCatchUpOccurrences = recurrence.MaximumCatchUpOccurrences, MisfireGraceSeconds = recurrence.MisfireGraceSeconds,
            OverlapPolicy = recurrence.OverlapPolicy, MaximumConcurrentRuns = recurrence.MaximumConcurrentRuns,
            RequestedByUserId = storedActor.UserId!.Value, ActorOrganizationId = storedActor.ActorOrganizationId,
            AccessPath = storedActor.AccessPath, Designation = storedActor.Designation, AccessGrantId = storedActor.AccessGrantId, CreatedAtUtc = now
        };
        version.Fingerprint = ArtimationRunScheduleFingerprint.Compute(version); return version;
    }

    private static async Task RequireArtifactSelectionAsync(TenantDbContext db, Guid target,
        ArtimationRunScheduleSelection selection, ArtifactDefinitionVersion publication,
        PublishedArtimationRecipeDescriptor recipe, Guid connectionId, Guid connectionVersionId, CancellationToken token)
    {
        if (!selection.SelectionArtifactId.HasValue) return;
        if (!selection.SelectionConfigurationToken.HasValue) throw ArtifactConfigurationChanged();
        var artifactId = selection.SelectionArtifactId.Value;
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM organization_artifact_configurations WHERE \"ArtifactId\" = {artifactId} FOR SHARE", token);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM artifacts WHERE \"Id\" = {artifactId} FOR SHARE", token);
        }
        var artifact = await db.Artifacts.AsNoTracking().SingleOrDefaultAsync(value => value.Id == artifactId &&
            value.OwnerOrganizationId == target && value.OwnershipKind == "Organization" && !value.IsArchived && !value.IsDeleted &&
            value.CollectionMethod == "Automatic" && value.PublicationState != "PendingApproval", token);
        var configuration = artifact is null ? null : await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(value =>
            value.ArtifactId == artifactId && value.TargetOrganizationId == target, token);
        if (artifact is null || configuration is null || configuration.ConcurrencyToken != selection.SelectionConfigurationToken ||
            artifact.ArtifactDefinitionId != publication.ArtifactDefinitionId || artifact.ArtifactDefinitionVersionId != publication.Id ||
            configuration.ArtimationDefinitionId != recipe.ArtimationDefinitionId || configuration.ArtimationVersionId != recipe.ArtimationVersionId)
            throw ArtifactConfigurationChanged();
        var resolved = await ArtifactExecutionConnectionResolver.ResolveAsync(db, target, configuration.IntegrationConnectionId,
            recipe.ServiceType, recipe.SupportedCloudEnvironments, recipe.DestinationHosts, token, exactHosts: false);
        if (resolved.ConnectionId != connectionId || resolved.VersionId != connectionVersionId) throw ArtifactConfigurationChanged();
    }

    private Task<ArtimationConnectionAuthorityLease> AcquireConnectionAsync(TenantDbContext db, Guid target,
        ArtimationRunScheduleSelection selection, string? expected, CancellationToken token) =>
        connectionAuthority.AcquireAsync(db, target, selection.ConnectionId, selection.ConnectionVersionId, expected, token);
    private static async Task<IDbContextTransaction?> BeginLegacyAsync(TenantDbContext db, ArtimationConnectionAuthorityLease lease, CancellationToken token)
    {
        // Legacy None-auth still requires an owned target transaction for all destination and publication lifecycle locks.
        return !lease.OwnsTenantTransaction && db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token) : null;
    }

    private async Task RequireLegacyAsync(TenantDbContext db, Guid target, ArtimationConnectionAuthorityLease lease, CancellationToken token)
    {
        if (lease.OwnsTenantTransaction) return;
        await ArtimationRunAdmissionFences.LockAsync<ArtimationConnection>(db, lease.State.Descriptor.ConnectionId, token);
        await connectionAuthority.RequireAsync(db, target, lease.State.Descriptor.ConnectionId, lease.State.Descriptor.ConnectionVersionId,
            lease.State.Descriptor.Fingerprint, token);
    }
    private static async Task CommitAsync(ArtimationConnectionAuthorityLease lease, IDbContextTransaction? local, CancellationToken token)
    {
        token.ThrowIfCancellationRequested(); if (local is not null) await local.CommitAsync(token); await lease.CommitAsync(token);
    }
    private static void AddAudit(TenantDbContext db, ArtimationRunSchedule schedule, ArtimationRunScheduleVersion version,
        ArtimationActorContext actor, string eventType, DateTime now) => db.ArtimationRunScheduleAudits.Add(new()
        {
            TargetOrganizationId = schedule.TargetOrganizationId, ScheduleId = schedule.Id, Schedule = schedule, ScheduleVersionId = version.Id,
            EventType = eventType, UserId = actor.UserId!.Value, ActorOrganizationId = actor.ActorOrganizationId,
            AccessPath = actor.AccessPath, Designation = actor.Designation, AccessGrantId = actor.AccessGrantId, OccurredAtUtc = now,
            Fingerprint = version.Fingerprint
        });
    private static ArtimationRunScheduleDraft NormalizeDraft(ArtimationRunScheduleDraft? draft)
    {
        if (draft?.Selection is null || string.IsNullOrWhiteSpace(draft.Name) || draft.Name.Length > 250 ||
            draft.Selection.ArtifactDefinitionId == Guid.Empty || draft.Selection.ArtifactDefinitionVersionId == Guid.Empty ||
            draft.Selection.ConnectionId == Guid.Empty || draft.Selection.ConnectionVersionId == Guid.Empty ||
            draft.Selection.InitialVariablesJson is null || draft.Selection.InitialVariablesJson.Length > 1048576) throw InvalidRequest();
        try { return draft with { Name = draft.Name.Trim(), Recurrence = ArtimationRunScheduleRules.Normalize(draft.Recurrence) }; }
        catch (ArgumentException) { throw InvalidRequest(); }
    }
    private static void RequireIndependent(TenantDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (db.ChangeTracker.HasChanges()) throw Conflict("artimation.schedule.unit_of_work_dirty", "Schedule mutation and preview require a clean independent tenant unit of work.");
        ArtimationRunAdmissionFences.RequireProvider(db);
        if (db.Database.IsRelational() && db.Database.CurrentTransaction is not null)
            throw Conflict("artimation.schedule.transaction_conflict", "Schedule mutation and preview require an independently owned tenant transaction.");
    }
    private static async Task<T> OwnedAsync<T>(TenantDbContext db, Func<Task<T>> action)
    {
        try { return await action(); }
        catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); throw Conflict("artimation.schedule.concurrency_conflict", "The schedule changed concurrently."); }
        catch (DbUpdateException exception) when (IsTargetKeyConflict(db, exception))
        { db.ChangeTracker.Clear(); throw Conflict("artimation.schedule.key_conflict", "The Target Organization already has this schedule key."); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); throw Conflict("artimation.schedule.persistence_conflict", "Schedule persistence conflicts with immutable Target records."); }
        catch (DbException) { db.ChangeTracker.Clear(); throw new ArtimationRunScheduleException(503, "artimation.schedule.authority_unavailable", "Schedule authority is temporarily unavailable."); }
        catch { db.ChangeTracker.Clear(); throw; }
    }
    private static bool IsTargetKeyConflict(TenantDbContext db, DbUpdateException exception)
    {
        if (exception.InnerException is not PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres) return false;
        var index = db.Model.FindEntityType(typeof(ArtimationRunSchedule))?.GetIndexes().SingleOrDefault(value => value.IsUnique &&
            value.Properties.Select(property => property.Name).SequenceEqual(new[] { "TargetOrganizationId", "Key" }));
        return index is not null && postgres.ConstraintName == index.GetDatabaseName();
    }
    private static void RequireToken(ArtimationRunSchedule schedule, Guid expected)
    {
        if (expected == Guid.Empty || schedule.ConcurrencyToken != expected)
            throw Conflict("artimation.schedule.concurrency_conflict", "The schedule changed concurrently.");
    }
    private static ArtimationRunScheduleException InvalidRequest() => new(400, "artimation.schedule.request.invalid", "The exact schedule selections or bounded policy inputs are invalid.");
    private static ArtimationRunScheduleException InvalidPersisted() => new(409, "artimation.schedule.immutable_policy_invalid", "The stored schedule publication does not match its immutable policy seal.");
    private static ArtimationRunScheduleException ArtifactConfigurationChanged() => new(409,
        "artimation.schedule.artifact_configuration_changed",
        "The Artifact's saved automation settings changed. Reload Schedule settings before retrying.");
    private static ArtimationRunScheduleException Conflict(string code, string message) => new(409, code, message);
}
