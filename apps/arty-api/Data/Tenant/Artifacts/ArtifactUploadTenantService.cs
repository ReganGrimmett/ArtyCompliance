using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed class ArtifactUploadTenantService
{
    private static readonly Regex Sha256Pattern =
        new(
            "^[a-fA-F0-9]{64}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private readonly TenantDbContext _db;
    private readonly IArtifactObjectStorage _storage;
    private readonly ArtifactUploadLimits _limits;

    public ArtifactUploadTenantService(
        TenantDbContext db,
        IArtifactObjectStorage storage,
        ArtifactUploadLimits? limits = null)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));

        _storage =
            storage ??
            throw new ArgumentNullException(
                nameof(storage));

        _limits =
            limits ??
            ArtifactUploadLimits.Default;
    }

    public async Task<ArtifactUploadSessionResult>
        StartAsync(
            StartArtifactUploadCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        if (command.OperationId == Guid.Empty)
        {
            throw Validation(
                "artifact.upload.operation_id_required",
                "A non-empty upload operation ID is required.");
        }

        var plan =
            ArtifactUploadValidator.CreatePlan(
                command.FileName,
                command.ContentType,
                command.FileSizeBytes,
                command.ExpectedSha256,
                _limits);

        var artifact =
            await GetArtifactAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                cancellationToken);

        var existing =
            await FindOperationSessionAsync(
                command.OrganizationId,
                artifact.Id,
                command.OperationId,
                cancellationToken);

        if (existing is not null)
        {
            EnsureOperationMatches(
                existing,
                command,
                plan.NormalizedExtension,
                plan.NormalizedContentType,
                plan.NormalizedSha256);

            /*
             * An exact replay of a failed start whose provider
             * session was never established may safely retry the
             * same generated session and storage key.
             *
             * If storage already returned a provider session, do
             * not create or replace it implicitly.
             */
            if (
                existing.Status ==
                    ArtifactUploadSessionStates.Failed &&
                string.IsNullOrWhiteSpace(
                    existing.ProviderSessionId) &&
                !existing.ArtifactVersionId.HasValue)
            {
                existing.Status =
                    ArtifactUploadSessionStates.Created;

                existing.ExpiresAtUtc =
                    DateTime.UtcNow.Add(
                        _limits.SessionLifetime);

                existing.ConcurrencyToken =
                    Guid.NewGuid();

                await SaveAsync(
                    cancellationToken);

                return await BeginStorageSessionAsync(
                    existing,
                    cancellationToken);
            }

            return await ResultAsync(
                existing,
                cancellationToken);
        }

        await EnsureQuotaAsync(
            command.OrganizationId,
            command.BatchId,
            command.FileSizeBytes,
            cancellationToken);

        var session =
            new ArtifactUploadSession
            {
                OrganizationId =
                    command.OrganizationId,

                AssessmentId =
                    command.AssessmentId,

                ArtifactId =
                    artifact.Id,

                OperationId =
                    command.OperationId,

                BatchId =
                    command.BatchId,

                Status =
                    ArtifactUploadSessionStates.Created,

                OriginalFileName =
                    command.FileName.Trim(),

                NormalizedExtension =
                    plan.NormalizedExtension,

                ContentType =
                    plan.NormalizedContentType,

                ExpectedBytes =
                    command.FileSizeBytes,

                ExpectedSha256 =
                    plan.NormalizedSha256,

                PartSizeBytes =
                    plan.PartSizeBytes,

                PartCount =
                    plan.PartCount,

                CreatedByUserId =
                    command.Actor.UserId,

                ActorOrganizationId =
                    command.Actor.ActorOrganizationId,

                AccessPath =
                    command.Actor.AccessPath,

                Designation =
                    command.Actor.Designation,

                AccessGrantId =
                    command.Actor.AccessGrantId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                ExpiresAtUtc =
                    DateTime.UtcNow.Add(
                        _limits.SessionLifetime),

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        session.StorageObjectKey =
            ArtifactUploadValidator
                .CreateOpaqueStorageKey(
                    command.OrganizationId,
                    command.AssessmentId,
                    command.ArtifactId,
                    session.Id,
                    Guid.NewGuid());

        _db.ArtifactUploadSessions.Add(
            session);

        AddEvent(
            command.AssessmentId,
            artifact,
            null,
            "artifact.upload.started",
            command.Actor,
            new
            {
                UploadSessionId =
                    session.Id,
                command.OperationId,
                command.BatchId,
                session.ExpectedBytes,
                session.PartCount,
                session.ExpiresAtUtc
            });

        try
        {
            await SaveAsync(
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            /*
             * Another request may have won the unique
             * Organization + Artifact + OperationId insert race.
             *
             * Clear the failed insert graph before loading the
             * persisted winner. If no exact winner exists, this
             * was not an idempotency race and the original
             * database exception must propagate.
             */
            _db.ChangeTracker.Clear();

            var raced =
                await FindOperationSessionAsync(
                    command.OrganizationId,
                    artifact.Id,
                    command.OperationId,
                    cancellationToken);

            if (raced is null)
            {
                throw;
            }

            EnsureOperationMatches(
                raced,
                command,
                plan.NormalizedExtension,
                plan.NormalizedContentType,
                plan.NormalizedSha256);

            return await ResultAsync(
                raced,
                cancellationToken);
        }

        return await BeginStorageSessionAsync(
            session,
            cancellationToken);
    }

    public async Task<ArtifactUploadSessionResult>
        GetAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid artifactId,
            Guid uploadSessionId,
            CancellationToken cancellationToken = default)
    {
        var session =
            await GetSessionAsync(
                organizationId,
                assessmentId,
                artifactId,
                uploadSessionId,
                includeParts:
                    true,
                cancellationToken);

        return Result(
            session);
    }

    public async Task<ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            AuthorizeArtifactUploadPartCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var session =
            await GetSessionAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                command.UploadSessionId,
                false,
                cancellationToken);

        EnsureUploadable(
            session);

        var expectedBytes =
            ExpectedPartBytes(
                session,
                command.PartNumber);

        return await _storage.AuthorizePartAsync(
            new ArtifactObjectStoragePartRequest(
                command.OrganizationId,
                session.Id,
                session.ProviderSessionId!,
                session.StorageObjectKey,
                command.PartNumber,
                expectedBytes),
            cancellationToken);
    }

    public async Task<ArtifactUploadSessionResult>
        RecordPartAsync(
            RecordArtifactUploadPartCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var session =
            await GetSessionAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                command.UploadSessionId,
                true,
                cancellationToken);

        EnsureUploadable(
            session);

        var expectedBytes =
            ExpectedPartBytes(
                session,
                command.PartNumber);

        if (command.Bytes != expectedBytes)
        {
            throw Validation(
                "artifact.upload.part_size_mismatch",
                "Reported upload part size does not match the expected part size.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.Sha256) ||
            !Sha256Pattern.IsMatch(
                command.Sha256.Trim()))
        {
            throw Validation(
                "artifact.upload.part_sha256_invalid",
                "Upload part SHA-256 is invalid.");
        }

        if (string.IsNullOrWhiteSpace(
                command.ProviderETag))
        {
            throw Validation(
                "artifact.upload.part_etag_required",
                "Object-storage part ETag is required.");
        }

        var existing =
            session.Parts.SingleOrDefault(
                x =>
                    x.PartNumber ==
                        command.PartNumber);

        var normalizedSha256 =
            command.Sha256.Trim()
                .ToLowerInvariant();

        if (existing is not null)
        {
            if (
                existing.ReportedBytes !=
                    command.Bytes ||
                !string.Equals(
                    existing.Sha256,
                    normalizedSha256,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.ProviderETag,
                    command.ProviderETag.Trim(),
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "artifact.upload.part_conflict",
                    "Upload part was already recorded with different integrity metadata.");
            }

            return Result(
                session);
        }

        _db.ArtifactUploadParts.Add(
            new ArtifactUploadPart
            {
                ArtifactUploadSessionId =
                    session.Id,

                PartNumber =
                    command.PartNumber,

                ExpectedBytes =
                    expectedBytes,

                ReportedBytes =
                    command.Bytes,

                Sha256 =
                    normalizedSha256,

                ProviderETag =
                    command.ProviderETag.Trim(),

                CompletedAtUtc =
                    DateTime.UtcNow
            });

        await SaveAsync(
            cancellationToken);

        return await GetAsync(
            command.OrganizationId,
            command.AssessmentId,
            command.ArtifactId,
            command.UploadSessionId,
            cancellationToken);
    }

    public async Task<ArtifactUploadCompletionResult>
        CompleteAsync(
            CompleteArtifactUploadCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var session =
            await GetSessionAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                command.UploadSessionId,
                true,
                cancellationToken);

        if (
            session.Status ==
                ArtifactUploadSessionStates.Quarantined &&
            session.ArtifactVersionId.HasValue)
        {
            var completedVersion =
                await _db.ArtifactVersions
                    .SingleAsync(
                        x =>
                            x.Id ==
                                session.ArtifactVersionId.Value,
                        cancellationToken);

            var completedArtifact =
                await GetArtifactAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                    cancellationToken);

            return CompletionResult(
                session,
                completedVersion,
                completedArtifact);
        }

        EnsureUploadable(
            session);

        EnsureToken(
            session,
            command.ExpectedConcurrencyToken);

        var completedParts =
            session.Parts
                .OrderBy(x => x.PartNumber)
                .ToArray();

        if (completedParts.Length !=
            session.PartCount)
        {
            throw Validation(
                "artifact.upload.parts_incomplete",
                "All upload parts must be completed before object completion.");
        }

        for (
            var expectedPartNumber = 1;
            expectedPartNumber <=
                session.PartCount;
            expectedPartNumber++)
        {
            var part =
                completedParts[
                    expectedPartNumber -
                    1];

            if (part.PartNumber !=
                expectedPartNumber)
            {
                throw Validation(
                    "artifact.upload.parts_incomplete",
                    "Upload part sequence is incomplete.");
            }

            if (
                part.ReportedBytes !=
                ExpectedPartBytes(
                    session,
                    part.PartNumber))
            {
                throw Validation(
                    "artifact.upload.part_size_mismatch",
                    "Recorded upload part size is invalid.");
            }
        }

        if (
            completedParts.Sum(
                x => x.ReportedBytes) !=
            session.ExpectedBytes)
        {
            throw Validation(
                "artifact.upload.total_size_mismatch",
                "Recorded upload parts do not equal the expected total size.");
        }

        session.Status =
            ArtifactUploadSessionStates.Completing;

        session.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            cancellationToken);

        ArtifactStoredObjectInfo storedObject;

        try
        {
            storedObject =
                await _storage.CompleteAsync(
                    new ArtifactObjectStorageCompletionRequest(
                        command.OrganizationId,
                        session.Id,
                        session.ProviderSessionId!,
                        session.StorageObjectKey,
                        completedParts
                            .Select(
                                x =>
                                    new ArtifactObjectStorageCompletedPart(
                                        x.PartNumber,
                                        x.ReportedBytes,
                                        x.Sha256,
                                        x.ProviderETag))
                            .ToArray()),
                    cancellationToken);
        }
        catch
        {
            session.Status =
                ArtifactUploadSessionStates.Uploading;

            session.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            throw;
        }

        if (!string.Equals(
                storedObject.StorageObjectKey,
                session.StorageObjectKey,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.upload.storage_key_mismatch",
                "Object storage completed a different object key.");
        }

        if (storedObject.Bytes !=
            session.ExpectedBytes)
        {
            throw Validation(
                "artifact.upload.provider_size_mismatch",
                "Object-storage byte verification failed.");
        }

        if (!string.Equals(
                storedObject.Sha256,
                session.ExpectedSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw Validation(
                "artifact.upload.provider_sha256_mismatch",
                "Object-storage SHA-256 verification failed.");
        }

        var artifact =
            await GetArtifactAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                cancellationToken);

        var latestVersionNumber =
            await _db.ArtifactVersions
                .Where(
                    x =>
                        x.ArtifactId ==
                            artifact.Id)
                .Select(
                    x =>
                        (int?)x.VersionNumber)
                .MaxAsync(
                    cancellationToken) ??
            0;

        var version =
            new ArtifactVersion
            {
                ArtifactId =
                    artifact.Id,

                VersionNumber =
                    checked(
                        latestVersionNumber +
                        1),

                LifecycleState =
                    ArtifactVersionLifecycleStates.Draft,

                StorageState =
                    ArtifactStorageStates.Quarantined,

                FileName =
                    session.OriginalFileName,

                StorageObjectKey =
                    session.StorageObjectKey,



                ObjectVersion =

                    storedObject.ObjectVersion,
                ContentType =
                    session.ContentType,

                FileSizeBytes =
                    session.ExpectedBytes,

                Sha256Hash =
                    session.ExpectedSha256,

                CreatedBy =
                    command.Actor.UserId?
                        .ToString(),

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _db.ArtifactVersions.Add(
            version);
        _db.ArtifactFiles.Add(
            new ArtifactFile
            {
                ArtifactVersionId =
                    version.Id,

                Ordinal =
                    1,

                FileName =
                    session.OriginalFileName,

                StorageObjectKey =
                    session.StorageObjectKey,

                ObjectVersion =
                    storedObject.ObjectVersion,

                ContentType =
                    session.ContentType,

                FileSizeBytes =
                    session.ExpectedBytes,

                Sha256Hash =
                    session.ExpectedSha256,

                StorageState =
                    ArtifactStorageStates.Quarantined,

                CreatedAtUtc =
                    version.CreatedAtUtc
            });

        artifact.CurrentVersionId =
            version.Id;

        artifact.Status =
            ArtifactLifecycleStates.Pending;

        artifact.UpdatedAtUtc =
            DateTime.UtcNow;

        artifact.ConcurrencyToken =
            Guid.NewGuid();

        session.ArtifactVersionId =
            version.Id;

        session.Status =
            ArtifactUploadSessionStates.Quarantined;

        session.CompletedAtUtc =
            DateTime.UtcNow;

        session.ConcurrencyToken =
            Guid.NewGuid();

        _db.ArtifactMalwareScans.Add(
            new ArtifactMalwareScan
            {
                OrganizationId =
                    command.OrganizationId,

                AssessmentId =
                    command.AssessmentId,

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    version.Id,

                AttemptNumber =
                    1,

                Status =
                    ArtifactMalwareScanStates.Pending,

                RequestedByUserId =
                    command.Actor.UserId,

                ActorOrganizationId =
                    command.Actor.ActorOrganizationId,

                AccessPath =
                    command.Actor.AccessPath,

                Designation =
                    command.Actor.Designation,

                AccessGrantId =
                    command.Actor.AccessGrantId,

                RequestedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            });

        AddEvent(
            command.AssessmentId,
            artifact,
            version.Id,
            "artifact.upload.quarantined",
            command.Actor,
            new
            {
                UploadSessionId =
                    session.Id,
                version.VersionNumber,
                version.StorageState,
                version.FileSizeBytes,
                version.Sha256Hash
            });

        await SaveAsync(
            cancellationToken);

        return CompletionResult(
            session,
            version,
            artifact);
    }

    public async Task<ArtifactUploadSessionResult>
        AbortAsync(
            AbortArtifactUploadCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var session =
            await GetSessionAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                command.UploadSessionId,
                true,
                cancellationToken);

        if (session.Status ==
            ArtifactUploadSessionStates.Aborted)
        {
            return Result(
                session);
        }

        if (session.Status ==
            ArtifactUploadSessionStates.Quarantined)
        {
            throw Validation(
                "artifact.upload.completed_abort_forbidden",
                "Completed quarantined uploads cannot be aborted.");
        }

        EnsureToken(
            session,
            command.ExpectedConcurrencyToken);

        if (!string.IsNullOrWhiteSpace(
                session.ProviderSessionId))
        {
            await _storage.AbortAsync(
                command.OrganizationId,
                session.Id,
                session.ProviderSessionId,
                session.StorageObjectKey,
                cancellationToken);
        }

        session.Status =
            ArtifactUploadSessionStates.Aborted;

        session.AbortedAtUtc =
            DateTime.UtcNow;

        session.ConcurrencyToken =
            Guid.NewGuid();

        var artifact =
            await GetArtifactAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                cancellationToken);

        AddEvent(
            command.AssessmentId,
            artifact,
            null,
            "artifact.upload.aborted",
            command.Actor,
            new
            {
                UploadSessionId =
                    session.Id
            });

        await SaveAsync(
            cancellationToken);

        return Result(
            session);
    }

    private async Task<ArtifactUploadSession?>
        FindOperationSessionAsync(
            Guid organizationId,
            Guid artifactId,
            Guid operationId,
            CancellationToken cancellationToken)
    {
        return await _db.ArtifactUploadSessions
            .Include(x => x.Parts)
            .SingleOrDefaultAsync(
                x =>
                    x.OrganizationId ==
                        organizationId &&
                    x.ArtifactId ==
                        artifactId &&
                    x.OperationId ==
                        operationId,
                cancellationToken);
    }

    private static void EnsureOperationMatches(
        ArtifactUploadSession session,
        StartArtifactUploadCommand command,
        string normalizedExtension,
        string normalizedContentType,
        string normalizedSha256)
    {
        var matches =
            session.OrganizationId ==
                command.OrganizationId &&
            session.AssessmentId ==
                command.AssessmentId &&
            session.ArtifactId ==
                command.ArtifactId &&
            session.OperationId ==
                command.OperationId &&
            session.BatchId ==
                command.BatchId &&
            string.Equals(
                session.OriginalFileName,
                command.FileName.Trim(),
                StringComparison.Ordinal) &&
            string.Equals(
                session.NormalizedExtension,
                normalizedExtension,
                StringComparison.Ordinal) &&
            string.Equals(
                session.ContentType,
                normalizedContentType,
                StringComparison.OrdinalIgnoreCase) &&
            session.ExpectedBytes ==
                command.FileSizeBytes &&
            string.Equals(
                session.ExpectedSha256,
                normalizedSha256,
                StringComparison.OrdinalIgnoreCase);

        if (!matches)
        {
            throw Validation(
                "artifact.upload.operation_reuse_conflict",
                "The upload operation ID is already bound to different upload parameters.");
        }
    }

    private async Task<ArtifactUploadSessionResult>
        BeginStorageSessionAsync(
            ArtifactUploadSession session,
            CancellationToken cancellationToken)
    {
        try
        {
            var provider =
                await _storage.BeginAsync(
                    new ArtifactObjectStorageSessionRequest(
                        session.OrganizationId,
                        session.Id,
                        session.StorageObjectKey,
                        session.ExpectedBytes,
                        session.ExpectedSha256,
                        session.PartCount),
                    cancellationToken);

            if (string.IsNullOrWhiteSpace(
                    provider.ProviderSessionId))
            {
                throw new ArtifactObjectStorageUnavailableException(
                    "Object storage returned an invalid upload session.");
            }

            session.ProviderSessionId =
                provider.ProviderSessionId;

            session.Status =
                ArtifactUploadSessionStates.Uploading;

            session.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            return await ResultAsync(
                session,
                cancellationToken);
        }
        catch
        {
            session.Status =
                ArtifactUploadSessionStates.Failed;

            session.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            throw;
        }
    }

    private async Task EnsureQuotaAsync(
        Guid organizationId,
        Guid? batchId,
        long requestedBytes,
        CancellationToken cancellationToken)
    {
        var storedBytes =
            await _db.ArtifactVersions
                .SumAsync(
                    x =>
                        (long?)x.FileSizeBytes,
                    cancellationToken) ??
            0;

        var now =
            DateTime.UtcNow;

        var reservedBytes =
            await _db.ArtifactUploadSessions
                .Where(
                    x =>
                        x.OrganizationId ==
                            organizationId &&
                        x.ExpiresAtUtc >
                            now &&
                        (
                            x.Status ==
                                ArtifactUploadSessionStates.Created ||
                            x.Status ==
                                ArtifactUploadSessionStates.Uploading ||
                            x.Status ==
                                ArtifactUploadSessionStates.Completing
                        ))
                .SumAsync(
                    x =>
                        (long?)x.ExpectedBytes,
                    cancellationToken) ??
            0;

        if (
            storedBytes >
                _limits.TenantQuotaBytes -
                    requestedBytes ||
            reservedBytes >
                _limits.TenantQuotaBytes -
                    requestedBytes -
                    storedBytes)
        {
            throw Validation(
                "artifact.upload.tenant_quota_exceeded",
                "Tenant storage quota would be exceeded.");
        }

        if (batchId.HasValue)
        {
            var batchReservedBytes =
                await _db.ArtifactUploadSessions
                    .Where(
                        x =>
                            x.OrganizationId ==
                                organizationId &&
                            x.BatchId ==
                                batchId &&
                            x.ExpiresAtUtc >
                                now &&
                            (
                                x.Status ==
                                    ArtifactUploadSessionStates.Created ||
                                x.Status ==
                                    ArtifactUploadSessionStates.Uploading ||
                                x.Status ==
                                    ArtifactUploadSessionStates.Completing
                            ))
                    .SumAsync(
                        x =>
                            (long?)x.ExpectedBytes,
                        cancellationToken) ??
                0;

            if (
                batchReservedBytes >
                    _limits.MaxBatchBytes -
                        requestedBytes)
            {
                throw Validation(
                    "artifact.upload.batch_quota_exceeded",
                    "Upload batch quota would be exceeded.");
            }
        }
    }
    private async Task<Artifact>
        GetArtifactAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid artifactId,
            CancellationToken cancellationToken)
    {
        return
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    _db,
                    organizationId,
                    assessmentId,
                    artifactId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact.upload.artifact_not_found",
                "Artifact was not found in the authorized Organization or Assessment ingestion scope.");
    }

    private async Task<ArtifactUploadSession>
        GetSessionAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid artifactId,
            Guid uploadSessionId,
            bool includeParts,
            CancellationToken cancellationToken)
    {
        IQueryable<ArtifactUploadSession> query =
            _db.ArtifactUploadSessions;

        if (includeParts)
        {
            query =
                query.Include(
                    x => x.Parts);
        }

        var session =
            await query.SingleOrDefaultAsync(
                x =>
                    x.Id ==
                        uploadSessionId &&
                    x.OrganizationId ==
                        organizationId &&
                    x.AssessmentId ==
                        assessmentId &&
                    x.ArtifactId ==
                        artifactId,
                cancellationToken);

        return
            session ??
            throw Validation(
                "artifact.upload.session_not_found",
                "Artifact upload session was not found.");
    }

    private static long ExpectedPartBytes(
        ArtifactUploadSession session,
        int partNumber)
    {
        if (
            partNumber <= 0 ||
            partNumber >
                session.PartCount)
        {
            throw Validation(
                "artifact.upload.part_number_invalid",
                "Upload part number is outside the session range.");
        }

        var consumedBefore =
            (long)(partNumber - 1) *
            session.PartSizeBytes;

        return Math.Min(
            session.ExpectedBytes -
                consumedBefore,
            session.PartSizeBytes);
    }

    private static void EnsureUploadable(
        ArtifactUploadSession session)
    {
        if (session.ExpiresAtUtc <=
            DateTime.UtcNow)
        {
            throw Validation(
                "artifact.upload.session_expired",
                "Artifact upload session has expired.");
        }

        if (
            session.Status !=
                ArtifactUploadSessionStates.Uploading &&
            session.Status !=
                ArtifactUploadSessionStates.Created)
        {
            throw Validation(
                "artifact.upload.session_not_uploadable",
                "Artifact upload session is not accepting parts.");
        }

        if (string.IsNullOrWhiteSpace(
                session.ProviderSessionId))
        {
            throw Validation(
                "artifact.upload.provider_session_missing",
                "Artifact upload provider session is unavailable.");
        }
    }

    private static void EnsureToken(
        ArtifactUploadSession session,
        Guid expectedToken)
    {
        if (session.ConcurrencyToken !=
            expectedToken)
        {
            throw new ArtifactUploadConcurrencyException(
                "Artifact upload session changed during the operation.");
        }
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Validation(
                "artifact.upload.actor_invalid",
                "Artifact upload requires an attributed security context.");
        }
    }

    private void AddEvent(
        Guid? assessmentId,
        Artifact artifact,
        Guid? versionId,
        string eventType,
        DefinitionActorContext actor,
        object metadata)
    {
        _db.ArtifactLifecycleEvents.Add(
            new ArtifactLifecycleEvent
            {
                AssessmentId =
                    assessmentId,

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    versionId,

                EventType =
                    eventType,

                UserId =
                    actor.UserId,

                ActorOrganizationId =
                    actor.ActorOrganizationId,

                AccessPath =
                    actor.AccessPath,

                Designation =
                    actor.Designation,

                AccessGrantId =
                    actor.AccessGrantId,

                MetadataJson =
                    JsonSerializer.Serialize(
                        metadata),

                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtifactUploadConcurrencyException(
                "Artifact upload data changed during the operation.");
        }
    }

    private async Task<ArtifactUploadSessionResult>
        ResultAsync(
            ArtifactUploadSession session,
            CancellationToken cancellationToken)
    {
        await _db.Entry(session)
            .Collection(x => x.Parts)
            .LoadAsync(
                cancellationToken);

        return Result(
            session);
    }

    private static ArtifactUploadSessionResult Result(
        ArtifactUploadSession session)
    {
        var parts =
            session.Parts ??
            Array.Empty<ArtifactUploadPart>();

        return new ArtifactUploadSessionResult(
            session.Id,
            session.Status,
            session.OrganizationId,
            session.AssessmentId,
            session.ArtifactId,
            session.OperationId,
            session.BatchId,
            session.OriginalFileName,
            session.ContentType,
            session.ExpectedBytes,
            session.PartSizeBytes,
            session.PartCount,
            parts.Count,
            parts.Sum(x => x.ReportedBytes),
            session.ExpiresAtUtc,
            session.ArtifactVersionId,
            session.ConcurrencyToken);
    }

    private static ArtifactUploadCompletionResult
        CompletionResult(
            ArtifactUploadSession session,
            ArtifactVersion version,
            Artifact artifact)
    {
        return new ArtifactUploadCompletionResult(
            session.Id,
            artifact.Id,
            version.Id,
            version.VersionNumber,
            version.StorageState,
            artifact.ConcurrencyToken);
    }

    private static ArtifactUploadValidationException
        Validation(
            string code,
            string message)
    {
        return new ArtifactUploadValidationException(
            code,
            message);
    }
}