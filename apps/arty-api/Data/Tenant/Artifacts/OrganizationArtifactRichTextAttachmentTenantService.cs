using System.IO.Compression;
using System.Security.Cryptography;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class
    OrganizationArtifactRichTextAttachmentTenantService
{
    public const string
        InspectorHttpClientName =
            "ArtyRichTextAssetInspector";

    private static readonly TimeSpan
        ViewAuthorizationLifetime =
            TimeSpan.FromMinutes(5);

    private static readonly Regex
        Sha256Pattern =
            new(
                "^[a-fA-F0-9]{64}$",
                RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(
                    100));

    private static readonly
        IReadOnlyDictionary<
            string,
            string>
        AllowedAttachmentTypes =
            new Dictionary<
                string,
                string>(
                StringComparer.OrdinalIgnoreCase)
            {
                [".pdf"] =
                    "application/pdf",

                [".docx"] =
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document",

                [".xlsx"] =
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",

                [".pptx"] =
                    "application/vnd.openxmlformats-officedocument.presentationml.presentation"
            };
    private readonly TenantDbContext
        _db;

    private readonly IArtifactObjectStorage
        _storage;

    private readonly IArtifactMalwareScanner
        _scanner;

    private readonly IHttpClientFactory
        _httpClientFactory;

    private readonly
        OrganizationArtifactRichTextAttachmentLimits
        _limits;

    public OrganizationArtifactRichTextAttachmentTenantService(
        TenantDbContext db,
        IArtifactObjectStorage storage,
        IArtifactMalwareScanner scanner,
        IHttpClientFactory httpClientFactory,
        OrganizationArtifactRichTextAttachmentLimits?
            limits = null)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));

        _storage =
            storage ??
            throw new ArgumentNullException(
                nameof(storage));

        _scanner =
            scanner ??
            throw new ArgumentNullException(
                nameof(scanner));

        _httpClientFactory =
            httpClientFactory ??
            throw new ArgumentNullException(
                nameof(httpClientFactory));

        _limits =
            (
                limits ??
                OrganizationArtifactRichTextAttachmentLimits
                    .Default
            ).Validate();
    }

    public async Task<
        OrganizationArtifactRichTextAttachmentResult>
        StartAsync(
            StartOrganizationArtifactRichTextAttachmentCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        if (
            command.OrganizationId ==
                Guid.Empty ||
            command.ArtifactId ==
                Guid.Empty ||
            command.OperationId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.rich_text_attachment.identity_required",
                "Organization, Artifact, and operation identifiers are required.");
        }

        var file =
            NormalizeFile(
                command.FileName,
                command.ContentType,
                command.FileSizeBytes,
                command.ExpectedSha256);

        var artifact =
            await RequireArtifactAsync(
                command.OrganizationId,
                command.ArtifactId,
                requireMutable:
                    true,
                cancellationToken);

        var existing =
            await _db
                .OrganizationArtifactRichTextAttachments
                .Include(
                    x => x.Parts)
                .SingleOrDefaultAsync(
                    x =>
                        x.OrganizationId ==
                            command.OrganizationId &&
                        x.ArtifactId ==
                            artifact.Id &&
                        x.OperationId ==
                            command.OperationId,
                    cancellationToken);

        if (existing is not null)
        {
            EnsureOperationMatches(
                existing,
                file);

            if (
                string.Equals(
                    existing.Status,
                    OrganizationArtifactRichTextAttachmentStatuses
                        .Failed,
                    StringComparison.Ordinal) &&
                string.IsNullOrWhiteSpace(
                    existing.ProviderSessionId) &&
                !existing.CompletedAtUtc.HasValue)
            {
                existing.Status =
                    OrganizationArtifactRichTextAttachmentStatuses
                        .Created;

                existing.ExpiresAtUtc =
                    DateTime.UtcNow.Add(
                        _limits.SessionLifetime);

                existing.ConcurrencyToken =
                    Guid.NewGuid();

                await SaveAsync(
                    cancellationToken);

                return await BeginStorageAsync(
                    existing,
                    cancellationToken);
            }

            return Result(
                existing);
        }

        var partCountLong =
            (
                file.FileSizeBytes +
                _limits.PartSizeBytes -
                1L
            ) /
            _limits.PartSizeBytes;

        if (
            partCountLong <= 0 ||
            partCountLong >
                _limits.MaximumPartCount)
        {
            throw Validation(
                "artifact.rich_text_attachment.part_count_invalid",
                "Attachment upload requires an unsupported number of storage parts.");
        }

        var asset =
            new OrganizationArtifactRichTextAttachment
            {
                OrganizationId =
                    command.OrganizationId,

                ArtifactId =
                    artifact.Id,

                OperationId =
                    command.OperationId,

                Status =
                    OrganizationArtifactRichTextAttachmentStatuses
                        .Created,

                SecurityState =
                    OrganizationArtifactRichTextAttachmentSecurityStates
                        .Quarantined,

                OriginalFileName =
                    file.FileName,

                NormalizedExtension =
                    file.Extension,

                ContentType =
                    file.ContentType,

                ExpectedBytes =
                    file.FileSizeBytes,

                ExpectedSha256 =
                    file.Sha256,

                PartSizeBytes =
                    _limits.PartSizeBytes,

                PartCount =
                    checked(
                        (int)partCountLong),

                CreatedByUserId =
                    command.Actor.UserId!.Value,

                ActorOrganizationId =
                    command.Actor.ActorOrganizationId,

                AccessPath =
                    command.Actor.AccessPath!,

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

        asset.StorageObjectKey =
            CreateStorageObjectKey(
                asset.OrganizationId,
                asset.ArtifactId,
                asset.Id);

        _db.OrganizationArtifactRichTextAttachments
            .Add(
                asset);

        AddEvent(
            artifact.Id,
            "artifact.rich_text_attachment.upload_started",
            command.Actor,
            new
            {
                AttachmentId =
                    asset.Id,
                asset.OriginalFileName,
                asset.ContentType,
                asset.ExpectedBytes
            });

        await SaveAsync(
            cancellationToken);

        return await BeginStorageAsync(
            asset,
            cancellationToken);
    }

    public async Task<
        OrganizationArtifactRichTextAttachmentResult>
        GetAsync(
            Guid organizationId,
            Guid artifactId,
            Guid attachmentId,
            CancellationToken cancellationToken =
                default)
    {
        var asset =
            await RequireAssetAsync(
                organizationId,
                artifactId,
                attachmentId,
                includeParts:
                    true,
                cancellationToken);

        return Result(
            asset);
    }

    public async Task<
        ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            AuthorizeOrganizationArtifactRichTextAttachmentPartCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ValidateActor(
            command.Actor);

        await RequireArtifactAsync(
            command.OrganizationId,
            command.ArtifactId,
            requireMutable:
                true,
            cancellationToken);
        var asset =
            await RequireAssetAsync(
                command.OrganizationId,
                command.ArtifactId,
                command.AttachmentId,
                includeParts:
                    false,
                cancellationToken);

        EnsureUploadable(
            asset);

        return await _storage
            .AuthorizePartAsync(
                new ArtifactObjectStoragePartRequest(
                    command.OrganizationId,
                    asset.Id,
                    asset.ProviderSessionId!,
                    asset.StorageObjectKey,
                    command.PartNumber,
                    ExpectedPartBytes(
                        asset,
                        command.PartNumber)),
                cancellationToken);
    }

    public async Task<
        OrganizationArtifactRichTextAttachmentResult>
        RecordPartAsync(
            RecordOrganizationArtifactRichTextAttachmentPartCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ValidateActor(
            command.Actor);

        await RequireArtifactAsync(
            command.OrganizationId,
            command.ArtifactId,
            requireMutable:
                true,
            cancellationToken);
        var asset =
            await RequireAssetAsync(
                command.OrganizationId,
                command.ArtifactId,
                command.AttachmentId,
                includeParts:
                    true,
                cancellationToken);

        EnsureUploadable(
            asset);

        var expectedBytes =
            ExpectedPartBytes(
                asset,
                command.PartNumber);

        if (
            command.Bytes !=
                expectedBytes)
        {
            throw Validation(
                "artifact.rich_text_attachment.part_size_mismatch",
                "Reported attachment upload part size does not match the expected size.");
        }

        if (
            !IsSha256(
                command.Sha256))
        {
            throw Validation(
                "artifact.rich_text_attachment.part_sha256_invalid",
                "Attachment upload part SHA-256 is invalid.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.ProviderETag) ||
            command.ProviderETag.Length >
                1000)
        {
            throw Validation(
                "artifact.rich_text_attachment.part_etag_invalid",
                "Attachment upload part ETag is invalid.");
        }

        var normalizedSha256 =
            command.Sha256.Trim()
                .ToLowerInvariant();

        var existing =
            asset.Parts
                .SingleOrDefault(
                    x =>
                        x.PartNumber ==
                            command.PartNumber);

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
                    "artifact.rich_text_attachment.part_conflict",
                    "Attachment upload part was already recorded with different integrity metadata.");
            }

            return Result(
                asset);
        }

        _db.OrganizationArtifactRichTextAttachmentParts
            .Add(
                new
                    OrganizationArtifactRichTextAttachmentPart
                {
                    OrganizationArtifactRichTextAttachmentId =
                        asset.Id,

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

        asset.UpdatedAtUtc =
            DateTime.UtcNow;

        asset.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            cancellationToken);

        return await GetAsync(
            command.OrganizationId,
            command.ArtifactId,
            command.AttachmentId,
            cancellationToken);
    }

    public async Task<
        OrganizationArtifactRichTextAttachmentResult>
        CompleteAsync(
            CompleteOrganizationArtifactRichTextAttachmentCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ValidateActor(
            command.Actor);

        await RequireArtifactAsync(
            command.OrganizationId,
            command.ArtifactId,
            requireMutable:
                true,
            cancellationToken);
        var asset =
            await RequireAssetAsync(
                command.OrganizationId,
                command.ArtifactId,
                command.AttachmentId,
                includeParts:
                    true,
                cancellationToken);

        if (
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Released,
                StringComparison.Ordinal) ||
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Rejected,
                StringComparison.Ordinal))
        {
            return Result(
                asset);
        }

        if (
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Quarantined,
                StringComparison.Ordinal))
        {
            return await VerifyAndStartScanAsync(
                asset,
                command.Actor,
                cancellationToken);
        }

        EnsureUploadable(
            asset);

        EnsureToken(
            asset,
            command.ExpectedConcurrencyToken);

        var completedParts =
            asset.Parts
                .OrderBy(
                    x => x.PartNumber)
                .ToArray();

        if (
            completedParts.Length !=
                asset.PartCount)
        {
            throw Validation(
                "artifact.rich_text_attachment.parts_incomplete",
                "All attachment upload parts must be recorded before completion.");
        }

        for (
            var partNumber = 1;
            partNumber <=
                asset.PartCount;
            partNumber++)
        {
            var part =
                completedParts[
                    partNumber - 1];

            if (
                part.PartNumber !=
                    partNumber ||
                part.ReportedBytes !=
                    ExpectedPartBytes(
                        asset,
                        partNumber))
            {
                throw Validation(
                    "artifact.rich_text_attachment.parts_invalid",
                    "Attachment upload part sequence or size is invalid.");
            }
        }

        if (
            completedParts.Sum(
                x => x.ReportedBytes) !=
                asset.ExpectedBytes)
        {
            throw Validation(
                "artifact.rich_text_attachment.total_size_mismatch",
                "Attachment upload parts do not equal the expected total size.");
        }

        var stored =
            await _storage.CompleteAsync(
                new ArtifactObjectStorageCompletionRequest(
                    asset.OrganizationId,
                    asset.Id,
                    asset.ProviderSessionId!,
                    asset.StorageObjectKey,
                    completedParts
                        .Select(
                            x =>
                                new
                                    ArtifactObjectStorageCompletedPart(
                                        x.PartNumber,
                                        x.ReportedBytes,
                                        x.Sha256,
                                        x.ProviderETag))
                        .ToArray()),
                cancellationToken);

        if (
            !string.Equals(
                stored.StorageObjectKey,
                asset.StorageObjectKey,
                StringComparison.Ordinal) ||
            stored.Bytes !=
                asset.ExpectedBytes ||
            !string.Equals(
                stored.Sha256,
                asset.ExpectedSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw Validation(
                "artifact.rich_text_attachment.storage_integrity_mismatch",
                "Object-storage completion did not match the exact image integrity contract.");
        }

        asset.ObjectVersion =
            Normalize(
                stored.ObjectVersion,
                1000);

        asset.Status =
            OrganizationArtifactRichTextAttachmentStatuses
                .Quarantined;

        asset.SecurityState =
            OrganizationArtifactRichTextAttachmentSecurityStates
                .Quarantined;

        asset.CompletedAtUtc =
            DateTime.UtcNow;

        asset.UpdatedAtUtc =
            asset.CompletedAtUtc;

        asset.ConcurrencyToken =
            Guid.NewGuid();

        AddEvent(
            asset.ArtifactId,
            "artifact.rich_text_attachment.quarantined",
            command.Actor,
            new
            {
                AttachmentId =
                    asset.Id,
                asset.ExpectedBytes,
                asset.ExpectedSha256
            });

        /*
         * Persist quarantine BEFORE performing any readback or
         * scanner operation. A provider/scanner outage leaves
         * the object fail-closed and recoverable.
         */
        await SaveAsync(
            cancellationToken);

        return await VerifyAndStartScanAsync(
            asset,
            command.Actor,
            cancellationToken);
    }

    public async Task<
        OrganizationArtifactRichTextAttachmentResult>
        RetryScanAsync(
            RetryOrganizationArtifactRichTextAttachmentScanCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ValidateActor(
            command.Actor);

        var asset =
            await RequireAssetAsync(
                command.OrganizationId,
                command.ArtifactId,
                command.AttachmentId,
                includeParts:
                    false,
                cancellationToken);

        if (
            !string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Quarantined,
                StringComparison.Ordinal) ||
            !asset.SignatureVerified)
        {
            throw Validation(
                "artifact.rich_text_attachment.scan_retry_invalid",
                "Only signature-verified quarantined images can retry malware scanning.");
        }

        if (
            string.Equals(
                asset.ScanStatus,
                ArtifactMalwareScanStates
                    .Running,
                StringComparison.Ordinal))
        {
            return Result(
                asset);
        }

        return await StartScanAsync(
            asset,
            command.Actor,
            cancellationToken);
    }

    public async Task<
        OrganizationArtifactRichTextAttachmentResult>
        RefreshScanAsync(
            RefreshOrganizationArtifactRichTextAttachmentScanCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ValidateActor(
            command.Actor);

        var asset =
            await RequireAssetAsync(
                command.OrganizationId,
                command.ArtifactId,
                command.AttachmentId,
                includeParts:
                    false,
                cancellationToken);

        if (
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Released,
                StringComparison.Ordinal) ||
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Rejected,
                StringComparison.Ordinal))
        {
            return Result(
                asset);
        }

        if (
            !string.Equals(
                asset.ScanStatus,
                ArtifactMalwareScanStates.Running,
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(
                asset.ProviderScanId) ||
            !asset.MalwareScanId.HasValue)
        {
            throw Validation(
                "artifact.rich_text_attachment.scan_not_running",
                "Image malware scan is not currently running.");
        }

        var providerResult =
            await _scanner.GetResultAsync(
                ScannerRequest(
                    asset),
                asset.ProviderScanId,
                cancellationToken);

        var verification =
            ArtifactMalwareScanResultVerifier
                .Verify(
                    asset.StorageObjectKey,
                    asset.ExpectedBytes,
                    asset.ExpectedSha256,
                    providerResult);

        asset.EngineName =
            Normalize(
                providerResult.EngineName,
                250);

        asset.EngineVersion =
            Normalize(
                providerResult.EngineVersion,
                250);

        asset.SignatureVersion =
            Normalize(
                providerResult.SignatureVersion,
                250);

        asset.DetectionName =
            Normalize(
                providerResult.DetectionName,
                500);

        asset.VerifiedStorageObjectKey =
            Normalize(
                providerResult.StorageObjectKey,
                900);

        asset.VerifiedBytes =
            providerResult.Bytes;

        asset.VerifiedSha256 =
            NormalizeSha256(
                providerResult.Sha256);

        asset.UpdatedAtUtc =
            DateTime.UtcNow;

        if (!verification.IsValid)
        {
            asset.ScanStatus =
                ArtifactMalwareScanStates.Error;

            asset.ScanErrorCode =
                "artifact.rich_text_attachment.scan_identity_mismatch";

            asset.ScanErrorMessage =
                string.Join(
                    " ",
                    verification.Errors);

            asset.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            throw Validation(
                asset.ScanErrorCode,
                "Malware scanner result did not match the exact quarantined image.");
        }

        if (
            providerResult.Status ==
                ArtifactMalwareScanStates.Pending ||
            providerResult.Status ==
                ArtifactMalwareScanStates.Running)
        {
            asset.ScanStatus =
                ArtifactMalwareScanStates.Running;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            return Result(
                asset);
        }

        if (
            providerResult.Status ==
                ArtifactMalwareScanStates.Error)
        {
            asset.ScanStatus =
                ArtifactMalwareScanStates.Error;

            asset.ScanErrorCode =
                Normalize(
                    providerResult.ErrorCode,
                    250) ??
                "artifact.rich_text_attachment.scan_failed";

            asset.ScanErrorMessage =
                Normalize(
                    providerResult.ErrorMessage,
                    2000);

            asset.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            return Result(
                asset);
        }

        if (
            providerResult.Status ==
                ArtifactMalwareScanStates.Clean)
        {
            asset.ScanStatus =
                ArtifactMalwareScanStates.Clean;

            asset.Status =
                OrganizationArtifactRichTextAttachmentStatuses
                    .Released;

            asset.SecurityState =
                OrganizationArtifactRichTextAttachmentSecurityStates
                    .Released;

            asset.ReleasedAtUtc =
                providerResult.ObservedAtUtc;

            asset.ScanErrorCode =
                null;

            asset.ScanErrorMessage =
                null;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            AddEvent(
                asset.ArtifactId,
                "artifact.rich_text_attachment.released",
                command.Actor,
                new
                {
                    AttachmentId =
                        asset.Id,
                    asset.EngineName,
                    asset.SignatureVersion
                });

            await SaveAsync(
                cancellationToken);

            return Result(
                asset);
        }

        if (
            providerResult.Status ==
                ArtifactMalwareScanStates.Malicious)
        {
            asset.ScanStatus =
                ArtifactMalwareScanStates.Malicious;

            asset.Status =
                OrganizationArtifactRichTextAttachmentStatuses
                    .Rejected;

            asset.SecurityState =
                OrganizationArtifactRichTextAttachmentSecurityStates
                    .Rejected;

            asset.RejectedAtUtc =
                providerResult.ObservedAtUtc;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            AddEvent(
                asset.ArtifactId,
                "artifact.rich_text_attachment.rejected",
                command.Actor,
                new
                {
                    AttachmentId =
                        asset.Id,
                    asset.EngineName,
                    asset.SignatureVersion,
                    asset.DetectionName
                });

            await SaveAsync(
                cancellationToken);

            return Result(
                asset);
        }

        throw Validation(
            "artifact.rich_text_attachment.scan_status_invalid",
            "Malware scanner returned an unsupported image status.");
    }

    public async Task<
        OrganizationArtifactRichTextAttachmentViewAuthorizationResult>
        AuthorizeViewAsync(
            AuthorizeOrganizationArtifactRichTextAttachmentViewCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ValidateActor(
            command.Actor);

        var asset =
            await RequireAssetAsync(
                command.OrganizationId,
                command.ArtifactId,
                command.AttachmentId,
                includeParts:
                    false,
                cancellationToken);

        if (
            !string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Released,
                StringComparison.Ordinal) ||
            !string.Equals(
                asset.SecurityState,
                OrganizationArtifactRichTextAttachmentSecurityStates
                    .Released,
                StringComparison.Ordinal) ||
            !string.Equals(
                asset.ScanStatus,
                ArtifactMalwareScanStates.Clean,
                StringComparison.Ordinal) ||
            !asset.SignatureVerified ||
            !asset.SignatureVerifiedAtUtc.HasValue)
        {
            throw Validation(
                "artifact.rich_text_attachment.not_released",
                "Only signature-verified malware-clean images can be rendered.");
        }

        var authorization =
            await _storage.AuthorizeDownloadAsync(
                new ArtifactObjectStorageDownloadRequest(
                    asset.OrganizationId,
                    asset.StorageObjectKey,
                    asset.OriginalFileName,
                    asset.ContentType,
                    asset.ExpectedBytes,
                    asset.ExpectedSha256,
                    ViewAuthorizationLifetime),
                cancellationToken);

        ValidateDownloadAuthorization(
            authorization,
            DateTime.UtcNow,
            ViewAuthorizationLifetime);

        return new
            OrganizationArtifactRichTextAttachmentViewAuthorizationResult(
                asset.Id,
                asset.ArtifactId,
                asset.ContentType,
                asset.ExpectedBytes,
                asset.ExpectedSha256,
                authorization.DownloadUri,
                authorization.ExpiresAtUtc,
                authorization.RequiredHeaders);
    }

    public async Task<
        OrganizationArtifactRichTextAttachmentResult>
        AbortAsync(
            AbortOrganizationArtifactRichTextAttachmentCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ValidateActor(
            command.Actor);

        var asset =
            await RequireAssetAsync(
                command.OrganizationId,
                command.ArtifactId,
                command.AttachmentId,
                includeParts:
                    false,
                cancellationToken);

        if (
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Aborted,
                StringComparison.Ordinal))
        {
            return Result(
                asset);
        }

        if (
            asset.CompletedAtUtc.HasValue)
        {
            throw Validation(
                "artifact.rich_text_attachment.completed_abort_forbidden",
                "Completed rich-text attachment uploads cannot be aborted.");
        }

        EnsureToken(
            asset,
            command.ExpectedConcurrencyToken);

        if (
            !string.IsNullOrWhiteSpace(
                asset.ProviderSessionId))
        {
            await _storage.AbortAsync(
                asset.OrganizationId,
                asset.Id,
                asset.ProviderSessionId,
                asset.StorageObjectKey,
                cancellationToken);
        }

        asset.Status =
            OrganizationArtifactRichTextAttachmentStatuses
                .Aborted;

        asset.AbortedAtUtc =
            DateTime.UtcNow;

        asset.UpdatedAtUtc =
            asset.AbortedAtUtc;

        asset.ConcurrencyToken =
            Guid.NewGuid();

        AddEvent(
            asset.ArtifactId,
            "artifact.rich_text_attachment.upload_aborted",
            command.Actor,
            new
            {
                AttachmentId =
                    asset.Id
            });

        await SaveAsync(
            cancellationToken);

        return Result(
            asset);
    }

    private async Task<
        OrganizationArtifactRichTextAttachmentResult>
        VerifyAndStartScanAsync(
            OrganizationArtifactRichTextAttachment asset,
            DefinitionActorContext actor,
            CancellationToken cancellationToken)
    {
        if (!asset.SignatureVerified)
        {
            var signatureValid =
                await VerifyStoredAttachmentSignatureAsync(
                    asset,
                    cancellationToken);

            if (!signatureValid)
            {
                asset.Status =
                    OrganizationArtifactRichTextAttachmentStatuses
                        .Rejected;

                asset.SecurityState =
                    OrganizationArtifactRichTextAttachmentSecurityStates
                        .Rejected;

                asset.RejectedAtUtc =
                    DateTime.UtcNow;

                asset.ScanStatus =
                    null;

                asset.ScanErrorCode =
                    "artifact.rich_text_attachment.signature_invalid";

                asset.ScanErrorMessage =
                    "Stored image signature does not match its governed file type.";

                asset.UpdatedAtUtc =
                    asset.RejectedAtUtc;

                asset.ConcurrencyToken =
                    Guid.NewGuid();

                AddEvent(
                    asset.ArtifactId,
                    "artifact.rich_text_attachment.signature_rejected",
                    actor,
                    new
                    {
                        AttachmentId =
                            asset.Id,
                        asset.ContentType
                    });

                await SaveAsync(
                    cancellationToken);

                return Result(
                    asset);
            }

            asset.SignatureVerified =
                true;

            asset.SignatureVerifiedAtUtc =
                DateTime.UtcNow;

            asset.UpdatedAtUtc =
                asset.SignatureVerifiedAtUtc;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);
        }

        if (
            string.Equals(
                asset.ScanStatus,
                ArtifactMalwareScanStates.Running,
                StringComparison.Ordinal))
        {
            return Result(
                asset);
        }

        if (
            string.Equals(
                asset.ScanStatus,
                ArtifactMalwareScanStates.Clean,
                StringComparison.Ordinal) &&
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses.Released,
                StringComparison.Ordinal))
        {
            return Result(
                asset);
        }

        return await StartScanAsync(
            asset,
            actor,
            cancellationToken);
    }

    private async Task<
        OrganizationArtifactRichTextAttachmentResult>
        StartScanAsync(
            OrganizationArtifactRichTextAttachment asset,
            DefinitionActorContext actor,
            CancellationToken cancellationToken)
    {
        asset.ScanAttemptNumber =
            checked(
                asset.ScanAttemptNumber +
                1);

        asset.MalwareScanId =
            Guid.NewGuid();

        asset.ProviderScanId =
            null;

        asset.ScanStatus =
            ArtifactMalwareScanStates.Pending;

        asset.ScanErrorCode =
            null;

        asset.ScanErrorMessage =
            null;

        asset.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            cancellationToken);

        try
        {
            var job =
                await _scanner.StartAsync(
                    ScannerRequest(
                        asset),
                    cancellationToken);

            if (
                string.IsNullOrWhiteSpace(
                    job.ProviderScanId))
            {
                throw new
                    ArtifactMalwareScannerUnavailableException(
                        "Malware scanner returned an invalid provider scan identifier.");
            }

            asset.ProviderScanId =
                job.ProviderScanId.Trim();

            asset.ScanStatus =
                ArtifactMalwareScanStates.Running;

            asset.UpdatedAtUtc =
                DateTime.UtcNow;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            AddEvent(
                asset.ArtifactId,
                "artifact.rich_text_attachment.scan_started",
                actor,
                new
                {
                    AttachmentId =
                        asset.Id,
                    asset.ScanAttemptNumber
                });

            await SaveAsync(
                cancellationToken);

            return Result(
                asset);
        }
        catch (
            ArtifactMalwareScannerUnavailableException
                exception)
        {
            /*
             * Fail closed but retain the quarantined object so a
             * scanner can be configured and the operation retried.
             */
            asset.ScanStatus =
                ArtifactMalwareScanStates.Error;

            asset.ScanErrorCode =
                "artifact.rich_text_attachment.scanner_unavailable";

            asset.ScanErrorMessage =
                exception.Message;

            asset.UpdatedAtUtc =
                DateTime.UtcNow;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            return Result(
                asset);
        }
    }

    private async Task<bool>
        VerifyStoredAttachmentSignatureAsync(
            OrganizationArtifactRichTextAttachment
                asset,
            CancellationToken cancellationToken)
    {
        var authorization =
            await _storage.AuthorizeDownloadAsync(
                new ArtifactObjectStorageDownloadRequest(
                    asset.OrganizationId,
                    asset.StorageObjectKey,
                    asset.OriginalFileName,
                    asset.ContentType,
                    asset.ExpectedBytes,
                    asset.ExpectedSha256,
                    TimeSpan.FromMinutes(
                        2)),
                cancellationToken);

        ValidateDownloadAuthorization(
            authorization,
            DateTime.UtcNow,
            TimeSpan.FromMinutes(
                2));

        var uri =
            new Uri(
                authorization.DownloadUri,
                UriKind.Absolute);

        using var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                uri);

        foreach (
            var header
            in authorization.RequiredHeaders)
        {
            if (
                string.Equals(
                    header.Key,
                    "Authorization",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    header.Key,
                    "Cookie",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    header.Key,
                    "Proxy-Authorization",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw Validation(
                    "artifact.rich_text_attachment.download_header_denied",
                    "Storage provider requested a prohibited attachment inspection header.");
            }

            if (
                !request.Headers
                    .TryAddWithoutValidation(
                        header.Key,
                        header.Value))
            {
                throw Validation(
                    "artifact.rich_text_attachment.download_header_invalid",
                    "Storage provider returned an unsupported attachment inspection header.");
            }
        }

        var client =
            _httpClientFactory.CreateClient(
                InspectorHttpClientName);

        using var response =
            await client.SendAsync(
                request,
                HttpCompletionOption
                    .ResponseHeadersRead,
                cancellationToken);

        if (
            !response.IsSuccessStatusCode)
        {
            throw Validation(
                "artifact.rich_text_attachment.signature_read_failed",
                "Stored attachment could not be inspected.");
        }

        if (
            response.Content.Headers
                .ContentLength.HasValue &&
            response.Content.Headers
                .ContentLength.Value !=
                asset.ExpectedBytes)
        {
            throw Validation(
                "artifact.rich_text_attachment.signature_size_mismatch",
                "Stored attachment content length does not match its governed integrity metadata.");
        }

        var temporaryPath =
            Path.Combine(
                Path.GetTempPath(),
                "arty-rich-text-attachment-" +
                Guid.NewGuid()
                    .ToString(
                        "N") +
                ".tmp");

        await using var temporary =
            new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize:
                    64 *
                    1024,
                FileOptions.Asynchronous |
                FileOptions.SequentialScan |
                FileOptions.DeleteOnClose);

        using var hasher =
            IncrementalHash.CreateHash(
                HashAlgorithmName.SHA256);

        await using var source =
            await response.Content
                .ReadAsStreamAsync(
                    cancellationToken);

        var buffer =
            new byte[
                64 *
                1024];

        long totalBytes =
            0;

        while (true)
        {
            var read =
                await source.ReadAsync(
                    buffer.AsMemory(
                        0,
                        buffer.Length),
                    cancellationToken);

            if (read == 0)
            {
                break;
            }

            totalBytes =
                checked(
                    totalBytes +
                    read);

            if (
                totalBytes >
                    asset.ExpectedBytes ||
                totalBytes >
                    _limits.MaxFileBytes)
            {
                throw Validation(
                    "artifact.rich_text_attachment.signature_size_mismatch",
                    "Stored attachment exceeded its governed byte boundary during inspection.");
            }

            hasher.AppendData(
                buffer,
                0,
                read);

            await temporary.WriteAsync(
                buffer.AsMemory(
                    0,
                    read),
                cancellationToken);
        }

        if (
            totalBytes !=
                asset.ExpectedBytes)
        {
            throw Validation(
                "artifact.rich_text_attachment.signature_size_mismatch",
                "Stored attachment byte count does not match its governed integrity metadata.");
        }

        var actualSha256 =
            Convert
                .ToHexString(
                    hasher.GetHashAndReset())
                .ToLowerInvariant();

        if (
            !string.Equals(
                actualSha256,
                asset.ExpectedSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw Validation(
                "artifact.rich_text_attachment.signature_sha256_mismatch",
                "Stored attachment SHA-256 does not match its governed integrity metadata.");
        }

        await temporary.FlushAsync(
            cancellationToken);

        temporary.Position =
            0;

        if (
            string.Equals(
                asset.ContentType,
                "application/pdf",
                StringComparison.OrdinalIgnoreCase))
        {
            var header =
                new byte[5];

            var read =
                await temporary.ReadAsync(
                    header.AsMemory(
                        0,
                        header.Length),
                    cancellationToken);

            return
                read ==
                    header.Length &&
                header[0] ==
                    0x25 &&
                header[1] ==
                    0x50 &&
                header[2] ==
                    0x44 &&
                header[3] ==
                    0x46 &&
                header[4] ==
                    0x2D;
        }

        temporary.Position =
            0;

        return ValidateOfficeOpenXmlPackage(
            temporary,
            asset.NormalizedExtension);
    }

    private static bool
        ValidateOfficeOpenXmlPackage(
            Stream stream,
            string extension)
    {
        try
        {
            using var archive =
                new ZipArchive(
                    stream,
                    ZipArchiveMode.Read,
                    leaveOpen:
                        true);

            if (
                archive.Entries.Count ==
                    0 ||
                archive.Entries.Count >
                    20_000)
            {
                return false;
            }

            foreach (
                var entry
                in archive.Entries)
            {
                if (
                    entry.FullName.Length >
                        1024)
                {
                    return false;
                }
            }

            var contentTypes =
                archive.GetEntry(
                    "[Content_Types].xml");

            if (
                contentTypes is null ||
                contentTypes.Length <=
                    0)
            {
                return false;
            }

            var requiredEntry =
                extension
                    .ToLowerInvariant() switch
                {
                    ".docx" =>
                        "word/document.xml",

                    ".xlsx" =>
                        "xl/workbook.xml",

                    ".pptx" =>
                        "ppt/presentation.xml",

                    _ =>
                        null
                };

            if (
                string.IsNullOrWhiteSpace(
                    requiredEntry))
            {
                return false;
            }

            var packageEntry =
                archive.GetEntry(
                    requiredEntry);

            return
                packageEntry is not null &&
                packageEntry.Length >
                    0;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
    }
    private static
        ArtifactMalwareScanRequest
        ScannerRequest(
            OrganizationArtifactRichTextAttachment asset)
    {
        /*
         * IArtifactMalwareScanner is the existing governed
         * object-scanner transport. No ArtifactVersion row is
         * created here. Asset.Id occupies the scanner's stable
         * object correlation slot only.
         */
        return new ArtifactMalwareScanRequest(
            asset.OrganizationId,
            null,
            asset.ArtifactId,
            asset.Id,
            asset.MalwareScanId ??
                throw new InvalidOperationException(
                    "Rich-text image scan identity is unavailable."),
            asset.StorageObjectKey,
            asset.ContentType,
            asset.ExpectedBytes,
            asset.ExpectedSha256);
    }

    private async Task<
        OrganizationArtifactRichTextAttachment>
        RequireAssetAsync(
            Guid organizationId,
            Guid artifactId,
            Guid attachmentId,
            bool includeParts,
            CancellationToken cancellationToken)
    {
        if (
            organizationId ==
                Guid.Empty ||
            artifactId ==
                Guid.Empty ||
            attachmentId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.rich_text_attachment.identity_required",
                "Organization, Artifact, and attachment identifiers are required.");
        }

        IQueryable<
            OrganizationArtifactRichTextAttachment>
            query =
                _db
                    .OrganizationArtifactRichTextAttachments;

        if (includeParts)
        {
            query =
                query.Include(
                    x => x.Parts);
        }

        return await query
            .SingleOrDefaultAsync(
                x =>
                    x.Id ==
                        attachmentId &&
                    x.OrganizationId ==
                        organizationId &&
                    x.ArtifactId ==
                        artifactId,
                cancellationToken)
            ??
            throw Validation(
                "artifact.rich_text_attachment.not_found",
                "Rich-text attachment was not found in the exact Organization Artifact scope.");
    }

    private async Task<Artifact>
        RequireArtifactAsync(
            Guid organizationId,
            Guid artifactId,
            bool requireMutable,
            CancellationToken cancellationToken)
    {
        var artifact =
            await _db.Artifacts
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            artifactId &&
                        x.OwnerOrganizationId ==
                            organizationId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact.rich_text_attachment.artifact_not_found",
                "Organization Artifact was not found.");

        if (artifact.IsDeleted)
        {
            throw Validation(
                "artifact.rich_text_attachment.artifact_deleted",
                "Deleted Artifacts cannot own new rich-text attachments.");
        }

        if (
            requireMutable &&
            artifact.IsArchived)
        {
            throw Validation(
                "artifact.rich_text_attachment.artifact_archived",
                "Archived Artifacts cannot own new rich-text attachments.");
        }

        return artifact;
    }

    private async Task<
        OrganizationArtifactRichTextAttachmentResult>
        BeginStorageAsync(
            OrganizationArtifactRichTextAttachment asset,
            CancellationToken cancellationToken)
    {
        try
        {
            var session =
                await _storage.BeginAsync(
                    new ArtifactObjectStorageSessionRequest(
                        asset.OrganizationId,
                        asset.Id,
                        asset.StorageObjectKey,
                        asset.ExpectedBytes,
                        asset.ExpectedSha256,
                        asset.PartCount),
                    cancellationToken);

            if (
                string.IsNullOrWhiteSpace(
                    session.ProviderSessionId))
            {
                throw new
                    ArtifactObjectStorageUnavailableException(
                        "Object storage returned an invalid rich-text attachment upload session.");
            }

            asset.ProviderSessionId =
                session.ProviderSessionId;

            asset.Status =
                OrganizationArtifactRichTextAttachmentStatuses
                    .Uploading;

            asset.UpdatedAtUtc =
                DateTime.UtcNow;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            return Result(
                asset);
        }
        catch
        {
            asset.Status =
                OrganizationArtifactRichTextAttachmentStatuses
                    .Failed;

            asset.UpdatedAtUtc =
                DateTime.UtcNow;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);

            throw;
        }
    }

    private static void EnsureUploadable(
        OrganizationArtifactRichTextAttachment asset)
    {
        if (
            asset.ExpiresAtUtc <=
                DateTime.UtcNow)
        {
            throw Validation(
                "artifact.rich_text_attachment.session_expired",
                "Rich-text attachment upload session expired.");
        }

        if (
            !string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Uploading,
                StringComparison.Ordinal) &&
            !string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAttachmentStatuses
                    .Created,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.rich_text_attachment.not_uploadable",
                "Rich-text attachment is not accepting upload parts.");
        }

        if (
            string.IsNullOrWhiteSpace(
                asset.ProviderSessionId))
        {
            throw Validation(
                "artifact.rich_text_attachment.provider_session_missing",
                "Rich-text image storage session is unavailable.");
        }
    }

    private static void EnsureToken(
        OrganizationArtifactRichTextAttachment asset,
        Guid expectedToken)
    {
        if (
            expectedToken ==
                Guid.Empty ||
            asset.ConcurrencyToken !=
                expectedToken)
        {
            throw new
                OrganizationArtifactRichTextAttachmentConcurrencyException(
                    "Rich-text attachment changed during the operation.");
        }
    }

    private static long ExpectedPartBytes(
        OrganizationArtifactRichTextAttachment asset,
        int partNumber)
    {
        if (
            partNumber <= 0 ||
            partNumber >
                asset.PartCount)
        {
            throw Validation(
                "artifact.rich_text_attachment.part_number_invalid",
                "Rich-text image part number is outside the upload session range.");
        }

        var consumed =
            (long)(partNumber - 1) *
            asset.PartSizeBytes;

        return Math.Min(
            asset.ExpectedBytes -
                consumed,
            asset.PartSizeBytes);
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value ==
                Guid.Empty ||
            !actor.ActorOrganizationId.HasValue ||
            actor.ActorOrganizationId.Value ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Validation(
                "artifact.rich_text_attachment.actor_invalid",
                "Rich-text image operations require an attributed actor security context.");
        }
    }

    private NormalizedAttachmentFile
        NormalizeFile(
            string? fileName,
            string? contentType,
            long fileSizeBytes,
            string? sha256)
    {
        if (
            string.IsNullOrWhiteSpace(
                fileName) ||
            fileName.Length >
                255 ||
            !string.Equals(
                Path.GetFileName(
                    fileName),
                fileName,
                StringComparison.Ordinal) ||
            fileName.Contains('/') ||
            fileName.Contains('\\') ||
            fileName.Any(
                char.IsControl))
        {
            throw Validation(
                "artifact.rich_text_attachment.file_name_invalid",
                "Attachment file name is invalid.");
        }

        var extension =
            Path.GetExtension(
                    fileName)
                .ToLowerInvariant();

        if (
            !AllowedAttachmentTypes.TryGetValue(
                extension,
                out var expectedContentType))
        {
            throw Validation(
                "artifact.rich_text_attachment.file_type_invalid",
                "Only PDF, DOCX, XLSX, and PPTX attachments are supported.");
        }

        var normalizedContentType =
            contentType?
                .Trim()
                .ToLowerInvariant();

        if (
            !string.Equals(
                normalizedContentType,
                expectedContentType,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.rich_text_attachment.content_type_invalid",
                "Attachment content type does not match its file extension.");
        }

        if (
            fileSizeBytes <= 0 ||
            fileSizeBytes >
                _limits.MaxFileBytes)
        {
            throw Validation(
                "artifact.rich_text_attachment.file_size_invalid",
                $"Rich-text image must be greater than zero bytes and no larger than {_limits.MaxFileBytes / (1024 * 1024)} MB.");
        }

        if (
            !IsSha256(
                sha256))
        {
            throw Validation(
                "artifact.rich_text_attachment.sha256_invalid",
                "Image SHA-256 must contain exactly 64 hexadecimal characters.");
        }

        return new NormalizedAttachmentFile(
            fileName.Trim(),
            extension,
            normalizedContentType!,
            fileSizeBytes,
            sha256!.Trim()
                .ToLowerInvariant());
    }

    private static void EnsureOperationMatches(
        OrganizationArtifactRichTextAttachment asset,
        NormalizedAttachmentFile file)
    {
        if (
            !string.Equals(
                asset.OriginalFileName,
                file.FileName,
                StringComparison.Ordinal) ||
            !string.Equals(
                asset.NormalizedExtension,
                file.Extension,
                StringComparison.Ordinal) ||
            !string.Equals(
                asset.ContentType,
                file.ContentType,
                StringComparison.Ordinal) ||
            asset.ExpectedBytes !=
                file.FileSizeBytes ||
            !string.Equals(
                asset.ExpectedSha256,
                file.Sha256,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.rich_text_attachment.operation_conflict",
                "Attachment upload operation ID is already bound to different upload parameters.");
        }
    }

    private static string CreateStorageObjectKey(
        Guid organizationId,
        Guid artifactId,
        Guid attachmentId)
    {
        if (
            organizationId ==
                Guid.Empty ||
            artifactId ==
                Guid.Empty ||
            attachmentId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.rich_text_attachment.storage_identity_invalid",
                "Rich-text image storage identity is invalid.");
        }

        return string.Join(
            "/",
            "quarantine",
            organizationId.ToString(
                "N"),
            "library",
            artifactId.ToString(
                "N"),
            "rich-text-attachments",
            attachmentId.ToString(
                "N"),
            Guid.NewGuid()
                .ToString(
                    "N"));
    }

    private static void
        ValidateDownloadAuthorization(
            ArtifactObjectStorageDownloadAuthorization
                authorization,
            DateTime nowUtc,
            TimeSpan maximumLifetime)
    {
        if (
            authorization is null ||
            string.IsNullOrWhiteSpace(
                authorization.DownloadUri) ||
            !Uri.TryCreate(
                authorization.DownloadUri,
                UriKind.Absolute,
                out var uri) ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            !string.IsNullOrEmpty(
                uri.Fragment) ||
            authorization.ExpiresAtUtc <=
                nowUtc ||
            authorization.ExpiresAtUtc >
                nowUtc +
                maximumLifetime +
                TimeSpan.FromSeconds(
                    30) ||
            authorization.RequiredHeaders is null ||
            authorization.RequiredHeaders.Count >
                32)
        {
            throw Validation(
                "artifact.rich_text_attachment.authorization_invalid",
                "Object storage returned an invalid rich-text image authorization.");
        }

        foreach (
            var header
            in authorization.RequiredHeaders)
        {
            if (
                string.IsNullOrWhiteSpace(
                    header.Key) ||
                header.Key.Length >
                    256 ||
                header.Key.Any(
                    char.IsControl) ||
                header.Key.Any(
                    char.IsWhiteSpace) ||
                header.Key.Contains(
                    ':') ||
                header.Value is null ||
                header.Value.Length >
                    4096 ||
                header.Value.Any(
                    char.IsControl))
            {
                throw Validation(
                    "artifact.rich_text_attachment.authorization_invalid",
                    "Object storage returned invalid rich-text image authorization headers.");
            }
        }
    }

    private void AddEvent(
        Guid artifactId,
        string eventType,
        DefinitionActorContext actor,
        object metadata)
    {
        _db.ArtifactLifecycleEvents.Add(
            new ArtifactLifecycleEvent
            {
                AssessmentId =
                    null,

                ArtifactId =
                    artifactId,

                ArtifactVersionId =
                    null,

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
        catch (
            DbUpdateConcurrencyException)
        {
            throw new
                OrganizationArtifactRichTextAttachmentConcurrencyException(
                    "Rich-text attachment changed concurrently.");
        }
    }

    private static
        OrganizationArtifactRichTextAttachmentResult
        Result(
            OrganizationArtifactRichTextAttachment asset)
    {
        var parts =
            asset.Parts ??
            Array.Empty<
                OrganizationArtifactRichTextAttachmentPart>();

        return new
            OrganizationArtifactRichTextAttachmentResult(
                asset.Id,
                asset.ArtifactId,
                asset.Status,
                asset.SecurityState,
                asset.ScanStatus,
                asset.OriginalFileName,
                asset.ContentType,
                asset.ExpectedBytes,
                asset.ExpectedSha256,
                asset.PartSizeBytes,
                asset.PartCount,
                parts.Count,
                parts.Sum(
                    x => x.ReportedBytes),
                asset.SignatureVerified,
                asset.ScanAttemptNumber,
                asset.ExpiresAtUtc,
                asset.CompletedAtUtc,
                asset.ReleasedAtUtc,
                asset.RejectedAtUtc,
                asset.ScanErrorCode,
                asset.ScanErrorMessage,
                asset.ConcurrencyToken);
    }

    private static bool IsSha256(
        string? value)
    {
        return
            !string.IsNullOrWhiteSpace(
                value) &&
            Sha256Pattern.IsMatch(
                value.Trim());
    }

    private static string?
        NormalizeSha256(
            string? value)
    {
        return IsSha256(
                value)
            ? value!.Trim()
                .ToLowerInvariant()
            : null;
    }

    private static string?
        Normalize(
            string? value,
            int maximumLength)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        return normalized.Length <=
                maximumLength
            ? normalized
            : normalized[
                ..maximumLength];
    }

    private static
        OrganizationArtifactRichTextAttachmentValidationException
        Validation(
            string code,
            string message)
    {
        return new(
            code,
            message);
    }

    private sealed record NormalizedAttachmentFile(
        string FileName,
        string Extension,
        string ContentType,
        long FileSizeBytes,
        string Sha256);
}

public sealed record
    StartOrganizationArtifactRichTextAttachmentCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid OperationId,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string ExpectedSha256,
        DefinitionActorContext Actor);

public sealed record
    AuthorizeOrganizationArtifactRichTextAttachmentPartCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AttachmentId,
        int PartNumber,
        DefinitionActorContext Actor);

public sealed record
    RecordOrganizationArtifactRichTextAttachmentPartCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AttachmentId,
        int PartNumber,
        long Bytes,
        string Sha256,
        string ProviderETag,
        DefinitionActorContext Actor);

public sealed record
    CompleteOrganizationArtifactRichTextAttachmentCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AttachmentId,
        Guid ExpectedConcurrencyToken,
        DefinitionActorContext Actor);

public sealed record
    RetryOrganizationArtifactRichTextAttachmentScanCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AttachmentId,
        DefinitionActorContext Actor);

public sealed record
    RefreshOrganizationArtifactRichTextAttachmentScanCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AttachmentId,
        DefinitionActorContext Actor);

public sealed record
    AuthorizeOrganizationArtifactRichTextAttachmentViewCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AttachmentId,
        DefinitionActorContext Actor);

public sealed record
    AbortOrganizationArtifactRichTextAttachmentCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AttachmentId,
        Guid ExpectedConcurrencyToken,
        DefinitionActorContext Actor);

public sealed record
    OrganizationArtifactRichTextAttachmentResult(
        Guid AttachmentId,
        Guid ArtifactId,
        string Status,
        string SecurityState,
        string? ScanStatus,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string Sha256,
        int PartSizeBytes,
        int PartCount,
        int CompletedPartCount,
        long CompletedBytes,
        bool SignatureVerified,
        int ScanAttemptNumber,
        DateTime ExpiresAtUtc,
        DateTime? CompletedAtUtc,
        DateTime? ReleasedAtUtc,
        DateTime? RejectedAtUtc,
        string? ErrorCode,
        string? ErrorMessage,
        Guid ConcurrencyToken);

public sealed record
    OrganizationArtifactRichTextAttachmentViewAuthorizationResult(
        Guid AttachmentId,
        Guid ArtifactId,
        string ContentType,
        long FileSizeBytes,
        string Sha256,
        string DownloadUri,
        DateTime ExpiresAtUtc,
        IReadOnlyDictionary<
            string,
            string> RequiredHeaders);

public sealed class
    OrganizationArtifactRichTextAttachmentValidationException
    : Exception
{
    public OrganizationArtifactRichTextAttachmentValidationException(
        string code,
        string message)
        : base(message)
    {
        Code =
            code;
    }

    public string Code { get; }
}

public sealed class
    OrganizationArtifactRichTextAttachmentConcurrencyException
    : Exception
{
    public OrganizationArtifactRichTextAttachmentConcurrencyException(
        string message)
        : base(message)
    {
    }
}
