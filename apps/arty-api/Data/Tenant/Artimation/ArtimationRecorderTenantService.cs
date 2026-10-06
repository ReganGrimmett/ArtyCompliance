using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationRecordingState(
    Guid SessionId, string State, Guid ConcurrencyToken, int ActionCount,
    ArtimationRecordingContext Context, ArtimationRecordingSnapshot Snapshot, string? CompiledRecipeJson, bool LiveRequested = false);

public sealed record StartArtimationRecordingCommand(
    Guid RequestId, Guid RecipeDefinitionId, Guid ExpectedRecipeConcurrencyToken,
    Guid? ConnectionId, Guid? ConnectionVersionId, ArtimationActorContext Actor);

public sealed partial class ArtimationRecorderTenantService
{
    private readonly TenantDbContext _db;
    private readonly TimeProvider _clock;
    public ArtimationRecorderTenantService(TenantDbContext db, TimeProvider? clock = null)
    {
        _db = db;
        _clock = clock ?? TimeProvider.System;
    }
    private DateTime Now
    {
        get
        {
            var value = _clock.GetUtcNow().UtcDateTime;
            return new DateTime(value.Ticks - value.Ticks % 10, DateTimeKind.Utc);
        }
    }

    public async Task<ArtimationRecordingState> StartAsync(
        StartArtimationRecordingCommand command, CancellationToken cancellationToken = default)
    {
        if (command.RequestId == Guid.Empty || command.ExpectedRecipeConcurrencyToken == Guid.Empty) throw Invalid();
        var definition = await RequireOwnerAsync(command.RecipeDefinitionId, command.Actor, true, cancellationToken);
        if (definition.ConcurrencyToken != command.ExpectedRecipeConcurrencyToken) throw Concurrency();
        var draft = string.IsNullOrWhiteSpace(definition.DraftRecipeJson) ? null :
            JsonSerializer.Deserialize<ArtimationRecipeDraft>(definition.DraftRecipeJson, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Guid connectionId;
        Guid connectionVersionId;
        if (!command.ConnectionId.HasValue && !command.ConnectionVersionId.HasValue)
        {
            if (draft is null || draft.RunnerType != ArtimationRunnerTypes.Web) throw Invalid();
            (connectionId, connectionVersionId) = await ArtifactExecutionConnectionResolver.ResolveAsync(_db,
                command.Actor.TargetOrganizationId, configured: null, draft.ServiceType,
                draft.SupportedCloudEnvironments, draft.DestinationHosts, cancellationToken);
        }
        else if (command.ConnectionId is { } requestedConnectionId && requestedConnectionId != Guid.Empty &&
                 command.ConnectionVersionId is { } requestedVersionId && requestedVersionId != Guid.Empty)
            (connectionId, connectionVersionId) = (requestedConnectionId, requestedVersionId);
        else throw Invalid();
        var version = await RequireConnectionAsync(connectionId, connectionVersionId,
            command.Actor.TargetOrganizationId, cancellationToken);
        if (draft is not null && (draft.RunnerType != ArtimationRunnerTypes.Web ||
            draft.ServiceType != version.Connection.ServiceType ||
            !draft.SupportedCloudEnvironments.Contains(version.CloudEnvironment, StringComparer.Ordinal) ||
            !Arty.Application.Artimation.Web.WebRunnerRules.NormalizeAllowedHosts(draft.DestinationHosts).SetEquals(
                Arty.Application.Artimation.Web.WebRunnerRules.NormalizeAllowedHosts(ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedHostsJson)))))
            throw Invalid();
        var existing = await _db.ArtimationRecordingSessions.SingleOrDefaultAsync(
            value => value.Id == command.RequestId, cancellationToken);
        if (existing is not null)
        {
            if (existing.OwnerOrganizationId != command.Actor.TargetOrganizationId ||
                existing.ActorUserId != command.Actor.UserId || existing.RecipeDefinitionId != definition.Id ||
                existing.ConnectionId != version.ArtimationConnectionId || existing.ConnectionVersionId != version.Id ||
                existing.DraftConcurrencyToken != command.ExpectedRecipeConcurrencyToken)
                throw Invalid();
            return State(existing);
        }
        var active = await _db.ArtimationRecordingSessions.Where(value =>
            value.RecipeDefinitionId == definition.Id && value.ActorUserId == command.Actor.UserId &&
            value.State == "Recording").ToArrayAsync(cancellationToken);
        foreach (var previous in active)
        {
            if (previous.ExpiresAtUtc > Now) throw Concurrency();
            var snapshot = ReadSnapshot(previous);
            snapshot = snapshot with { Stopped = true, ConcurrencyToken = Guid.NewGuid() };
            StoreSnapshot(previous, snapshot);
            previous.State = "Cancelled";
            Audit(previous, command.Actor, "artimation.recording.expired");
        }
        // Persist expired terminal transitions before inserting a replacement. This
        // avoids provider-dependent ordering against the active-session unique index.
        // A later admission failure still leaves an accurate, audited expiry cleanup.
        if (active.Length > 0) await SaveAsync(cancellationToken);
        var now = Now;
        var context = new ArtimationRecordingContext(command.RequestId, command.Actor.UserId!.Value,
            command.Actor.ActorOrganizationId, command.Actor.TargetOrganizationId, command.Actor.TargetOrganizationId,
            definition.Id, definition.ConcurrencyToken, version.ArtimationConnectionId, version.Id, version.Fingerprint,
            version.Connection.ServiceType, version.CloudEnvironment,
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedHostsJson), now, now.AddMinutes(15));
        var recording = new ArtimationVisualRecordingSession(context, _clock);
        var row = new ArtimationRecordingSession
        {
            Id = context.SessionId, OwnerOrganizationId = context.TargetOrganizationId, ActorUserId = context.ActorUserId,
            RecipeDefinitionId = context.RecipeDefinitionId, ConnectionId = context.ConnectionId,
            ConnectionVersionId = context.ConnectionVersionId, DraftConcurrencyToken = context.DraftConcurrencyToken,
            ContextJson = JsonSerializer.Serialize(context), ContextFingerprint = ArtimationFingerprint.ComputeObject(context),
            CreatedAtUtc = now, UpdatedAtUtc = now, ExpiresAtUtc = context.ExpiresAtUtc
        };
        StoreSnapshot(row, recording.Snapshot());
        _db.ArtimationRecordingSessions.Add(row);
        Fence(definition, version.Connection);
        Audit(row, command.Actor, "artimation.recording.started");
        await SaveAsync(cancellationToken);
        return State(row);
    }

    public async Task<ArtimationRecordingState> GetAsync(
        Guid sessionId, ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        var row = await RequireSessionAsync(sessionId, actor, cancellationToken);
        await RequireOwnerAsync(row.RecipeDefinitionId, actor, false, cancellationToken);
        return State(row);
    }

    public async Task<ArtimationRecordingState> AppendAsync(
        Guid sessionId, Guid expectedToken, ArtimationRecordedAction action, ArtimationActorContext actor,
        CancellationToken cancellationToken = default)
    {
        var (row, definition, version) = await RequireMutableAsync(sessionId, actor, cancellationToken);
        var snapshot = ReadSnapshot(row);
        var recording = ArtimationVisualRecordingSession.Restore(snapshot, _clock);
        if (row.LiveRequested && !_liveObservation) throw Invalid();
        var receipt = recording.Append(snapshot.Context, expectedToken, action);
        if (snapshot.Entries.Any(value => value.Receipt.ClientEventId == receipt.ClientEventId)) return State(row);
        StoreSnapshot(row, recording.Snapshot());
        Fence(definition, version.Connection);
        Audit(row, actor, "artimation.recording.action_recorded", receipt.EventFingerprint);
        if (!_liveObservation) await SaveAsync(cancellationToken);
        return State(row);
    }

    public async Task<ArtimationRecordingState> CompleteAsync(
        Guid sessionId, Guid expectedToken, ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        var (row, definition, version) = await RequireMutableAsync(sessionId, actor, cancellationToken);
        var snapshot = ReadSnapshot(row);
        var recording = ArtimationVisualRecordingSession.Restore(snapshot, _clock);
        var images = await _db.ArtimationReferenceImages.AsNoTracking().Where(value =>
            value.RecordingSessionId == row.Id && value.RecipeDefinitionId == row.RecipeDefinitionId &&
            value.OwnerOrganizationId == row.OwnerOrganizationId).ToArrayAsync(cancellationToken);
        if (images.Any(value => value.State is "Created" or "Uploading" or "Completing"))
            throw new ArtimationPolicyException("artimation.recording.reference_images.pending",
                "Complete or abort pending reference image uploads before completing this recording.");
        if (await _db.Set<Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand>().AnyAsync(x => x.SessionId == sessionId && x.State != "Succeeded", cancellationToken)) throw Invalid();
        var graph = recording.StopAndCompile(snapshot.Context, expectedToken);
        var references = images.Where(value => value.State == "Ready")
            .GroupBy(value => value.NodeId, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(value => value.CaptureOrdinal).First())
            .Select(ArtimationReferenceImageTenantService.Version).OrderBy(value => value.NodeId, StringComparer.Ordinal).ToArray();
        if (references.Length > 0)
        {
            var root = System.Text.Json.Nodes.JsonNode.Parse(graph)!.AsObject();
            root["referenceImages"] = JsonSerializer.SerializeToNode(references.Select(value => new
            {
                nodeId = value.NodeId, imageVersionId = value.ImageVersionId,
                sha256 = value.Sha256Hex, fingerprint = value.Fingerprint
            }));
            graph = ArtimationFingerprint.CanonicalizeJson(root.ToJsonString());
            var compiled = ArtimationWorkflowCompiler.CompileForPublication(
                ArtimationWorkflowSchemaVersions.Graph, graph, ArtimationRunnerTypes.Web, snapshot.Context.ServiceType);
            _ = ArtimationRecipeReferenceImageRules.Parse(graph, compiled.Plan);
        }
        row.CompiledRecipeJson = graph;
        row.State = "Completed";
        StoreSnapshot(row, recording.Snapshot() with { CompiledRecipeFingerprint = GraphFingerprint(graph) });
        Fence(definition, version.Connection);
        await ClearLivePrivateAsync(row.Id, cancellationToken);
        Audit(row, actor, "artimation.recording.completed");
        await SaveAsync(cancellationToken);
        return State(row);
    }

    public async Task<ArtimationRecordingState> CancelAsync(
        Guid sessionId, Guid expectedToken, ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        var row = await RequireSessionAsync(sessionId, actor, cancellationToken);
        var definition = await RequireOwnerAsync(row.RecipeDefinitionId, actor, false, cancellationToken);
        if (row.State != "Recording" || expectedToken == Guid.Empty || row.ConcurrencyToken != expectedToken)
            throw Concurrency();
        var snapshot = ReadSnapshot(row);
        // Cancellation remains available after draft changes, revocation or expiry.
        StoreSnapshot(row, snapshot with { Stopped = true, ConcurrencyToken = Guid.NewGuid() });
        row.State = "Cancelled";
        _db.Entry(definition).Property<Guid>("RecordingFenceToken").CurrentValue = Guid.NewGuid();
        await ClearLivePrivateAsync(row.Id, cancellationToken);
        Audit(row, actor, "artimation.recording.cancelled");
        await SaveAsync(cancellationToken);
        return State(row);
    }

    internal async Task<(ArtimationRecordingContext Context, ArtimationDefinition Definition, ArtimationConnection Connection)>
        ValidateReferenceCaptureAsync(Guid sessionId, Guid expectedToken, string nodeId,
            ArtimationActorContext actor, CancellationToken cancellationToken)
    {
        var (row, definition, version) = await RequireMutableAsync(sessionId, actor, cancellationToken);
        var snapshot = ReadSnapshot(row);
        if (expectedToken == Guid.Empty || row.ConcurrencyToken != expectedToken ||
            !snapshot.Entries.Any(value => value.Receipt.NodeId == nodeId))
            throw Invalid();
        return (snapshot.Context, definition, version.Connection);
    }

    private async Task<(ArtimationRecordingSession, ArtimationDefinition, ArtimationConnectionVersion)> RequireMutableAsync(
        Guid sessionId, ArtimationActorContext actor, CancellationToken cancellationToken)
    {
        var row = await RequireSessionAsync(sessionId, actor, cancellationToken);
        if (row.State != "Recording" || row.ExpiresAtUtc <= Now) throw Invalid();
        var definition = await RequireOwnerAsync(row.RecipeDefinitionId, actor, true, cancellationToken);
        if (row.DraftConcurrencyToken != definition.ConcurrencyToken) throw Concurrency();
        var version = await RequireConnectionAsync(row.ConnectionId, row.ConnectionVersionId, row.OwnerOrganizationId, cancellationToken);
        var snapshot = ReadSnapshot(row);
        if (snapshot.Context.ConnectionFingerprint != version.Fingerprint ||
            snapshot.Context.RecipeDefinitionId != definition.Id ||
            snapshot.Context.DraftConcurrencyToken != definition.ConcurrencyToken)
            throw Invalid();
        return (row, definition, version);
    }

    private async Task<ArtimationRecordingSession> RequireSessionAsync(
        Guid sessionId, ArtimationActorContext actor, CancellationToken cancellationToken)
    {
        RequireActor(actor);
        return await _db.ArtimationRecordingSessions.SingleOrDefaultAsync(value => value.Id == sessionId &&
            value.OwnerOrganizationId == actor.TargetOrganizationId && value.ActorUserId == actor.UserId,
            cancellationToken) ?? throw new ArtimationNotFoundException("Recorder session is unavailable in this owner/user context.");
    }

    private async Task<ArtimationDefinition> RequireOwnerAsync(
        Guid definitionId, ArtimationActorContext actor, bool writable, CancellationToken cancellationToken)
    {
        RequireActor(actor);
        var definition = await _db.ArtimationDefinitions.SingleOrDefaultAsync(value => value.Id == definitionId &&
            value.OwnerOrganizationId == actor.TargetOrganizationId, cancellationToken) ??
            throw new ArtimationNotFoundException("Recipe is unavailable in this owner context.");
        if (definition.SourceType == ArtimationRecipeSourceTypes.Arty ||
            writable && definition.Status == ArtimationLifecycleStatuses.Retired) throw Invalid();
        return definition;
    }

    private async Task<ArtimationConnectionVersion> RequireConnectionAsync(
        Guid connectionId, Guid versionId, Guid targetId, CancellationToken cancellationToken)
    {
        var version = await _db.ArtimationConnectionVersions.Include(value => value.Connection)
            .SingleOrDefaultAsync(value => value.Id == versionId && value.ArtimationConnectionId == connectionId,
                cancellationToken) ?? throw Invalid();
        if (version.Connection.TargetOrganizationId != targetId ||
            version.Connection.Status != ArtimationConnectionStatuses.Active ||
            version.Connection.CurrentPublishedVersionNumber != version.VersionNumber) throw Invalid();
        var draft = ArtimationGovernanceRules.NormalizeConnectionDraft(version.Connection.ServiceType, new(
            version.CloudEnvironment, version.AuthenticationMode, version.CredentialReference,
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedHostsJson),
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedScopesJson),
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedFileRootsJson),
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedRegistryRootsJson), version.MetadataJson));
        if (ArtimationFingerprint.ComputeConnection(version.Connection.ServiceType, draft) != version.Fingerprint)
            throw Invalid();
        return version;
    }

    private void Fence(ArtimationDefinition definition, ArtimationConnection connection)
    {
        _db.Entry(definition).Property<Guid>("RecordingFenceToken").CurrentValue = Guid.NewGuid();
        connection.ConcurrencyToken = Guid.NewGuid();
    }

    private static void RequireActor(ArtimationActorContext actor)
    {
        if (!actor.UserId.HasValue || actor.UserId == Guid.Empty) throw Invalid();
        ArtimationGovernanceRules.ValidateDirectOwnerActor(actor, actor.TargetOrganizationId);
    }

    private ArtimationRecordingSnapshot ReadSnapshot(ArtimationRecordingSession row)
    {
        ArtimationRecordingContext context;
        ArtimationRecordingSnapshot snapshot;
        try
        {
            context = JsonSerializer.Deserialize<ArtimationRecordingContext>(row.ContextJson) ?? throw Invalid();
            snapshot = JsonSerializer.Deserialize<ArtimationRecordingSnapshot>(row.SnapshotJson) ?? throw Invalid();
        }
        catch (JsonException) { throw Invalid(); }
        // Historical reads remain available after expiry but retain the full
        // immutable owner/actor/time/host contract issued at admission.
        ArtimationRecordingRules.ValidateContext(context, context.CreatedAtUtc);
        if (snapshot.Context is null || snapshot.Entries is null || context.AllowedHosts is null ||
            ArtimationFingerprint.ComputeObject(context) != row.ContextFingerprint ||
            ArtimationFingerprint.ComputeObject(snapshot.Context) != row.ContextFingerprint ||
            ArtimationFingerprint.ComputeObject(snapshot) != row.SnapshotFingerprint ||
            snapshot.ConcurrencyToken != row.ConcurrencyToken || context.SessionId != row.Id ||
            context.TargetOrganizationId != row.OwnerOrganizationId || context.ActorUserId != row.ActorUserId ||
            context.RecipeDefinitionId != row.RecipeDefinitionId || context.ConnectionId != row.ConnectionId ||
            context.ConnectionVersionId != row.ConnectionVersionId || context.DraftConcurrencyToken != row.DraftConcurrencyToken ||
            context.CreatedAtUtc != row.CreatedAtUtc || context.ExpiresAtUtc != row.ExpiresAtUtc ||
            snapshot.Stopped != (row.State != "Recording") ||
            (row.State == "Completed" ? row.CompiledRecipeJson is null ||
                GraphFingerprint(row.CompiledRecipeJson) != snapshot.CompiledRecipeFingerprint :
                row.CompiledRecipeJson is not null || snapshot.CompiledRecipeFingerprint is not null))
            throw Invalid();
        return snapshot;
    }

    private static string GraphFingerprint(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return ArtimationFingerprint.ComputeObject(document.RootElement);
        }
        catch (JsonException) { throw Invalid(); }
    }

    private void StoreSnapshot(ArtimationRecordingSession row, ArtimationRecordingSnapshot snapshot)
    {
        row.SnapshotJson = JsonSerializer.Serialize(snapshot);
        row.SnapshotFingerprint = ArtimationFingerprint.ComputeObject(snapshot);
        row.ConcurrencyToken = snapshot.ConcurrencyToken;
        row.UpdatedAtUtc = Now;
    }

    private ArtimationRecordingState State(ArtimationRecordingSession row)
    {
        var snapshot = ReadSnapshot(row);
        return new(row.Id, row.State == "Recording" && row.ExpiresAtUtc <= Now ? "Expired" : row.State,
            row.ConcurrencyToken, snapshot.Entries.Count, snapshot.Context, snapshot,
            row.CompiledRecipeJson is null ? null : ArtimationFingerprint.CanonicalizeJson(row.CompiledRecipeJson), row.LiveRequested);
    }

    private void Audit(ArtimationRecordingSession row, ArtimationActorContext actor, string eventType, string? eventFingerprint = null) =>
        _db.ArtimationAuditEvents.Add(new()
        {
            EventType = eventType, ArtimationDefinitionId = row.RecipeDefinitionId,
            ConnectionId = row.ConnectionId, ConnectionVersionId = row.ConnectionVersionId,
            UserId = actor.UserId, ActorOrganizationId = actor.ActorOrganizationId,
            TargetOrganizationId = actor.TargetOrganizationId, AccessPath = actor.AccessPath,
            MetadataJson = JsonSerializer.Serialize(new { SessionId = row.Id, row.State, EventFingerprint = eventFingerprint }),
            OccurredAtUtc = Now
        });

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try { await _db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            throw Concurrency();
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();
            throw Concurrency();
        }
    }

    private static ArtimationValidationException Invalid() =>
        new("artimation.recording.admission_invalid", "Recorder owner, draft, Connection or persisted state is invalid or unavailable.");
    private static ArtimationConcurrencyException Concurrency() => new("Recorder or Recipe state changed; reload before continuing.");
}
