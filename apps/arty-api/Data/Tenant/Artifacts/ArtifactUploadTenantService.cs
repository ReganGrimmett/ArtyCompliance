using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class ArtifactUploadTenantService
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
        return await StartAdmittedAsync(command, cancellationToken);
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
        return await AuthorizePinnedPartAsync(command, cancellationToken);
    }

    public async Task<ArtifactUploadSessionResult>
        RecordPartAsync(
            RecordArtifactUploadPartCommand command,
            CancellationToken cancellationToken = default)
    {
        return await RecordAdmittedPartAsync(command, cancellationToken);
    }

    public async Task<ArtifactUploadCompletionResult>
        CompleteAsync(
            CompleteArtifactUploadCommand command,
            CancellationToken cancellationToken = default)
    {
        return await CompleteAdmittedAsync(command, cancellationToken);
    }

    public async Task<ArtifactUploadSessionResult>
        AbortAsync(
            AbortArtifactUploadCommand command,
            CancellationToken cancellationToken = default)
    {
        return await AbortAdmittedAsync(command, cancellationToken);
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