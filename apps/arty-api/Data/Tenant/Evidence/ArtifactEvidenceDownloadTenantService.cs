using Arty.Api.Services.Storage;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed class ArtifactEvidenceDownloadTenantService
{
    private static readonly TimeSpan
        AuthorizationLifetime =
            TimeSpan.FromMinutes(5);

    private static readonly TimeSpan
        ProviderClockTolerance =
            TimeSpan.FromSeconds(30);

    private readonly TenantDbContext _db;
    private readonly IArtifactObjectStorage _storage;
    private readonly IArtifactObjectStorageBindingSessionFactory? _bindings;

    public ArtifactEvidenceDownloadTenantService(
        TenantDbContext db,
        IArtifactObjectStorage storage, IArtifactObjectStorageBindingSessionFactory? bindings = null)
    {
        _bindings = bindings;
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));

        _storage =
            storage ??
            throw new ArgumentNullException(
                nameof(storage));
    }

    public async Task<
        ArtifactEvidenceDownloadAuthorizationResult>
        AuthorizeAsync(
            AuthorizeArtifactEvidenceDownloadCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateCommand(
            command);

        /*
         * The boolean supplied by the endpoint may make
         * access stricter, but it can never weaken an
         * ExternalGrant actor into the internal policy.
         */
        var requireExternalVisibility =
            command.RequireExternalVisibility ||
            string.Equals(
                command.Actor.AccessPath,
                AccessPath.ExternalGrant.ToString(),
                StringComparison.Ordinal);

        var governance =
            new ArtifactEvidenceGovernanceTenantService(
                _db);

        var decision =
            requireExternalVisibility
                ? await governance
                    .EvaluateExternalVisibilityAsync(
                        command.TargetOrganizationId,
                        command.AssessmentId,
                        command.ArtifactId,
                        command.ArtifactVersionId,
                        command.NowUtc,
                        cancellationToken)
                : await governance
                    .EvaluateDownloadAsync(
                        command.TargetOrganizationId,
                        command.AssessmentId,
                        command.ArtifactId,
                        command.ArtifactVersionId,
                        command.NowUtc,
                        cancellationToken);

        var (
            isAllowed,
            decisionCode,
            decisionMessage
        ) = decision;

        if (!isAllowed)
        {
            throw new ArtifactEvidenceDownloadDeniedException(
                decisionCode,
                decisionMessage);
        }

        var targetVersion =
            await _db.ArtifactVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            command.ArtifactVersionId &&
                        x.ArtifactId ==
                            command.ArtifactId &&
                        x.Artifact.AssessmentId ==
                            command.AssessmentId,
                    cancellationToken)
            ??
            throw new ArtifactEvidenceDownloadAuthorizationException(
                "Evidence storage identity could not be resolved from the exact target scope.");

        var physicalObject =
            await ResolvePhysicalObjectAsync(
                command,
                targetVersion,
                cancellationToken);

        ValidatePhysicalObject(
            physicalObject);

        var storageRequest =
            new ArtifactObjectStorageDownloadRequest(
                command.TargetOrganizationId,
                physicalObject.StorageObjectKey,
                physicalObject.FileName,
                physicalObject.ContentType,
                physicalObject.FileSizeBytes,
                physicalObject.Sha256Hash,
                AuthorizationLifetime);

        ArtifactObjectStorageDownloadAuthorization
            authorization;

        try
        {
            authorization =
                await (await ArtifactEvidenceStorageRegistration.ResolveAsync(_db, command.TargetOrganizationId, physicalObject.Version, _storage, _bindings, cancellationToken)).AuthorizeDownloadAsync(
                    storageRequest,
                    cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (ArtifactObjectStorageUnavailableException)
        {
            throw;
        }
        catch (NotSupportedException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Artifact download authorization failed in the configured storage provider.",
                    exception);
        }

        ValidateProviderAuthorization(
            authorization,
            command.NowUtc);

        var auditDetails =
            new DownloadAuditDetails(
                physicalObject.FileName,
                physicalObject.FileSizeBytes,
                physicalObject.Sha256Hash,
                authorization.ExpiresAtUtc,
                requireExternalVisibility);

        _db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .Add(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        ArtifactEvidenceGovernanceEventTypes
                            .DownloadAuthorized,

                    AssessmentId =
                        command.AssessmentId,

                    ArtifactId =
                        command.ArtifactId,

                    ArtifactVersionId =
                        command.ArtifactVersionId,

                    UserId = command.Actor.UserId.GetValueOrDefault(),

                    ActorOrganizationId = command.Actor.ActorOrganizationId.GetValueOrDefault(),

                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    AccessPath =
                        command.Actor.AccessPath!,

                    Designation =
                        command.Actor.Designation,

                    AccessGrantId =
                        command.Actor.AccessGrantId,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            auditDetails),

                    OccurredAtUtc =
                        command.NowUtc
                });

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            /*
             * A signed authorization is not returned when
             * the authorization event cannot be audited.
             */
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Artifact download authorization could not be audited.",
                    exception);
        }

        var responseHeaders =
            authorization.RequiredHeaders
                .ToDictionary(
                    x => x.Key,
                    x => x.Value,
                    StringComparer.OrdinalIgnoreCase);

        return new
            ArtifactEvidenceDownloadAuthorizationResult(
                authorization.DownloadUri,
                authorization.ExpiresAtUtc,
                responseHeaders,
                physicalObject.FileName,
                physicalObject.ContentType,
                physicalObject.FileSizeBytes,
                physicalObject.Sha256Hash);
    }

    private async Task<PhysicalEvidenceObject>
        ResolvePhysicalObjectAsync(
            AuthorizeArtifactEvidenceDownloadCommand
                command,
            ArtifactVersion targetVersion,
            CancellationToken cancellationToken)
    {
        /*
         * Resolve a lineage by target version first.
         * If one exists but any redundant target scope
         * differs, that is corruption/tampering rather
         * than a reason to fall back to direct evidence.
         */
        var lineage =
            await _db
                .Set<ArtifactEvidenceReuseLineage>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetArtifactVersionId ==
                            command.ArtifactVersionId,
                    cancellationToken);

        if (lineage is null)
        {
            return new PhysicalEvidenceObject(
                targetVersion,
                targetVersion.StorageObjectKey,
                targetVersion.FileName,
                targetVersion.ContentType,
                targetVersion.FileSizeBytes,
                targetVersion.Sha256Hash);
        }

        if (
            lineage.TargetOrganizationId !=
                command.TargetOrganizationId ||
            lineage.TargetAssessmentId !=
                command.AssessmentId ||
            lineage.TargetArtifactId !=
                command.ArtifactId ||
            lineage.TargetArtifactVersionId !=
                command.ArtifactVersionId
        )
        {
            throw LineageIntegrityFailure();
        }

        if (
            !MatchesLineageSnapshot(
                targetVersion,
                lineage)
        )
        {
            throw LineageIntegrityFailure();
        }

        var sourceVersion =
            await _db.ArtifactVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            lineage
                                .SourceArtifactVersionId &&
                        x.ArtifactId ==
                            lineage.SourceArtifactId &&
                        x.Artifact.AssessmentId ==
                            lineage.SourceAssessmentId,
                    cancellationToken);

        if (
            sourceVersion is null ||
            !MatchesLineageSnapshot(
                sourceVersion,
                lineage)
        )
        {
            throw LineageIntegrityFailure();
        }

        return new PhysicalEvidenceObject(
            sourceVersion,
            lineage.SourceStorageObjectKeySnapshot,
            lineage.SourceFileNameSnapshot,
            lineage.SourceContentTypeSnapshot,
            lineage.SourceFileSizeBytesSnapshot,
            lineage.SourceSha256Snapshot);
    }

    private static bool MatchesLineageSnapshot(
        ArtifactVersion version,
        ArtifactEvidenceReuseLineage lineage)
    {
        return
            string.Equals(
                version.StorageObjectKey,
                lineage.SourceStorageObjectKeySnapshot,
                StringComparison.Ordinal) &&
            string.Equals(
                version.FileName,
                lineage.SourceFileNameSnapshot,
                StringComparison.Ordinal) &&
            string.Equals(
                version.ContentType,
                lineage.SourceContentTypeSnapshot,
                StringComparison.Ordinal) &&
            version.FileSizeBytes ==
                lineage.SourceFileSizeBytesSnapshot &&
            string.Equals(
                version.Sha256Hash,
                lineage.SourceSha256Snapshot,
                StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidatePhysicalObject(
        PhysicalEvidenceObject value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value.StorageObjectKey) ||
            value.StorageObjectKey.Length > 4096 ||
            ContainsControlCharacters(
                value.StorageObjectKey)
        )
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Persisted evidence storage identity is invalid.");
        }

        if (
            string.IsNullOrWhiteSpace(
                value.FileName) ||
            value.FileName.Length > 512 ||
            ContainsControlCharacters(
                value.FileName)
        )
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Persisted evidence file name is invalid.");
        }

        if (
            string.IsNullOrWhiteSpace(
                value.ContentType) ||
            value.ContentType.Length > 256 ||
            ContainsControlCharacters(
                value.ContentType)
        )
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Persisted evidence content type is invalid.");
        }

        if (value.FileSizeBytes <= 0)
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Persisted evidence size is invalid.");
        }

        if (!IsSha256(value.Sha256Hash))
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Persisted evidence integrity hash is invalid.");
        }
    }

    private static void ValidateProviderAuthorization(
        ArtifactObjectStorageDownloadAuthorization
            authorization,
        DateTime nowUtc)
    {
        if (authorization is null)
        {
            throw ProviderResponseFailure();
        }

        if (
            string.IsNullOrWhiteSpace(
                authorization.DownloadUri) ||
            authorization.DownloadUri.Length > 8192
        )
        {
            throw ProviderResponseFailure();
        }

        if (
            !Uri.TryCreate(
                authorization.DownloadUri,
                UriKind.Absolute,
                out var uri) ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(
                uri.UserInfo)
        )
        {
            throw ProviderResponseFailure();
        }

        if (
            authorization.ExpiresAtUtc.Kind !=
                DateTimeKind.Utc ||
            authorization.ExpiresAtUtc <=
                nowUtc ||
            authorization.ExpiresAtUtc >
                nowUtc +
                    AuthorizationLifetime +
                    ProviderClockTolerance
        )
        {
            throw ProviderResponseFailure();
        }

        if (
            authorization.RequiredHeaders is null ||
            authorization.RequiredHeaders.Count > 32
        )
        {
            throw ProviderResponseFailure();
        }

        var headerNames =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (
            var header in
                authorization.RequiredHeaders
        )
        {
            if (
                string.IsNullOrWhiteSpace(
                    header.Key) ||
                header.Key.Length > 256 ||
                ContainsControlCharacters(
                    header.Key) ||
                header.Key.Any(
                    char.IsWhiteSpace) ||
                header.Key.Contains(
                    ':')
            )
            {
                throw ProviderResponseFailure();
            }

            if (
                header.Value is null ||
                header.Value.Length > 4096 ||
                ContainsControlCharacters(
                    header.Value)
            )
            {
                throw ProviderResponseFailure();
            }

            if (!headerNames.Add(header.Key))
            {
                throw ProviderResponseFailure();
            }
        }
    }

    private static void ValidateCommand(
        AuthorizeArtifactEvidenceDownloadCommand
            command)
    {
        if (
            command.TargetOrganizationId ==
                Guid.Empty ||
            command.AssessmentId ==
                Guid.Empty ||
            command.ArtifactId ==
                Guid.Empty ||
            command.ArtifactVersionId ==
                Guid.Empty
        )
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Evidence download authorization requires an exact target organization, assessment, artifact, and version.");
        }

        if (
            command.NowUtc.Kind !=
                DateTimeKind.Utc
        )
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Evidence download authorization requires a UTC authorization timestamp.");
        }

        ArgumentNullException.ThrowIfNull(
            command.Actor);

        if (
            !command.Actor.UserId.HasValue ||
                command.Actor.UserId.Value == Guid.Empty ||
                !command.Actor.ActorOrganizationId.HasValue ||
                command.Actor.ActorOrganizationId.Value == Guid.Empty ||
            string.IsNullOrWhiteSpace(
                command.Actor.AccessPath)
        )
        {
            throw new
                ArtifactEvidenceDownloadAuthorizationException(
                    "Evidence download authorization requires an attributed actor security context.");
        }
    }

    private static bool IsSha256(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(value) ||
            value.Length != 64
        )
        {
            return false;
        }

        foreach (var character in value)
        {
            var isHex =
                character is >= '0' and <= '9' ||
                character is >= 'a' and <= 'f' ||
                character is >= 'A' and <= 'F';

            if (!isHex)
            {
                return false;
            }
        }

        return true;
    }

    private static bool ContainsControlCharacters(
        string value)
    {
        foreach (var character in value)
        {
            if (char.IsControl(character))
            {
                return true;
            }
        }

        return false;
    }

    private static
        ArtifactEvidenceDownloadAuthorizationException
        LineageIntegrityFailure()
    {
        return new
            ArtifactEvidenceDownloadAuthorizationException(
                "Evidence reuse lineage failed immutable storage identity validation.");
    }

    private static
        ArtifactEvidenceDownloadAuthorizationException
        ProviderResponseFailure()
    {
        return new
            ArtifactEvidenceDownloadAuthorizationException(
                "The storage provider returned an invalid download authorization.");
    }

    private sealed record PhysicalEvidenceObject(
        ArtifactVersion Version,
        string StorageObjectKey,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string Sha256Hash);

    private sealed record DownloadAuditDetails(
        string FileName,
        long FileSizeBytes,
        string Sha256Hash,
        DateTime ExpiresAtUtc,
        bool ExternalVisibilityRequired);
}
