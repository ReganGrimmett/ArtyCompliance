using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class
    OrganizationArtifactRichTextAssetTenantService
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
        AllowedImageTypes =
            new Dictionary<
                string,
                string>(
                StringComparer.OrdinalIgnoreCase)
            {
                [".png"] =
                    "image/png",

                [".jpg"] =
                    "image/jpeg",

                [".jpeg"] =
                    "image/jpeg",

                [".webp"] =
                    "image/webp"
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
        OrganizationArtifactRichTextAssetLimits
        _limits;

    public OrganizationArtifactRichTextAssetTenantService(
        TenantDbContext db,
        IArtifactObjectStorage storage,
        IArtifactMalwareScanner scanner,
        IHttpClientFactory httpClientFactory,
        OrganizationArtifactRichTextAssetLimits?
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
                OrganizationArtifactRichTextAssetLimits
                    .Default
            ).Validate();
    }

    public async Task<
        OrganizationArtifactRichTextAssetResult>
        StartAsync(
            StartOrganizationArtifactRichTextAssetCommand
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
                "artifact.rich_text_asset.identity_required",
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
                .OrganizationArtifactRichTextAssets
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
                    OrganizationArtifactRichTextAssetStatuses
                        .Failed,
                    StringComparison.Ordinal) &&
                string.IsNullOrWhiteSpace(
                    existing.ProviderSessionId) &&
                !existing.CompletedAtUtc.HasValue)
            {
                existing.Status =
                    OrganizationArtifactRichTextAssetStatuses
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
                "artifact.rich_text_asset.part_count_invalid",
                "Image upload requires an unsupported number of storage parts.");
        }

        var asset =
            new OrganizationArtifactRichTextAsset
            {
                OrganizationId =
                    command.OrganizationId,

                ArtifactId =
                    artifact.Id,

                OperationId =
                    command.OperationId,

                Status =
                    OrganizationArtifactRichTextAssetStatuses
                        .Created,

                SecurityState =
                    OrganizationArtifactRichTextAssetSecurityStates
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

        _db.OrganizationArtifactRichTextAssets
            .Add(
                asset);

        AddEvent(
            artifact.Id,
            "artifact.rich_text_asset.upload_started",
            command.Actor,
            new
            {
                AssetId =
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
        OrganizationArtifactRichTextAssetResult>
        GetAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            CancellationToken cancellationToken =
                default)
    {
        var asset =
            await RequireAssetAsync(
                organizationId,
                artifactId,
                assetId,
                includeParts:
                    true,
                cancellationToken);

        return Result(
            asset);
    }

    public async Task<
        ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            AuthorizeOrganizationArtifactRichTextAssetPartCommand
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
                command.AssetId,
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
        OrganizationArtifactRichTextAssetResult>
        RecordPartAsync(
            RecordOrganizationArtifactRichTextAssetPartCommand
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
                command.AssetId,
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
                "artifact.rich_text_asset.part_size_mismatch",
                "Reported image upload part size does not match the expected size.");
        }

        if (
            !IsSha256(
                command.Sha256))
        {
            throw Validation(
                "artifact.rich_text_asset.part_sha256_invalid",
                "Image upload part SHA-256 is invalid.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.ProviderETag) ||
            command.ProviderETag.Length >
                1000)
        {
            throw Validation(
                "artifact.rich_text_asset.part_etag_invalid",
                "Image upload part ETag is invalid.");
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
                    "artifact.rich_text_asset.part_conflict",
                    "Image upload part was already recorded with different integrity metadata.");
            }

            return Result(
                asset);
        }

        _db.OrganizationArtifactRichTextAssetParts
            .Add(
                new
                    OrganizationArtifactRichTextAssetPart
                {
                    OrganizationArtifactRichTextAssetId =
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
            command.AssetId,
            cancellationToken);
    }

    public async Task<
        OrganizationArtifactRichTextAssetResult>
        CompleteAsync(
            CompleteOrganizationArtifactRichTextAssetCommand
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
                command.AssetId,
                includeParts:
                    true,
                cancellationToken);

        if (
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
                    .Released,
                StringComparison.Ordinal) ||
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
                    .Rejected,
                StringComparison.Ordinal))
        {
            return Result(
                asset);
        }

        if (
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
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
                "artifact.rich_text_asset.parts_incomplete",
                "All image upload parts must be recorded before completion.");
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
                    "artifact.rich_text_asset.parts_invalid",
                    "Image upload part sequence or size is invalid.");
            }
        }

        if (
            completedParts.Sum(
                x => x.ReportedBytes) !=
                asset.ExpectedBytes)
        {
            throw Validation(
                "artifact.rich_text_asset.total_size_mismatch",
                "Image upload parts do not equal the expected total size.");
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
                "artifact.rich_text_asset.storage_integrity_mismatch",
                "Object-storage completion did not match the exact image integrity contract.");
        }

        asset.ObjectVersion =
            Normalize(
                stored.ObjectVersion,
                1000);

        asset.Status =
            OrganizationArtifactRichTextAssetStatuses
                .Quarantined;

        asset.SecurityState =
            OrganizationArtifactRichTextAssetSecurityStates
                .Quarantined;

        asset.CompletedAtUtc =
            DateTime.UtcNow;

        asset.UpdatedAtUtc =
            asset.CompletedAtUtc;

        asset.ConcurrencyToken =
            Guid.NewGuid();

        AddEvent(
            asset.ArtifactId,
            "artifact.rich_text_asset.quarantined",
            command.Actor,
            new
            {
                AssetId =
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
        OrganizationArtifactRichTextAssetResult>
        RetryScanAsync(
            RetryOrganizationArtifactRichTextAssetScanCommand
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
                command.AssetId,
                includeParts:
                    false,
                cancellationToken);

        if (
            !string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
                    .Quarantined,
                StringComparison.Ordinal) ||
            !asset.SignatureVerified)
        {
            throw Validation(
                "artifact.rich_text_asset.scan_retry_invalid",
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
        OrganizationArtifactRichTextAssetResult>
        RefreshScanAsync(
            RefreshOrganizationArtifactRichTextAssetScanCommand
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
                command.AssetId,
                includeParts:
                    false,
                cancellationToken);

        if (
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
                    .Released,
                StringComparison.Ordinal) ||
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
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
                "artifact.rich_text_asset.scan_not_running",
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
                "artifact.rich_text_asset.scan_identity_mismatch";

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
                "artifact.rich_text_asset.scan_failed";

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
                OrganizationArtifactRichTextAssetStatuses
                    .Released;

            asset.SecurityState =
                OrganizationArtifactRichTextAssetSecurityStates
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
                "artifact.rich_text_asset.released",
                command.Actor,
                new
                {
                    AssetId =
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
                OrganizationArtifactRichTextAssetStatuses
                    .Rejected;

            asset.SecurityState =
                OrganizationArtifactRichTextAssetSecurityStates
                    .Rejected;

            asset.RejectedAtUtc =
                providerResult.ObservedAtUtc;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            AddEvent(
                asset.ArtifactId,
                "artifact.rich_text_asset.rejected",
                command.Actor,
                new
                {
                    AssetId =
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
            "artifact.rich_text_asset.scan_status_invalid",
            "Malware scanner returned an unsupported image status.");
    }

    public async Task<
        OrganizationArtifactRichTextAssetViewAuthorizationResult>
        AuthorizeViewAsync(
            AuthorizeOrganizationArtifactRichTextAssetViewCommand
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
                command.AssetId,
                includeParts:
                    false,
                cancellationToken);

        if (
            !string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
                    .Released,
                StringComparison.Ordinal) ||
            !string.Equals(
                asset.SecurityState,
                OrganizationArtifactRichTextAssetSecurityStates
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
                "artifact.rich_text_asset.not_released",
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
            OrganizationArtifactRichTextAssetViewAuthorizationResult(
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
        OrganizationArtifactRichTextAssetResult>
        AbortAsync(
            AbortOrganizationArtifactRichTextAssetCommand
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
                command.AssetId,
                includeParts:
                    false,
                cancellationToken);

        if (
            string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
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
                "artifact.rich_text_asset.completed_abort_forbidden",
                "Completed rich-text image uploads cannot be aborted.");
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
            OrganizationArtifactRichTextAssetStatuses
                .Aborted;

        asset.AbortedAtUtc =
            DateTime.UtcNow;

        asset.UpdatedAtUtc =
            asset.AbortedAtUtc;

        asset.ConcurrencyToken =
            Guid.NewGuid();

        AddEvent(
            asset.ArtifactId,
            "artifact.rich_text_asset.upload_aborted",
            command.Actor,
            new
            {
                AssetId =
                    asset.Id
            });

        await SaveAsync(
            cancellationToken);

        return Result(
            asset);
    }

    private async Task<
        OrganizationArtifactRichTextAssetResult>
        VerifyAndStartScanAsync(
            OrganizationArtifactRichTextAsset asset,
            DefinitionActorContext actor,
            CancellationToken cancellationToken)
    {
        if (!asset.SignatureVerified)
        {
            var signatureValid =
                await VerifyStoredImageSignatureAsync(
                    asset,
                    cancellationToken);

            if (!signatureValid)
            {
                asset.Status =
                    OrganizationArtifactRichTextAssetStatuses
                        .Rejected;

                asset.SecurityState =
                    OrganizationArtifactRichTextAssetSecurityStates
                        .Rejected;

                asset.RejectedAtUtc =
                    DateTime.UtcNow;

                asset.ScanStatus =
                    null;

                asset.ScanErrorCode =
                    "artifact.rich_text_asset.signature_invalid";

                asset.ScanErrorMessage =
                    "Stored image signature does not match its governed file type.";

                asset.UpdatedAtUtc =
                    asset.RejectedAtUtc;

                asset.ConcurrencyToken =
                    Guid.NewGuid();

                AddEvent(
                    asset.ArtifactId,
                    "artifact.rich_text_asset.signature_rejected",
                    actor,
                    new
                    {
                        AssetId =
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
                OrganizationArtifactRichTextAssetStatuses.Released,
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
        OrganizationArtifactRichTextAssetResult>
        StartScanAsync(
            OrganizationArtifactRichTextAsset asset,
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
                "artifact.rich_text_asset.scan_started",
                actor,
                new
                {
                    AssetId =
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
                "artifact.rich_text_asset.scanner_unavailable";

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
        VerifyStoredImageSignatureAsync(
            OrganizationArtifactRichTextAsset asset,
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
                    TimeSpan.FromMinutes(2)),
                cancellationToken);

        ValidateDownloadAuthorization(
            authorization,
            DateTime.UtcNow,
            TimeSpan.FromMinutes(2));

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
                    "artifact.rich_text_asset.download_header_denied",
                    "Storage provider requested a prohibited image inspection header.");
            }

            if (
                !request.Headers
                    .TryAddWithoutValidation(
                        header.Key,
                        header.Value))
            {
                throw Validation(
                    "artifact.rich_text_asset.download_header_invalid",
                    "Storage provider returned an unsupported image inspection header.");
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
                "artifact.rich_text_asset.signature_read_failed",
                "Stored image could not be inspected.");
        }

        if (
            response.Content.Headers
                .ContentLength.HasValue &&
            response.Content.Headers
                .ContentLength.Value !=
                asset.ExpectedBytes)
        {
            throw Validation(
                "artifact.rich_text_asset.signature_size_mismatch",
                "Stored image content length does not match its governed integrity metadata.");
        }

        await using var stream =
            await response.Content
                .ReadAsStreamAsync(
                    cancellationToken);

        var headerBytes =
            new byte[16];

        var readTotal =
            0;

        while (
            readTotal <
                headerBytes.Length)
        {
            var read =
                await stream.ReadAsync(
                    headerBytes.AsMemory(
                        readTotal,
                        headerBytes.Length -
                            readTotal),
                    cancellationToken);

            if (read == 0)
            {
                break;
            }

            readTotal +=
                read;
        }

        return IsExpectedSignature(
            asset.ContentType,
            headerBytes.AsSpan(
                0,
                readTotal));
    }

    private static bool IsExpectedSignature(
        string contentType,
        ReadOnlySpan<byte> bytes)
    {
        if (
            string.Equals(
                contentType,
                "image/png",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                bytes.Length >= 8 &&
                bytes[0] == 0x89 &&
                bytes[1] == 0x50 &&
                bytes[2] == 0x4E &&
                bytes[3] == 0x47 &&
                bytes[4] == 0x0D &&
                bytes[5] == 0x0A &&
                bytes[6] == 0x1A &&
                bytes[7] == 0x0A;
        }

        if (
            string.Equals(
                contentType,
                "image/jpeg",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                bytes.Length >= 3 &&
                bytes[0] == 0xFF &&
                bytes[1] == 0xD8 &&
                bytes[2] == 0xFF;
        }

        if (
            string.Equals(
                contentType,
                "image/webp",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                bytes.Length >= 12 &&
                bytes[0] == 0x52 &&
                bytes[1] == 0x49 &&
                bytes[2] == 0x46 &&
                bytes[3] == 0x46 &&
                bytes[8] == 0x57 &&
                bytes[9] == 0x45 &&
                bytes[10] == 0x42 &&
                bytes[11] == 0x50;
        }

        return false;
    }

    private static
        ArtifactMalwareScanRequest
        ScannerRequest(
            OrganizationArtifactRichTextAsset asset)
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
        OrganizationArtifactRichTextAsset>
        RequireAssetAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            bool includeParts,
            CancellationToken cancellationToken)
    {
        if (
            organizationId ==
                Guid.Empty ||
            artifactId ==
                Guid.Empty ||
            assetId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.rich_text_asset.identity_required",
                "Organization, Artifact, and image asset identifiers are required.");
        }

        IQueryable<
            OrganizationArtifactRichTextAsset>
            query =
                _db
                    .OrganizationArtifactRichTextAssets;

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
                        assetId &&
                    x.OrganizationId ==
                        organizationId &&
                    x.ArtifactId ==
                        artifactId,
                cancellationToken)
            ??
            throw Validation(
                "artifact.rich_text_asset.not_found",
                "Rich-text image asset was not found in the exact Organization Artifact scope.");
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
                "artifact.rich_text_asset.artifact_not_found",
                "Organization Artifact was not found.");

        if (artifact.IsDeleted)
        {
            throw Validation(
                "artifact.rich_text_asset.artifact_deleted",
                "Deleted Artifacts cannot own new rich-text image assets.");
        }

        if (
            requireMutable &&
            artifact.IsArchived)
        {
            throw Validation(
                "artifact.rich_text_asset.artifact_archived",
                "Archived Artifacts cannot own new rich-text image assets.");
        }

        return artifact;
    }

    private async Task<
        OrganizationArtifactRichTextAssetResult>
        BeginStorageAsync(
            OrganizationArtifactRichTextAsset asset,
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
                        "Object storage returned an invalid rich-text image upload session.");
            }

            asset.ProviderSessionId =
                session.ProviderSessionId;

            asset.Status =
                OrganizationArtifactRichTextAssetStatuses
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
                OrganizationArtifactRichTextAssetStatuses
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
        OrganizationArtifactRichTextAsset asset)
    {
        if (
            asset.ExpiresAtUtc <=
                DateTime.UtcNow)
        {
            throw Validation(
                "artifact.rich_text_asset.session_expired",
                "Rich-text image upload session expired.");
        }

        if (
            !string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
                    .Uploading,
                StringComparison.Ordinal) &&
            !string.Equals(
                asset.Status,
                OrganizationArtifactRichTextAssetStatuses
                    .Created,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.rich_text_asset.not_uploadable",
                "Rich-text image asset is not accepting upload parts.");
        }

        if (
            string.IsNullOrWhiteSpace(
                asset.ProviderSessionId))
        {
            throw Validation(
                "artifact.rich_text_asset.provider_session_missing",
                "Rich-text image storage session is unavailable.");
        }
    }

    private static void EnsureToken(
        OrganizationArtifactRichTextAsset asset,
        Guid expectedToken)
    {
        if (
            expectedToken ==
                Guid.Empty ||
            asset.ConcurrencyToken !=
                expectedToken)
        {
            throw new
                OrganizationArtifactRichTextAssetConcurrencyException(
                    "Rich-text image asset changed during the operation.");
        }
    }

    private static long ExpectedPartBytes(
        OrganizationArtifactRichTextAsset asset,
        int partNumber)
    {
        if (
            partNumber <= 0 ||
            partNumber >
                asset.PartCount)
        {
            throw Validation(
                "artifact.rich_text_asset.part_number_invalid",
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
                "artifact.rich_text_asset.actor_invalid",
                "Rich-text image operations require an attributed actor security context.");
        }
    }

    private NormalizedImageFile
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
                "artifact.rich_text_asset.file_name_invalid",
                "Image file name is invalid.");
        }

        var extension =
            Path.GetExtension(
                    fileName)
                .ToLowerInvariant();

        if (
            !AllowedImageTypes.TryGetValue(
                extension,
                out var expectedContentType))
        {
            throw Validation(
                "artifact.rich_text_asset.file_type_invalid",
                "Only PNG, JPEG, and WebP images are supported.");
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
                "artifact.rich_text_asset.content_type_invalid",
                "Image content type does not match its file extension.");
        }

        if (
            fileSizeBytes <= 0 ||
            fileSizeBytes >
                _limits.MaxFileBytes)
        {
            throw Validation(
                "artifact.rich_text_asset.file_size_invalid",
                $"Rich-text image must be greater than zero bytes and no larger than {_limits.MaxFileBytes / (1024 * 1024)} MB.");
        }

        if (
            !IsSha256(
                sha256))
        {
            throw Validation(
                "artifact.rich_text_asset.sha256_invalid",
                "Image SHA-256 must contain exactly 64 hexadecimal characters.");
        }

        return new NormalizedImageFile(
            fileName.Trim(),
            extension,
            normalizedContentType!,
            fileSizeBytes,
            sha256!.Trim()
                .ToLowerInvariant());
    }

    private static void EnsureOperationMatches(
        OrganizationArtifactRichTextAsset asset,
        NormalizedImageFile file)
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
                "artifact.rich_text_asset.operation_conflict",
                "Image upload operation ID is already bound to different upload parameters.");
        }
    }

    private static string CreateStorageObjectKey(
        Guid organizationId,
        Guid artifactId,
        Guid assetId)
    {
        if (
            organizationId ==
                Guid.Empty ||
            artifactId ==
                Guid.Empty ||
            assetId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.rich_text_asset.storage_identity_invalid",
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
            "rich-text-assets",
            assetId.ToString(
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
                "artifact.rich_text_asset.authorization_invalid",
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
                    "artifact.rich_text_asset.authorization_invalid",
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
                OrganizationArtifactRichTextAssetConcurrencyException(
                    "Rich-text image asset changed concurrently.");
        }
    }

    private static
        OrganizationArtifactRichTextAssetResult
        Result(
            OrganizationArtifactRichTextAsset asset)
    {
        var parts =
            asset.Parts ??
            Array.Empty<
                OrganizationArtifactRichTextAssetPart>();

        return new
            OrganizationArtifactRichTextAssetResult(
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
        OrganizationArtifactRichTextAssetValidationException
        Validation(
            string code,
            string message)
    {
        return new(
            code,
            message);
    }

    private sealed record NormalizedImageFile(
        string FileName,
        string Extension,
        string ContentType,
        long FileSizeBytes,
        string Sha256);
}

public sealed record
    StartOrganizationArtifactRichTextAssetCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid OperationId,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string ExpectedSha256,
        DefinitionActorContext Actor);

public sealed record
    AuthorizeOrganizationArtifactRichTextAssetPartCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AssetId,
        int PartNumber,
        DefinitionActorContext Actor);

public sealed record
    RecordOrganizationArtifactRichTextAssetPartCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AssetId,
        int PartNumber,
        long Bytes,
        string Sha256,
        string ProviderETag,
        DefinitionActorContext Actor);

public sealed record
    CompleteOrganizationArtifactRichTextAssetCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AssetId,
        Guid ExpectedConcurrencyToken,
        DefinitionActorContext Actor);

public sealed record
    RetryOrganizationArtifactRichTextAssetScanCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AssetId,
        DefinitionActorContext Actor);

public sealed record
    RefreshOrganizationArtifactRichTextAssetScanCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AssetId,
        DefinitionActorContext Actor);

public sealed record
    AuthorizeOrganizationArtifactRichTextAssetViewCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AssetId,
        DefinitionActorContext Actor);

public sealed record
    AbortOrganizationArtifactRichTextAssetCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AssetId,
        Guid ExpectedConcurrencyToken,
        DefinitionActorContext Actor);

public sealed record
    OrganizationArtifactRichTextAssetResult(
        Guid AssetId,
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
    OrganizationArtifactRichTextAssetViewAuthorizationResult(
        Guid AssetId,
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
    OrganizationArtifactRichTextAssetValidationException
    : Exception
{
    public OrganizationArtifactRichTextAssetValidationException(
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
    OrganizationArtifactRichTextAssetConcurrencyException
    : Exception
{
    public OrganizationArtifactRichTextAssetConcurrencyException(
        string message)
        : base(message)
    {
    }
}
