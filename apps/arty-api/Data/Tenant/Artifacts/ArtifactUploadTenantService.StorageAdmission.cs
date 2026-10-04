using System.Runtime.ExceptionServices;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public interface IArtifactUploadTenantServiceFactory
{
    ArtifactUploadTenantService Create(TenantDbContext db);
}
internal sealed class ArtifactUploadTenantServiceFactory(
    IArtifactObjectStorageBindingSessionFactory bindings, IArtifactStorageAdmissionScopeFactory scopes,
    ArtifactStorageQuotaTenantService quota, ArtifactUploadLimits limits) : IArtifactUploadTenantServiceFactory
{
    public ArtifactUploadTenantService Create(TenantDbContext db) => new(db, bindings, scopes, quota, limits);
}

public sealed partial class ArtifactUploadTenantService
{
    private readonly IArtifactObjectStorageBindingSessionFactory? _bindingSessions;
    private readonly IArtifactStorageAdmissionScopeFactory? _admissionScopes;
    private readonly ArtifactStorageQuotaTenantService? _quota;
    internal ArtifactUploadTenantService(TenantDbContext db, IArtifactObjectStorageBindingSessionFactory bindings,
        IArtifactStorageAdmissionScopeFactory scopes, ArtifactStorageQuotaTenantService quota, ArtifactUploadLimits limits)
        : this(db, new DisabledArtifactObjectStorage(), limits)
    {
        _bindingSessions = bindings ?? throw new ArgumentNullException(nameof(bindings));
        _admissionScopes = scopes ?? throw new ArgumentNullException(nameof(scopes));
        _quota = quota ?? throw new ArgumentNullException(nameof(quota));
    }
    private void RequireAdmissionConfigured()
    {
        if (_bindingSessions is null || _admissionScopes is null || _quota is null)
            throw new ArtifactObjectStorageUnavailableException("Atomic pinned Artifact upload admission is unavailable.");
    }
    private async Task<ArtifactStorageAdmissionScope> OpenUploadScopeAsync(Guid target, CancellationToken cancellationToken)
    {
        RequireAdmissionConfigured();
        var scope = await _admissionScopes!.OpenOrdinaryAsync(_db, target, cancellationToken);
        try { await _quota!.AcquireBudgetAsync(scope, cancellationToken); return scope; }
        catch { await scope.DisposeAsync(); throw; }
    }

    private async Task<ArtifactUploadSessionResult> StartAdmittedAsync(StartArtifactUploadCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command); ValidateActor(command.Actor);
        if (command.OperationId == Guid.Empty) throw Validation("artifact.upload.operation_id_required", "A non-empty upload operation ID is required.");
        var plan = ArtifactUploadValidator.CreatePlan(command.FileName, command.ContentType, command.FileSizeBytes, command.ExpectedSha256, _limits);
        RequireAdmissionConfigured();
        RequireCleanUploadContext();
        var prior = await FindUploadOperationFreshAsync(command.OrganizationId, command.ArtifactId, command.OperationId, cancellationToken);
        if (prior is not null)
        {
            EnsureOperationMatches(prior, command, plan.NormalizedExtension, plan.NormalizedContentType, plan.NormalizedSha256);
            if (prior.Status is not (ArtifactUploadSessionStates.Created or ArtifactUploadSessionStates.Failed) || prior.ProviderSessionId is not null)
                return Result(prior);
            RequirePinned(prior);
        }
        // Resolve current registration only for a new owner. All retries retain their
        // initial pin, including a changed current BYOS selection.
        var pinned = prior is null
            ? await _bindingSessions!.OpenCurrentAsync(command.OrganizationId, cancellationToken)
            : await _bindingSessions!.OpenRegisteredAsync(command.OrganizationId, prior.StorageBindingId!.Value, prior.StorageBindingFingerprint!, cancellationToken);
        RequirePinnedSession(pinned, command.OrganizationId);
        ArtifactUploadSession winner;
        await using (var scope = await OpenUploadScopeAsync(command.OrganizationId, cancellationToken))
        {
            var existing = await FindUploadOperationFreshAsync(command.OrganizationId, command.ArtifactId, command.OperationId, cancellationToken);
            if (existing is not null)
            {
                EnsureOperationMatches(existing, command, plan.NormalizedExtension, plan.NormalizedContentType, plan.NormalizedSha256);
                if (existing.Status is not (ArtifactUploadSessionStates.Created or ArtifactUploadSessionStates.Failed) || existing.ProviderSessionId is not null)
                    return Result(existing);
                RequirePinned(existing);
                _ = await RequireUploadReservationAsync(scope, existing, ArtifactStorageQuotaReservationStates.Reserved, cancellationToken);
                winner = existing;
                if (existing.Status == ArtifactUploadSessionStates.Failed)
                {
                    // Preserve the established failed-start recovery: the exact owner,
                    // object key and reserved bytes survive, while the local deadline
                    // and concurrency token are renewed before another provider await.
                    winner = await LoadUploadFreshAsync(existing.OrganizationId, existing.AssessmentId, existing.ArtifactId,
                        existing.Id, false, cancellationToken);
                    winner.Status = ArtifactUploadSessionStates.Created;
                    var renewed = ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow.Add(_limits.SessionLifetime));
                    if (renewed > winner.ExpiresAtUtc) winner.ExpiresAtUtc = renewed;
                    winner.ConcurrencyToken = Guid.NewGuid();
                    await scope.SaveAndCommitAsync(cancellationToken);
                }
            }
            else
            {
                var artifact = await GetArtifactAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, cancellationToken);
                await _db.Entry(artifact).ReloadAsync(cancellationToken);
                var now = ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
                winner = new()
                {
                    OrganizationId = command.OrganizationId, AssessmentId = command.AssessmentId, ArtifactId = artifact.Id,
                    OperationId = command.OperationId, BatchId = command.BatchId, Status = ArtifactUploadSessionStates.Created,
                    OriginalFileName = command.FileName.Trim(), NormalizedExtension = plan.NormalizedExtension, ContentType = plan.NormalizedContentType,
                    ExpectedBytes = command.FileSizeBytes, ExpectedSha256 = plan.NormalizedSha256,
                    PartSizeBytes = plan.PartSizeBytes, PartCount = plan.PartCount,
                    StorageBindingId = pinned.BindingId, StorageBindingFingerprint = pinned.BindingFingerprint,
                    CreatedByUserId = command.Actor.UserId, ActorOrganizationId = command.Actor.ActorOrganizationId,
                    AccessPath = command.Actor.AccessPath, Designation = command.Actor.Designation, AccessGrantId = command.Actor.AccessGrantId,
                    CreatedAtUtc = now, ExpiresAtUtc = ArtimationInvocationOutputRules.Microseconds(now.Add(_limits.SessionLifetime))
                };
                winner.StorageObjectKey = ArtifactUploadValidator.CreateOpaqueStorageKey(command.OrganizationId, command.AssessmentId,
                    artifact.Id, winner.Id, Guid.NewGuid());
                _db.ArtifactUploadSessions.Add(winner);
                await _quota!.ReserveAsync(scope, new(winner.OrganizationId, ArtifactStorageQuotaOwnerKinds.OrdinaryUpload,
                    winner.ArtifactId, winner.Id, winner.OperationId, winner.BatchId, winner.ExpectedBytes, winner.ExpectedSha256,
                    pinned.BindingId, pinned.BindingFingerprint, ArtifactStorageQuotaRules.OrdinaryOwnerFingerprint(winner), now), cancellationToken);
                AddEvent(command.AssessmentId, artifact, null, "artifact.upload.started", command.Actor,
                    new { UploadSessionId = winner.Id, command.OperationId, command.BatchId, winner.ExpectedBytes, winner.PartCount, winner.ExpiresAtUtc });
                await scope.SaveAndCommitAsync(cancellationToken);
            }
        }
        return await BeginAdmittedAsync(winner, cancellationToken);
    }

    private async Task<ArtifactUploadSessionResult> BeginAdmittedAsync(ArtifactUploadSession initial, CancellationToken cancellationToken)
    {
        RequirePinned(initial);
        var originalToken = initial.ConcurrencyToken;
        try
        {
            var pinned = await _bindingSessions!.OpenRegisteredAsync(initial.OrganizationId, initial.StorageBindingId!.Value,
                initial.StorageBindingFingerprint!, cancellationToken);
            RequirePinnedSession(pinned, initial.OrganizationId, initial.StorageBindingId, initial.StorageBindingFingerprint);
            ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(_db);
            var provider = await pinned.Storage.BeginAsync(new(initial.OrganizationId, initial.Id, initial.StorageObjectKey,
                initial.ExpectedBytes, initial.ExpectedSha256, initial.PartCount), cancellationToken);
            if (string.IsNullOrWhiteSpace(provider.ProviderSessionId) || provider.ProviderSessionId.Length > 1000 || provider.ProviderSessionId.Any(char.IsControl))
                throw new ArtifactObjectStorageUnavailableException("Object storage returned an invalid upload session.");
            await using var scope = await OpenUploadScopeAsync(initial.OrganizationId, cancellationToken);
            var current = await LoadUploadFreshAsync(initial.OrganizationId, initial.AssessmentId, initial.ArtifactId, initial.Id, true, cancellationToken);
            _ = await _bindingSessions.OpenRegisteredAsync(current.OrganizationId, current.StorageBindingId!.Value,
                current.StorageBindingFingerprint!, cancellationToken);
            if (current.Status == ArtifactUploadSessionStates.Uploading && current.ProviderSessionId == provider.ProviderSessionId) return Result(current);
            if (current.ConcurrencyToken != originalToken || current.Status is not (ArtifactUploadSessionStates.Created or ArtifactUploadSessionStates.Failed))
                throw new ArtifactUploadConcurrencyException("Artifact upload admission changed while its provider session was being established.");
            _ = await RequireUploadReservationAsync(scope, current, ArtifactStorageQuotaReservationStates.Reserved, cancellationToken);
            current.ProviderSessionId = provider.ProviderSessionId; current.Status = ArtifactUploadSessionStates.Uploading;
            current.ConcurrencyToken = Guid.NewGuid(); await scope.SaveAndCommitAsync(cancellationToken); return Result(current);
        }
        catch (Exception error)
        {
            // Preserve a durable concurrent abort/terminal fence. A provider result can
            // arrive after Abort's recovery+cleanup; a late local save must not revive it.
            await TryMarkBeginFailedAsync(initial, originalToken, cancellationToken);
            ExceptionDispatchInfo.Capture(error).Throw(); throw;
        }
    }
    private async Task TryMarkBeginFailedAsync(ArtifactUploadSession initial, Guid expectedToken, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested) return;
        try
        {
            _db.ChangeTracker.Clear();
            await using var scope = await OpenUploadScopeAsync(initial.OrganizationId, cancellationToken);
            var current = await LoadUploadFreshAsync(initial.OrganizationId, initial.AssessmentId, initial.ArtifactId, initial.Id, false, cancellationToken);
            if (current.ConcurrencyToken != expectedToken || current.Status != ArtifactUploadSessionStates.Created || current.ProviderSessionId is not null) return;
            _ = await RequireUploadReservationAsync(scope, current, ArtifactStorageQuotaReservationStates.Reserved, cancellationToken);
            current.Status = ArtifactUploadSessionStates.Failed; current.ConcurrencyToken = Guid.NewGuid();
            await scope.SaveAndCommitAsync(cancellationToken);
        }
        catch (Exception failure) when (failure is ArtifactObjectStorageUnavailableException or ArtifactUploadConcurrencyException or ArtifactUploadValidationException or OperationCanceledException)
        { _db.ChangeTracker.Clear(); }
    }

    private async Task<ArtifactObjectStoragePartDestination> AuthorizePinnedPartAsync(AuthorizeArtifactUploadPartCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command); ValidateActor(command.Actor); RequireAdmissionConfigured(); RequireCleanUploadContext();
        var initial = await LoadUploadFreshAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, command.UploadSessionId, false, cancellationToken);
        RequirePinned(initial); EnsureUploadable(initial);
        var bytes = ExpectedPartBytes(initial, command.PartNumber);
        var pinned = await _bindingSessions!.OpenRegisteredAsync(initial.OrganizationId, initial.StorageBindingId!.Value,
            initial.StorageBindingFingerprint!, cancellationToken);
        RequirePinnedSession(pinned, initial.OrganizationId, initial.StorageBindingId, initial.StorageBindingFingerprint);
        ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(_db);
        var authorization = await pinned.Storage.AuthorizePartAsync(new(initial.OrganizationId, initial.Id, initial.ProviderSessionId!,
            initial.StorageObjectKey, command.PartNumber, bytes) { MaximumExpiresAtUtc = initial.ExpiresAtUtc }, cancellationToken);
        if (authorization.ExpiresAtUtc.Kind != DateTimeKind.Utc || authorization.ExpiresAtUtc <= DateTime.UtcNow ||
            authorization.ExpiresAtUtc > initial.ExpiresAtUtc) throw new ArtifactObjectStorageUnavailableException(
                "Object storage returned a part capability outside the original upload deadline.");
        await using var scope = await OpenUploadScopeAsync(initial.OrganizationId, cancellationToken);
        var current = await LoadUploadFreshAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, command.UploadSessionId, false, cancellationToken);
        RequirePinned(current); EnsureUploadable(current); EnsureToken(current, initial.ConcurrencyToken);
        _ = await RequireUploadReservationAsync(scope, current, ArtifactStorageQuotaReservationStates.Reserved, cancellationToken);
        _ = await _bindingSessions.OpenRegisteredAsync(current.OrganizationId, current.StorageBindingId!.Value,
            current.StorageBindingFingerprint!, cancellationToken);
        scope.RequireHeld(); cancellationToken.ThrowIfCancellationRequested(); return authorization;
    }

    private async Task<ArtifactUploadSessionResult> RecordAdmittedPartAsync(RecordArtifactUploadPartCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command); ValidateActor(command.Actor); RequireAdmissionConfigured();
        await using var scope = await OpenUploadScopeAsync(command.OrganizationId, cancellationToken);
        var session = await LoadUploadFreshAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, command.UploadSessionId, true, cancellationToken);
        RequirePinned(session); EnsureUploadable(session);
        _ = await RequireUploadReservationAsync(scope, session, ArtifactStorageQuotaReservationStates.Reserved, cancellationToken);
        var bytes = ExpectedPartBytes(session, command.PartNumber);
        if (command.Bytes != bytes) throw Validation("artifact.upload.part_size_mismatch", "Reported upload part size does not match the expected part size.");
        if (string.IsNullOrWhiteSpace(command.Sha256) || !Sha256Pattern.IsMatch(command.Sha256.Trim()))
            throw Validation("artifact.upload.part_sha256_invalid", "Upload part SHA-256 is invalid.");
        if (string.IsNullOrWhiteSpace(command.ProviderETag) || command.ProviderETag.Trim().Length > 1000 || command.ProviderETag.Any(char.IsControl))
            throw Validation("artifact.upload.part_etag_required", "Object-storage part ETag is invalid.");
        var sha = command.Sha256.Trim().ToLowerInvariant(); var etag = command.ProviderETag.Trim();
        var existing = session.Parts.SingleOrDefault(part => part.PartNumber == command.PartNumber);
        if (existing is not null)
        {
            if (existing.ReportedBytes != command.Bytes || existing.Sha256 != sha || existing.ProviderETag != etag)
                throw Validation("artifact.upload.part_conflict", "Upload part was already recorded with different integrity metadata.");
            return Result(session);
        }
        _db.ArtifactUploadParts.Add(new() { ArtifactUploadSessionId = session.Id, PartNumber = command.PartNumber,
            ExpectedBytes = bytes, ReportedBytes = bytes, Sha256 = sha, ProviderETag = etag, CompletedAtUtc = DateTime.UtcNow });
        await scope.SaveAndCommitAsync(cancellationToken);
        _db.ChangeTracker.Clear(); return await GetAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, command.UploadSessionId, cancellationToken);
    }

    private async Task<ArtifactUploadCompletionResult> CompleteAdmittedAsync(CompleteArtifactUploadCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command); ValidateActor(command.Actor); RequireAdmissionConfigured(); RequireCleanUploadContext();
        ArtifactUploadSession admitted;
        ArtifactStorageAdmissionReservation reserved;
        ArtifactObjectStorageCompletedPart[] parts;
        await using (var scope = await OpenUploadScopeAsync(command.OrganizationId, cancellationToken))
        {
            admitted = await LoadUploadFreshAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId,
                command.UploadSessionId, true, cancellationToken);
            if (admitted.Status == ArtifactUploadSessionStates.Quarantined && admitted.ArtifactVersionId.HasValue)
                return await ReadUploadCompletionAsync(command, admitted, cancellationToken);
            RequirePinned(admitted); EnsureToken(admitted, command.ExpectedConcurrencyToken);
            if (admitted.Status != ArtifactUploadSessionStates.Completing) EnsureUploadable(admitted);
            reserved = await RequireUploadReservationAsync(scope, admitted, ArtifactStorageQuotaReservationStates.Reserved, cancellationToken);
            if (admitted.Parts.Count != admitted.PartCount)
                throw Validation("artifact.upload.parts_incomplete", "All upload parts must be completed before object completion.");
            var ordered = admitted.Parts.OrderBy(part => part.PartNumber).ToArray();
            for (var index = 0; index < ordered.Length; index++)
                if (ordered[index].PartNumber != index + 1 || ordered[index].ReportedBytes != ExpectedPartBytes(admitted, index + 1))
                    throw Validation("artifact.upload.parts_incomplete", "Upload part sequence or size is incomplete.");
            parts = ordered.Select(part => new ArtifactObjectStorageCompletedPart(part.PartNumber, part.ReportedBytes, part.Sha256, part.ProviderETag)).ToArray();
            if (admitted.Status != ArtifactUploadSessionStates.Completing)
            {
                admitted.Status = ArtifactUploadSessionStates.Completing; admitted.ConcurrencyToken = Guid.NewGuid();
                await scope.SaveAndCommitAsync(cancellationToken);
            }
        }
        var completingToken = admitted.ConcurrencyToken;
        var identity = ArtifactPinnedStorageTransferIdentity.FromOrdinary(admitted, reserved);
        // A failed or lost provider response leaves durable Completing+Reserved. The
        // next exact request can retry the same provider completion without releasing quota.
        var proof = await ArtifactStorageVerifiedCompletion.PerformAsync(_db, _bindingSessions!, identity, parts, cancellationToken);
        await using (var scope = await OpenUploadScopeAsync(command.OrganizationId, cancellationToken))
        {
            var session = await LoadUploadFreshAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId,
                command.UploadSessionId, true, cancellationToken);
            if (session.Status == ArtifactUploadSessionStates.Quarantined && session.ArtifactVersionId.HasValue)
                return await ReadUploadCompletionAsync(command, session, cancellationToken);
            EnsureToken(session, completingToken);
            if (session.Status != ArtifactUploadSessionStates.Completing) throw new ArtifactUploadConcurrencyException(
                "Artifact upload completion was fenced by another operation.");
            var reservation = await RequireUploadReservationAsync(scope, session, ArtifactStorageQuotaReservationStates.Reserved, cancellationToken);
            if (ArtifactPinnedStorageTransferIdentity.FromOrdinary(session, reservation) != proof.Identity)
                throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
            var artifact = await GetArtifactAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, cancellationToken);
            await _db.Entry(artifact).ReloadAsync(cancellationToken);
            var latest = await _db.ArtifactVersions.Where(version => version.ArtifactId == artifact.Id)
                .MaxAsync(version => (int?)version.VersionNumber, cancellationToken) ?? 0;
            var now = ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
            var version = new ArtifactVersion
            {
                ArtifactId = artifact.Id, VersionNumber = checked(latest + 1), LifecycleState = ArtifactVersionLifecycleStates.Draft,
                StorageState = ArtifactStorageStates.Quarantined, FileName = session.OriginalFileName,
                StorageObjectKey = session.StorageObjectKey, ObjectVersion = proof.ObjectVersion, ContentType = session.ContentType,
                FileSizeBytes = session.ExpectedBytes, Sha256Hash = session.ExpectedSha256, CreatedBy = command.Actor.UserId?.ToString(), CreatedAtUtc = now
            };
            _db.ArtifactVersions.Add(version);
            _db.ArtifactFiles.Add(new()
            {
                ArtifactVersionId = version.Id, Ordinal = 1, FileName = version.FileName, StorageObjectKey = version.StorageObjectKey,
                ObjectVersion = version.ObjectVersion, ContentType = version.ContentType, FileSizeBytes = version.FileSizeBytes,
                Sha256Hash = version.Sha256Hash, StorageState = version.StorageState, CreatedAtUtc = now
            });
            artifact.CurrentVersionId = version.Id; artifact.Status = ArtifactLifecycleStates.Pending;
            artifact.UpdatedAtUtc = now; artifact.ConcurrencyToken = Guid.NewGuid();
            session.ArtifactVersionId = version.Id; session.Status = ArtifactUploadSessionStates.Quarantined;
            session.CompletedAtUtc = now; session.ConcurrencyToken = Guid.NewGuid();
            _db.ArtifactMalwareScans.Add(new()
            {
                OrganizationId = command.OrganizationId, AssessmentId = command.AssessmentId, ArtifactId = artifact.Id,
                ArtifactVersionId = version.Id, AttemptNumber = 1, Status = ArtifactMalwareScanStates.Pending,
                RequestedByUserId = command.Actor.UserId, ActorOrganizationId = command.Actor.ActorOrganizationId,
                AccessPath = command.Actor.AccessPath, Designation = command.Actor.Designation, AccessGrantId = command.Actor.AccessGrantId,
                RequestedAtUtc = now, ConcurrencyToken = Guid.NewGuid()
            });
            _quota!.Materialize(scope, reservation, version, proof, now);
            AddEvent(command.AssessmentId, artifact, version.Id, "artifact.upload.quarantined", command.Actor,
                new { UploadSessionId = session.Id, version.VersionNumber, version.StorageState, version.FileSizeBytes, version.Sha256Hash });
            _ = await _bindingSessions!.OpenRegisteredAsync(session.OrganizationId, session.StorageBindingId!.Value,
                session.StorageBindingFingerprint!, cancellationToken);
            await scope.SaveAndCommitAsync(cancellationToken); return CompletionResult(session, version, artifact);
        }
    }
    private async Task<ArtifactUploadCompletionResult> ReadUploadCompletionAsync(CompleteArtifactUploadCommand command,
        ArtifactUploadSession session, CancellationToken cancellationToken)
    {
        var version = await _db.ArtifactVersions.AsNoTracking().SingleOrDefaultAsync(value => value.Id == session.ArtifactVersionId &&
            value.ArtifactId == session.ArtifactId, cancellationToken) ?? throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
        var artifact = await GetArtifactAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, cancellationToken);
        return CompletionResult(session, version, artifact);
    }

    private async Task<ArtifactUploadSessionResult> AbortAdmittedAsync(AbortArtifactUploadCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command); ValidateActor(command.Actor); RequireAdmissionConfigured(); RequireCleanUploadContext();
        ArtifactUploadSession aborted;
        ArtifactStorageAdmissionReservation pending;
        await using (var scope = await OpenUploadScopeAsync(command.OrganizationId, cancellationToken))
        {
            aborted = await LoadUploadFreshAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId,
                command.UploadSessionId, false, cancellationToken);
            if (aborted.Status == ArtifactUploadSessionStates.Quarantined || aborted.ArtifactVersionId.HasValue)
                throw Validation("artifact.upload.completed_abort_forbidden", "Completed quarantined uploads cannot be aborted.");
            RequirePinned(aborted);
            var observed = await _quota!.FindOperationAsync(scope, ArtifactStorageQuotaOwnerKinds.OrdinaryUpload,
                aborted.ArtifactId, aborted.OperationId, cancellationToken) ?? throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
            _ = ArtifactPinnedStorageTransferIdentity.FromOrdinary(aborted, observed);
            if (aborted.Status == ArtifactUploadSessionStates.Aborted && observed.State == ArtifactStorageQuotaReservationStates.Released) return Result(aborted);
            pending = await _quota.LoadForSettlementAsync(scope, observed.Id, observed.ConcurrencyToken, cancellationToken);
            if (aborted.Status != ArtifactUploadSessionStates.Aborted)
            {
                EnsureToken(aborted, command.ExpectedConcurrencyToken);
                if (pending.State != ArtifactStorageQuotaReservationStates.Reserved) throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
                var now = ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
                aborted.Status = ArtifactUploadSessionStates.Aborted; aborted.AbortedAtUtc = now; aborted.ConcurrencyToken = Guid.NewGuid();
                _quota.MarkCleanupPending(scope, pending, now);
                var artifact = await GetArtifactAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, cancellationToken);
                AddEvent(command.AssessmentId, artifact, null, "artifact.upload.aborted", command.Actor, new { UploadSessionId = aborted.Id });
                await scope.SaveAndCommitAsync(cancellationToken);
            }
            else if (pending.State != ArtifactStorageQuotaReservationStates.CleanupPending) throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
        }
        var token = aborted.ConcurrencyToken;
        var proof = await ArtifactStorageVerifiedCleanup.PerformAsync(_db, _bindingSessions!,
            ArtifactPinnedStorageTransferIdentity.FromOrdinary(aborted, pending), cancellationToken);
        await using (var scope = await OpenUploadScopeAsync(command.OrganizationId, cancellationToken))
        {
            var current = await LoadUploadFreshAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId,
                command.UploadSessionId, false, cancellationToken);
            EnsureToken(current, token);
            if (current.Status != ArtifactUploadSessionStates.Aborted) throw new ArtifactUploadConcurrencyException("Artifact upload cleanup lost its durable abort fence.");
            var observed = await _quota!.FindOperationAsync(scope, ArtifactStorageQuotaOwnerKinds.OrdinaryUpload,
                current.ArtifactId, current.OperationId, cancellationToken) ?? throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
            if (observed.State == ArtifactStorageQuotaReservationStates.Released) return Result(current);
            var reservation = await _quota.LoadForSettlementAsync(scope, observed.Id, observed.ConcurrencyToken, cancellationToken);
            _quota.Release(scope, reservation, proof, ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow));
            var artifact = await GetArtifactAsync(command.OrganizationId, command.AssessmentId, command.ArtifactId, cancellationToken);
            AddEvent(command.AssessmentId, artifact, null, "artifact.upload.cleanup.completed", command.Actor, new { UploadSessionId = current.Id });
            await scope.SaveAndCommitAsync(cancellationToken); return Result(current);
        }
    }
    private async Task<ArtifactUploadSession?> FindUploadOperationFreshAsync(Guid target, Guid artifact, Guid operation, CancellationToken cancellationToken) =>
        await _db.ArtifactUploadSessions.AsNoTracking().Include(value => value.Parts).SingleOrDefaultAsync(value =>
            value.OrganizationId == target && value.ArtifactId == artifact && value.OperationId == operation, cancellationToken);

    private async Task<ArtifactUploadSession> LoadUploadFreshAsync(Guid target, Guid? assessment, Guid artifact, Guid session,
        bool includeParts, CancellationToken cancellationToken)
    {
        IQueryable<ArtifactUploadSession> query = _db.ArtifactUploadSessions.AsNoTracking();
        if (includeParts) query = query.Include(value => value.Parts);
        var row = await query.SingleOrDefaultAsync(value => value.Id == session && value.OrganizationId == target &&
            value.AssessmentId == assessment && value.ArtifactId == artifact, cancellationToken) ??
            throw Validation("artifact.upload.session_not_found", "Artifact upload session was not found.");
        foreach (var old in _db.ChangeTracker.Entries<ArtifactUploadPart>().Where(entry => entry.Entity.ArtifactUploadSessionId == session).ToArray())
        { if (old.State != EntityState.Unchanged) throw ArtifactStorageAdmissionScope.InvalidScope(); old.State = EntityState.Detached; }
        var tracked = _db.ArtifactUploadSessions.Local.SingleOrDefault(value => value.Id == session);
        if (tracked is not null)
        { if (_db.Entry(tracked).State != EntityState.Unchanged) throw ArtifactStorageAdmissionScope.InvalidScope(); _db.Entry(tracked).State = EntityState.Detached; }
        _db.ArtifactUploadSessions.Attach(row); return row;
    }
    private async Task<ArtifactStorageAdmissionReservation> RequireUploadReservationAsync(ArtifactStorageAdmissionScope scope,
        ArtifactUploadSession session, string expectedState, CancellationToken cancellationToken)
    {
        var row = await _quota!.FindOperationAsync(scope, ArtifactStorageQuotaOwnerKinds.OrdinaryUpload, session.ArtifactId, session.OperationId, cancellationToken) ??
            throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
        _ = ArtifactPinnedStorageTransferIdentity.FromOrdinary(session, row);
        if (row.State != expectedState) throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
        return await _quota.LoadForSettlementAsync(scope, row.Id, row.ConcurrencyToken, cancellationToken);
    }
    private static void RequirePinned(ArtifactUploadSession session)
    {
        if (!session.StorageBindingId.HasValue || session.StorageBindingId == Guid.Empty ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(session.StorageBindingFingerprint))
            throw new ArtifactObjectStorageUnavailableException("The original Artifact upload storage registration cannot be proven.");
    }
    private static void RequirePinnedSession(ArtifactObjectStorageBindingSession session, Guid target, Guid? id = null, string? hash = null)
    {
        if (session.OrganizationId != target || session.BindingId == Guid.Empty || session.Storage is null ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(session.BindingFingerprint) || id.HasValue && session.BindingId != id ||
            hash is not null && session.BindingFingerprint != hash) throw new ArtifactObjectStorageUnavailableException("The exact Artifact upload storage registration is unavailable.");
    }
    private void RequireCleanUploadContext()
    {
        if (_db.ChangeTracker.HasChanges() || _db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null)
            throw ArtifactStorageAdmissionScope.InvalidScope();
    }
}