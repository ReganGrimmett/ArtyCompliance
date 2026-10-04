using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationReferenceImageState(
    Guid ImageVersionId, string State, Guid ConcurrencyToken, DateTime ExpiresAtUtc,
    ArtimationReferenceImageVersion Version);

public sealed class ArtimationReferenceImageTenantService(
    TenantDbContext db, IArtifactObjectStorageBindingSessionFactory storageFactory, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private DateTime Now
    {
        get { var value = _clock.GetUtcNow().UtcDateTime; return new(value.Ticks - value.Ticks % 10, DateTimeKind.Utc); }
    }

    public async Task<ArtimationReferenceImageState> AdmitAsync(Guid recipeId, Guid recordingSessionId,
        Guid requestId, Guid expectedRecordingToken, string nodeId, byte[] png, ArtimationActorContext actor,
        CancellationToken cancellationToken = default)
    {
        RequireActor(actor);
        if (requestId == Guid.Empty || png is null) throw Invalid();
        _ = ArtimationReferenceImageRules.ValidatePng(png);
        var recipe = await RequireRecipeAsync(recipeId, actor, true, cancellationToken);
        var existing = await db.ArtimationReferenceImages.SingleOrDefaultAsync(value =>
            value.OwnerOrganizationId == actor.TargetOrganizationId && value.RecipeDefinitionId == recipeId &&
            value.RequestId == requestId, cancellationToken);
        if (existing is not null)
        {
            _ = Version(existing);
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)).ToLowerInvariant();
            if (existing.CreatedByUserId != actor.UserId || existing.RecordingSessionId != recordingSessionId ||
                existing.NodeId != nodeId || existing.Bytes != png.Length || existing.Sha256 != hash)
                throw Invalid();
            if (existing.State == "Created") await BeginStorageAsync(existing, cancellationToken);
            return State(existing);
        }
        var admission = await new ArtimationRecorderTenantService(db, _clock).ValidateReferenceCaptureAsync(
            recordingSessionId, expectedRecordingToken, nodeId, actor, cancellationToken);
        if (admission.Context.RecipeDefinitionId != recipeId || admission.Definition.Id != recipe.Id) throw Invalid();
        var captureCount = await db.ArtimationReferenceImages.CountAsync(value => value.RecordingSessionId == recordingSessionId,
            cancellationToken);
        if (captureCount >= ArtimationRecordingRules.MaximumActions) throw Invalid();
        var payload = ArtimationReferenceImageRules.Create(admission.Context, nodeId, png, Now);
        var storage = await storageFactory.OpenCurrentAsync(actor.TargetOrganizationId, cancellationToken);
        RequireStorage(storage, actor.TargetOrganizationId);
        var row = new ArtimationReferenceImageAsset
        {
            Id = payload.Version.ImageVersionId, RequestId = requestId, OwnerOrganizationId = actor.TargetOrganizationId,
            RecipeDefinitionId = recipeId, RecordingSessionId = recordingSessionId, CreatedByUserId = actor.UserId!.Value,
            CaptureOrdinal = captureCount + 1, NodeId = nodeId, VersionJson = JsonSerializer.Serialize(payload.Version), VersionFingerprint = payload.Version.Fingerprint,
            Bytes = payload.Version.Bytes, Sha256 = payload.Version.Sha256Hex, Width = payload.Version.Width, Height = payload.Version.Height,
            StorageBindingId = storage.BindingId, StorageBindingFingerprint = storage.BindingFingerprint,
            StorageObjectKey = $"quarantine/{actor.TargetOrganizationId:N}/reference-images/{recipeId:N}/{requestId:N}/{payload.Version.ImageVersionId:N}",
            CreatedAtUtc = payload.Version.CapturedAtUtc, ExpiresAtUtc = admission.Context.ExpiresAtUtc
        };
        db.ArtimationReferenceImages.Add(row);
        db.Entry(recipe).Property<Guid>("RecordingFenceToken").CurrentValue = Guid.NewGuid();
        admission.Connection.ConcurrencyToken = Guid.NewGuid();
        Audit(row, actor, "artimation.reference_image.admitted");
        await SaveAsync(cancellationToken);
        // The immutable admission is durable before external I/O. A lost response
        // or process crash can resume the same opaque provider upload identity.
        await BeginStorageAsync(row, cancellationToken);
        return State(row);
    }

    public async Task<ArtimationReferenceImageState> GetAsync(Guid recipeId, Guid imageId,
        ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        await RequireRecipeAsync(recipeId, actor, false, cancellationToken);
        return State(await RequireAssetAsync(recipeId, imageId, actor, false, cancellationToken));
    }

    public async Task<IReadOnlyList<ArtimationReferenceImageState>> ListAsync(Guid recipeId,
        ArtimationActorContext actor, int skip = 0, int take = 50, CancellationToken cancellationToken = default)
    {
        await RequireRecipeAsync(recipeId, actor, false, cancellationToken);
        if (skip < 0 || take is < 1 or > 100) throw Invalid();
        var rows = await db.ArtimationReferenceImages.AsNoTracking().Where(value =>
            value.OwnerOrganizationId == actor.TargetOrganizationId && value.RecipeDefinitionId == recipeId &&
            (value.State == "Ready" || value.CreatedByUserId == actor.UserId))
            .OrderByDescending(value => value.CreatedAtUtc).ThenBy(value => value.Id)
            .Skip(skip).Take(take).ToArrayAsync(cancellationToken);
        return rows.Select(State).ToArray();
    }

    public async Task<ArtifactObjectStoragePartDestination> AuthorizeUploadAsync(Guid recipeId, Guid imageId,
        Guid expectedToken, ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        await RequireRecipeAsync(recipeId, actor, true, cancellationToken);
        var row = await RequireAssetAsync(recipeId, imageId, actor, true, cancellationToken);
        RequireUploadable(row, expectedToken, "Uploading");
        var storage = await OpenStorageAsync(row, cancellationToken);
        return await storage.Storage.AuthorizePartAsync(new(row.OwnerOrganizationId, row.Id,
            row.ProviderSessionId!, row.StorageObjectKey, 1, row.Bytes), cancellationToken);
    }

    public async Task<ArtimationReferenceImageState> CompleteAsync(Guid recipeId, Guid imageId,
        Guid expectedToken, string providerETag, ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        await RequireRecipeAsync(recipeId, actor, true, cancellationToken);
        var row = await RequireAssetAsync(recipeId, imageId, actor, true, cancellationToken);
        if (!Opaque(providerETag, 1024)) throw Invalid();
        if (row.State == "Ready")
        {
            if (row.ProviderETag != providerETag) throw Invalid();
            return State(row);
        }
        RequireUploadable(row, expectedToken, "Uploading", "Completing");
        if (row.ProviderETag is not null && row.ProviderETag != providerETag) throw Invalid();
        if (row.State == "Uploading")
        {
            row.ProviderETag = providerETag;
            row.State = "Completing";
            row.ConcurrencyToken = Guid.NewGuid();
            await SaveAsync(cancellationToken);
        }
        var storage = await OpenStorageAsync(row, cancellationToken);
        var stored = await storage.Storage.CompleteAsync(new(row.OwnerOrganizationId, row.Id,
            row.ProviderSessionId!, row.StorageObjectKey, [new(1, row.Bytes, row.Sha256, row.ProviderETag!)]),
            cancellationToken);
        if (stored.StorageObjectKey != row.StorageObjectKey || stored.Bytes != row.Bytes ||
            !string.Equals(stored.Sha256, row.Sha256, StringComparison.OrdinalIgnoreCase) ||
            stored.ObjectVersion is not null && !Opaque(stored.ObjectVersion, 1024) || row.ExpiresAtUtc <= Now)
            throw Invalid();
        row.ObjectVersion = stored.ObjectVersion;
        row.State = "Ready";
        row.CompletedAtUtc = Now;
        row.ConcurrencyToken = Guid.NewGuid();
        Audit(row, actor, "artimation.reference_image.ready");
        await SaveAsync(cancellationToken);
        return State(row);
    }

    public async Task<ArtimationReferenceImageState> AbortAsync(Guid recipeId, Guid imageId,
        Guid expectedToken, ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        await RequireRecipeAsync(recipeId, actor, false, cancellationToken);
        var row = await RequireAssetAsync(recipeId, imageId, actor, true, cancellationToken);
        if (row.State == "Ready" || row.State != "Aborted" && (expectedToken == Guid.Empty || row.ConcurrencyToken != expectedToken)) throw Concurrency();
        // Persist the abort fence before remote cleanup so a concurrent/lost
        // completion cannot release this object. Provider abort is idempotent.
        if (row.State != "Aborted")
        {
            row.State = "Aborted";
            row.ConcurrencyToken = Guid.NewGuid();
            Audit(row, actor, "artimation.reference_image.aborted");
            await SaveAsync(cancellationToken);
        }
        var storage = await OpenStorageAsync(row, cancellationToken);
        // Begin is idempotent by the exact admission identity and must never
        // resurrect an aborted session. Recover a lost/in-flight Begin receipt
        // so abort remains retryable even when that receipt was never persisted.
        var providerSessionId = row.ProviderSessionId;
        if (providerSessionId is null)
        {
            var recovered = await storage.Storage.BeginAsync(new(row.OwnerOrganizationId, row.Id,
                row.StorageObjectKey, row.Bytes, row.Sha256, 1), cancellationToken);
            if (!Opaque(recovered.ProviderSessionId, 2048)) throw Invalid();
            providerSessionId = recovered.ProviderSessionId;
        }
        await storage.Storage.AbortAsync(row.OwnerOrganizationId, row.Id, providerSessionId,
            row.StorageObjectKey, cancellationToken);
        var deleted = await storage.Storage.DeleteAsync(new(row.OwnerOrganizationId, row.StorageObjectKey,
            row.Bytes, row.Sha256), cancellationToken);
        if (deleted.StorageObjectKey != row.StorageObjectKey) throw Invalid();
        return State(row);
    }

    public async Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(Guid recipeId, Guid imageId,
        ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        await RequireRecipeAsync(recipeId, actor, false, cancellationToken);
        var row = await RequireAssetAsync(recipeId, imageId, actor, false, cancellationToken);
        if (row.State != "Ready") throw Invalid();
        var storage = await OpenStorageAsync(row, cancellationToken);
        return await storage.Storage.AuthorizeDownloadAsync(new(row.OwnerOrganizationId, row.StorageObjectKey,
            $"reference-{row.Id:N}.png", "image/png", row.Bytes, row.Sha256, TimeSpan.FromMinutes(5)), cancellationToken);
    }

    private async Task BeginStorageAsync(ArtimationReferenceImageAsset row, CancellationToken cancellationToken)
    {
        if (row.State != "Created" || row.ExpiresAtUtc <= Now) throw Invalid();
        var storage = await OpenStorageAsync(row, cancellationToken);
        var session = await storage.Storage.BeginAsync(new(row.OwnerOrganizationId, row.Id,
            row.StorageObjectKey, row.Bytes, row.Sha256, 1), cancellationToken);
        if (!Opaque(session.ProviderSessionId, 2048) || row.ExpiresAtUtc <= Now) throw Invalid();
        row.ProviderSessionId = session.ProviderSessionId;
        row.State = "Uploading";
        row.ConcurrencyToken = Guid.NewGuid();
        await SaveAsync(cancellationToken);
    }

    private async Task<ArtifactObjectStorageBindingSession> OpenStorageAsync(
        ArtimationReferenceImageAsset row, CancellationToken cancellationToken)
    {
        var session = await storageFactory.OpenRegisteredAsync(row.OwnerOrganizationId,
            row.StorageBindingId, row.StorageBindingFingerprint, cancellationToken);
        RequireStorage(session, row.OwnerOrganizationId);
        if (session.BindingId != row.StorageBindingId || session.BindingFingerprint != row.StorageBindingFingerprint) throw Invalid();
        return session;
    }

    private static void RequireStorage(ArtifactObjectStorageBindingSession session, Guid organizationId)
    {
        if (session.OrganizationId != organizationId || session.BindingId == Guid.Empty ||
            !ArtimationGovernanceRules.IsSha256(session.BindingFingerprint)) throw Invalid();
    }

    private async Task<ArtimationDefinition> RequireRecipeAsync(Guid id, ArtimationActorContext actor,
        bool writable, CancellationToken cancellationToken)
    {
        RequireActor(actor);
        var recipe = await db.ArtimationDefinitions.SingleOrDefaultAsync(value =>
            value.Id == id && value.OwnerOrganizationId == actor.TargetOrganizationId, cancellationToken)
            ?? throw new ArtimationNotFoundException("Recipe is unavailable in this owner context.");
        if (recipe.SourceType == ArtimationRecipeSourceTypes.Arty ||
            writable && recipe.Status == ArtimationLifecycleStatuses.Retired) throw Invalid();
        return recipe;
    }

    private async Task<ArtimationReferenceImageAsset> RequireAssetAsync(Guid recipeId, Guid id,
        ArtimationActorContext actor, bool uploader, CancellationToken cancellationToken)
    {
        var row = await db.ArtimationReferenceImages.SingleOrDefaultAsync(value =>
            value.Id == id && value.RecipeDefinitionId == recipeId && value.OwnerOrganizationId == actor.TargetOrganizationId,
            cancellationToken) ?? throw new ArtimationNotFoundException("Reference image is unavailable in this Recipe owner context.");
        _ = Version(row);
        if ((uploader || row.State != "Ready") && row.CreatedByUserId != actor.UserId) throw Invalid();
        return row;
    }

    internal static ArtimationReferenceImageVersion Version(ArtimationReferenceImageAsset row)
    {
        ArtimationReferenceImageVersion version;
        try { version = JsonSerializer.Deserialize<ArtimationReferenceImageVersion>(row.VersionJson) ?? throw Invalid(); }
        catch (JsonException) { throw Invalid(); }
        if (version.ImageVersionId != row.Id || version.OwnerOrganizationId != row.OwnerOrganizationId ||
            version.RecipeDefinitionId != row.RecipeDefinitionId || version.RecordingSessionId != row.RecordingSessionId ||
            version.NodeId != row.NodeId || version.Bytes != row.Bytes || version.Sha256Hex != row.Sha256 ||
            version.Width != row.Width || version.Height != row.Height || version.CapturedAtUtc != row.CreatedAtUtc ||
            version.Fingerprint != row.VersionFingerprint || ArtimationReferenceImageRules.Fingerprint(version) != row.VersionFingerprint)
            throw Invalid();
        return version;
    }

    private ArtimationReferenceImageState State(ArtimationReferenceImageAsset row) =>
        new(row.Id, row.State is not ("Ready" or "Aborted") && row.ExpiresAtUtc <= Now ? "Expired" : row.State,
            row.ConcurrencyToken, row.ExpiresAtUtc, Version(row));

    private void RequireUploadable(ArtimationReferenceImageAsset row, Guid expectedToken, params string[] states)
    {
        if (expectedToken == Guid.Empty || row.ConcurrencyToken != expectedToken) throw Concurrency();
        if (!states.Contains(row.State) || row.ProviderSessionId is null || row.ExpiresAtUtc <= Now || Now < row.CreatedAtUtc) throw Invalid();
    }

    private static bool Opaque(string? value, int maximum) => !string.IsNullOrWhiteSpace(value) &&
        value.Length <= maximum && !value.Any(char.IsControl) && !value.Contains("://", StringComparison.Ordinal);
    private static void RequireActor(ArtimationActorContext actor)
    {
        if (!actor.UserId.HasValue || actor.UserId == Guid.Empty) throw Invalid();
        ArtimationGovernanceRules.ValidateDirectOwnerActor(actor, actor.TargetOrganizationId);
    }
    private void Audit(ArtimationReferenceImageAsset row, ArtimationActorContext actor, string eventType) =>
        db.ArtimationAuditEvents.Add(new()
        {
            EventType = eventType, ArtimationDefinitionId = row.RecipeDefinitionId, UserId = actor.UserId,
            ActorOrganizationId = actor.ActorOrganizationId, TargetOrganizationId = actor.TargetOrganizationId,
            AccessPath = actor.AccessPath, OccurredAtUtc = Now,
            MetadataJson = JsonSerializer.Serialize(new { ImageVersionId = row.Id, row.VersionFingerprint, row.State })
        });
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); throw Concurrency(); }
    }
    private static ArtimationValidationException Invalid() =>
        new("artimation.reference_image.admission_invalid", "Reference image ownership, source, state or storage integrity is invalid or unavailable.");
    private static ArtimationConcurrencyException Concurrency() => new("Reference image or Recipe changed; reload before continuing.");
}