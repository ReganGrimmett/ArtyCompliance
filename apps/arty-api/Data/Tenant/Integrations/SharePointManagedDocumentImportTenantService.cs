using System.Data;
using System.Text.Json;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Services.Integrations.SharePoint;
using Arty.Application.Integrations.SharePoint;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Data.Tenant.Integrations.SharePoint;

public sealed class SharePointManagedDocumentImportException
    : Exception
{
    public SharePointManagedDocumentImportException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class
    SharePointManagedDocumentImportTenantService
{
    private readonly SharePointIntegrationTenantService
        _integration;

    private readonly SharePointGraphClient
        _graphClient;

    private readonly SharePointFileDownloadService
        _download;

    private readonly ArtifactObjectStorageTransferService
        _storageTransfer;

    private readonly ManagedDocumentRegistryTenantService
        _documents;

    public SharePointManagedDocumentImportTenantService(
        SharePointIntegrationTenantService integration,
        SharePointGraphClient graphClient,
        SharePointFileDownloadService download,
        ArtifactObjectStorageTransferService
            storageTransfer,
        ManagedDocumentRegistryTenantService documents)
    {
        _integration =
            integration;

        _graphClient =
            graphClient;

        _download =
            download;

        _storageTransfer =
            storageTransfer;

        _documents =
            documents;
    }

    public async Task<
        SharePointManagedDocumentImportResult>
        ImportAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            string itemId,
            SharePointManagedDocumentImportRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            request);

        if (
            organizationId ==
                Guid.Empty ||
            connectionId ==
                Guid.Empty ||
            connectionVersionId ==
                Guid.Empty ||
            request.ManagedDocumentId ==
                Guid.Empty ||
            request.ExpectedDocumentConcurrencyToken ==
                Guid.Empty ||
            request.IdempotencyKey ==
                Guid.Empty)
        {
            throw BadRequest(
                "sharepoint.import.identity_required",
                "SharePoint governed import identities and concurrency token are required.");
        }

        itemId =
            SharePointIntegrationRules
                .ValidateItemId(
                    itemId);

        var authorized =
            await _integration
                .ResolveAuthorizedAsync(
                    db,
                    organizationId,
                    connectionId,
                    connectionVersionId,
                    new[]
                    {
                        ArtyPermissions
                            .Integration.Import,
                        ArtyPermissions
                            .Document.Upload
                    },
                    cancellationToken);

        /*
         * Idempotency replay is checked before document
         * concurrency because a successful prior request
         * necessarily changed that document token.
         */
        var existing =
            await FindExistingAsync(
                db,
                organizationId,
                request.ManagedDocumentId,
                request.IdempotencyKey,
                cancellationToken);

        if (existing is not null)
        {
            RequireReplayBinding(
                existing,
                connectionId,
                connectionVersionId,
                itemId,
                request.FileNameOverride);

            return Result(
                existing,
                wasReplay: true);
        }

        var document =
            await db.ManagedDocuments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            request.ManagedDocumentId,
                    cancellationToken);

        if (document is null)
        {
            throw NotFound(
                "sharepoint.import.document_not_found",
                "Managed document was not found.");
        }

        if (
            document.IsArchived ||
            document.IsFinalized)
        {
            throw Conflict(
                "sharepoint.import.document_immutable",
                "Archived or finalized managed documents cannot receive SharePoint imports.");
        }

        if (
            document.ConcurrencyToken !=
                request
                    .ExpectedDocumentConcurrencyToken)
        {
            throw Conflict(
                "sharepoint.import.document_concurrency",
                "Managed document changed before the SharePoint import began.");
        }

        var sourceBefore =
            await _graphClient.GetItemAsync(
                authorized.Connection,
                authorized.Actor,
                itemId,
                cancellationToken);

        SharePointManagedDocumentImportRules
            .ValidateSource(
                sourceBefore);

        var importedFileName =
            SharePointManagedDocumentImportRules
                .ResolveFileName(
                    sourceBefore.Name,
                    request.FileNameOverride);

        var contentType =
            SharePointManagedDocumentImportRules
                .ResolveContentType(
                    sourceBefore.MimeType);

        var sourceFingerprint =
            SharePointManagedDocumentImportRules
                .ComputeSourceFingerprint(
                    authorized.Connection.Profile,
                    sourceBefore);

        await using var downloaded =
            await _download.DownloadAsync(
                authorized,
                itemId,
                sourceBefore.Size!.Value,
                cancellationToken);

        var sourceAfter =
            await _graphClient.GetItemAsync(
                authorized.Connection,
                authorized.Actor,
                itemId,
                cancellationToken);

        SharePointManagedDocumentImportRules
            .RequireSourceUnchanged(
                authorized.Connection.Profile,
                sourceBefore,
                sourceAfter);

        if (
            downloaded.Bytes !=
                sourceBefore.Size.Value)
        {
            throw Conflict(
                "sharepoint.import.source_length_changed",
                "Downloaded SharePoint bytes do not match the governed source snapshot.");
        }

        var stored =
            await _storageTransfer.UploadAsync(
                organizationId,
                request.ManagedDocumentId,
                request.IdempotencyKey,
                sourceFingerprint,
                downloaded.Content,
                downloaded.Bytes,
                downloaded.Sha256,
                cancellationToken);

        try
        {
            await using var transaction =
                await db.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken);

            /*
             * Recheck inside the transaction. Concurrent
             * duplicate calls use the deterministic same
             * storage identity and converge on one ledger
             * record/version.
             */
            existing =
                await FindExistingAsync(
                    db,
                    organizationId,
                    request.ManagedDocumentId,
                    request.IdempotencyKey,
                    cancellationToken);

            if (existing is not null)
            {
                RequireReplayBinding(
                    existing,
                    connectionId,
                    connectionVersionId,
                    itemId,
                    request.FileNameOverride);

                await transaction.RollbackAsync(
                    cancellationToken);

                return Result(
                    existing,
                    wasReplay: true);
            }

            var metadataJson =
                JsonSerializer.Serialize(
                    new
                    {
                        source =
                            new
                            {
                                type =
                                    "SharePoint",
                                connectionId,
                                connectionVersionId,
                                siteId =
                                    authorized
                                        .Connection
                                        .Profile
                                        .SiteId,
                                driveId =
                                    authorized
                                        .Connection
                                        .Profile
                                        .DriveId,
                                itemId =
                                    sourceBefore
                                        .StableItemId,
                                eTag =
                                    sourceBefore.ETag,
                                lastModifiedAtUtc =
                                    sourceBefore
                                        .LastModifiedAtUtc,
                                sourceFingerprint,
                                request.IdempotencyKey
                            }
                    });

            var version =
                await _documents.AddVersionAsync(
                    db,
                    organizationId,
                    request.ManagedDocumentId,
                    new CreateManagedDocumentVersionRequest(
                        request
                            .ExpectedDocumentConcurrencyToken,
                        importedFileName,
                        stored.StorageObjectKey,
                        contentType,
                        downloaded.Bytes,
                        downloaded.Sha256,
                        metadataJson,
                        "Imported from SharePoint."),
                    cancellationToken);

            var importedAtUtc =
                DateTime.UtcNow;

            var import =
                new ManagedDocumentExternalImport
                {
                    TargetOrganizationId =
                        organizationId,

                    ManagedDocumentId =
                        request.ManagedDocumentId,

                    ManagedDocumentVersionId =
                        version.VersionId,

                    IdempotencyKey =
                        request.IdempotencyKey,

                    ConnectionId =
                        connectionId,

                    ConnectionVersionId =
                        connectionVersionId,

                    SourceSiteId =
                        authorized.Connection
                            .Profile.SiteId,

                    SourceDriveId =
                        authorized.Connection
                            .Profile.DriveId,

                    SourceItemId =
                        sourceBefore.StableItemId,

                    SourceETag =
                        sourceBefore.ETag!,

                    SourceLastModifiedAtUtc =
                        sourceBefore
                            .LastModifiedAtUtc?
                            .UtcDateTime,

                    SourceFileName =
                        sourceBefore.Name,

                    ImportedFileName =
                        importedFileName,

                    ContentType =
                        contentType,

                    FileSizeBytes =
                        downloaded.Bytes,

                    SourceFingerprint =
                        sourceFingerprint,

                    ImportedSha256 =
                        downloaded.Sha256,

                    StorageObjectKey =
                        stored.StorageObjectKey,

                    VersionNumber =
                        version.VersionNumber,

                    SecurityState =
                        version.SecurityState,

                    ImportedByUserId =
                        authorized.Actor.UserId,

                    ActorOrganizationId =
                        authorized.Actor
                            .ActorOrganizationId,

                    AccessPath =
                        authorized.Actor
                            .AccessPath.ToString(),

                    Designation =
                        authorized.Actor
                            .Designation?.ToString(),

                    AccessGrantId =
                        authorized.Actor
                            .AccessGrantId,

                    ImportedAtUtc =
                        importedAtUtc
                };

            db.ManagedDocumentExternalImports.Add(
                import);

            await db.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return Result(
                import,
                wasReplay: false);
        }
        catch (Exception exception)
            when (
                IsDatabaseRace(exception))
        {
            db.ChangeTracker.Clear();

            existing =
                await FindExistingAsync(
                    db,
                    organizationId,
                    request.ManagedDocumentId,
                    request.IdempotencyKey,
                    cancellationToken);

            if (existing is not null)
            {
                RequireReplayBinding(
                    existing,
                    connectionId,
                    connectionVersionId,
                    itemId,
                    request.FileNameOverride);

                return Result(
                    existing,
                    wasReplay: true);
            }

            throw Conflict(
                "sharepoint.import.concurrent_conflict",
                "A concurrent SharePoint import changed the target document. Retry with the current document state.");
        }
    }

    private static async Task<
        ManagedDocumentExternalImport?>
        FindExistingAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            Guid idempotencyKey,
            CancellationToken cancellationToken)
    {
        return await db
            .ManagedDocumentExternalImports
            .AsNoTracking()
            .SingleOrDefaultAsync(
                value =>
                    value.TargetOrganizationId ==
                        organizationId &&
                    value.ManagedDocumentId ==
                        documentId &&
                    value.IdempotencyKey ==
                        idempotencyKey,
                cancellationToken);
    }

    private static void RequireReplayBinding(
        ManagedDocumentExternalImport existing,
        Guid connectionId,
        Guid connectionVersionId,
        string itemId,
        string? fileNameOverride)
    {
        if (
            existing.ConnectionId !=
                connectionId ||
            existing.ConnectionVersionId !=
                connectionVersionId ||
            !string.Equals(
                existing.SourceItemId,
                itemId,
                StringComparison.Ordinal) ||
            (
                !string.IsNullOrWhiteSpace(
                    fileNameOverride) &&
                !string.Equals(
                    existing.ImportedFileName,
                    fileNameOverride.Trim(),
                    StringComparison.Ordinal)
            ))
        {
            throw Conflict(
                "sharepoint.import.idempotency_conflict",
                "The idempotency key is already bound to a different SharePoint import request.");
        }
    }

    private static bool IsDatabaseRace(
        Exception exception)
    {
        for (
            Exception? current = exception;
            current is not null;
            current = current.InnerException)
        {
            if (
                current is PostgresException postgres &&
                (
                    postgres.SqlState ==
                        "23505" ||
                    postgres.SqlState ==
                        "40001"
                ))
            {
                return true;
            }
        }

        return false;
    }

    private static
        SharePointManagedDocumentImportResult
        Result(
            ManagedDocumentExternalImport import,
            bool wasReplay)
    {
        return new SharePointManagedDocumentImportResult(
            import.Id,
            import.ManagedDocumentId,
            import.ManagedDocumentVersionId,
            import.VersionNumber,
            import.SecurityState,
            import.ImportedFileName,
            import.ContentType,
            import.FileSizeBytes,
            import.ImportedSha256,
            import.SourceItemId,
            import.SourceETag,
            import.SourceFingerprint,
            import.ImportedAtUtc,
            wasReplay);
    }

    private static
        SharePointManagedDocumentImportException
        BadRequest(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static
        SharePointManagedDocumentImportException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static
        SharePointManagedDocumentImportException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);
}