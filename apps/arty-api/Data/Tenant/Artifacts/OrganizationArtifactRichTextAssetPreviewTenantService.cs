using System.Net;
using System.Security.Cryptography;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed class
    OrganizationArtifactRichTextAssetPreviewTenantService
{
    public const string
        ProcessorHttpClientName =
            "ArtyRichTextAssetPreviewProcessor";

    private static readonly TimeSpan
        PreviewViewAuthorizationLifetime =
            TimeSpan.FromMinutes(
                5);

    private static readonly TimeSpan
        MaximumSignedTransferLifetime =
            TimeSpan.FromHours(
                1);

    private const string PreviewContentType =
        "image/webp";

    private readonly TenantDbContext
        _db;

    private readonly IArtifactObjectStorage
        _storage;

    private readonly IHttpClientFactory
        _httpClientFactory;

    private readonly
        OrganizationArtifactRichTextAssetPreviewLimits
        _limits;

    public OrganizationArtifactRichTextAssetPreviewTenantService(
        TenantDbContext db,
        IArtifactObjectStorage storage,
        IHttpClientFactory httpClientFactory,
        OrganizationArtifactRichTextAssetPreviewLimits limits)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));

        _storage =
            storage ??
            throw new ArgumentNullException(
                nameof(storage));

        _httpClientFactory =
            httpClientFactory ??
            throw new ArgumentNullException(
                nameof(httpClientFactory));

        _limits =
            (
                limits ??
                throw new ArgumentNullException(
                    nameof(limits))
            ).Validate();
    }

    public async Task<
        OrganizationArtifactRichTextAssetPreviewAuthorizationResult>
        AuthorizeAsync(
            AuthorizeOrganizationArtifactRichTextAssetPreviewCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var asset =
            await RequireAssetAsync(
                command.OrganizationId,
                command.ArtifactId,
                command.AssetId,
                cancellationToken);

        RequireReleasedOriginal(
            asset);

        if (!PreviewReady(asset))
        {
            await EnsurePreviewAsync(
                asset,
                command.Actor,
                cancellationToken);
        }

        if (!PreviewReady(asset))
        {
            throw Validation(
                "artifact.rich_text_asset.preview_unavailable",
                "The governed inline image preview is unavailable.");
        }

        var now =
            DateTime.UtcNow;

        var authorization =
            await _storage.AuthorizeDownloadAsync(
                new ArtifactObjectStorageDownloadRequest(
                    asset.OrganizationId,
                    asset.PreviewStorageObjectKey!,
                    PreviewFileName(
                        asset),
                    asset.PreviewContentType!,
                    asset.PreviewBytes!.Value,
                    asset.PreviewSha256!,
                    PreviewViewAuthorizationLifetime),
                cancellationToken);

        ValidateDownloadAuthorization(
            authorization,
            now);

        return new
            OrganizationArtifactRichTextAssetPreviewAuthorizationResult(
                asset.Id,
                asset.ArtifactId,
                asset.PreviewContentType!,
                asset.PreviewBytes.Value,
                asset.PreviewSha256!,
                asset.PreviewWidth!.Value,
                asset.PreviewHeight!.Value,
                authorization.DownloadUri,
                authorization.ExpiresAtUtc,
                authorization.RequiredHeaders);
    }

    private async Task EnsurePreviewAsync(
        OrganizationArtifactRichTextAsset asset,
        DefinitionActorContext actor,
        CancellationToken cancellationToken)
    {
        var now =
            DateTime.UtcNow;

        if (
            string.Equals(
                asset.PreviewStatus,
                OrganizationArtifactRichTextAssetPreviewStatuses
                    .Generating,
                StringComparison.Ordinal) &&
            asset.PreviewGenerationStartedAtUtc.HasValue &&
            asset.PreviewGenerationStartedAtUtc.Value >
                now -
                _limits.GenerationLease)
        {
            throw new
                OrganizationArtifactRichTextAssetConcurrencyException(
                    "Governed image preview generation is already in progress.");
        }

        var generationToken =
            Guid.NewGuid();

        asset.PreviewStatus =
            OrganizationArtifactRichTextAssetPreviewStatuses
                .Generating;

        asset.PreviewGenerationToken =
            generationToken;

        asset.PreviewGenerationStartedAtUtc =
            now;

        asset.PreviewErrorCode =
            null;

        asset.PreviewErrorMessage =
            null;

        asset.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            cancellationToken);

        GeneratedPreview? generated =
            null;

        try
        {
            generated =
                await GenerateAndStorePreviewAsync(
                    asset,
                    cancellationToken);

            if (
                asset.PreviewGenerationToken !=
                    generationToken ||
                !string.Equals(
                    asset.PreviewStatus,
                    OrganizationArtifactRichTextAssetPreviewStatuses
                        .Generating,
                    StringComparison.Ordinal))
            {
                throw new
                    OrganizationArtifactRichTextAssetConcurrencyException(
                        "Governed image preview generation lease changed before completion.");
            }

            asset.PreviewStatus =
                OrganizationArtifactRichTextAssetPreviewStatuses
                    .Ready;

            asset.PreviewStorageObjectKey =
                generated.Stored
                    .StorageObjectKey;

            asset.PreviewObjectVersion =
                Normalize(
                    generated.Stored
                        .ObjectVersion,
                    1000);

            asset.PreviewContentType =
                PreviewContentType;

            asset.PreviewBytes =
                generated.Stored
                    .Bytes;

            asset.PreviewSha256 =
                generated.Stored
                    .Sha256;

            asset.PreviewWidth =
                generated.Width;

            asset.PreviewHeight =
                generated.Height;

            asset.PreviewGeneratedAtUtc =
                DateTime.UtcNow;

            asset.PreviewGenerationToken =
                null;

            asset.PreviewGenerationStartedAtUtc =
                null;

            asset.PreviewErrorCode =
                null;

            asset.PreviewErrorMessage =
                null;

            asset.UpdatedAtUtc =
                asset.PreviewGeneratedAtUtc;

            asset.ConcurrencyToken =
                Guid.NewGuid();

            AddEvent(
                asset.ArtifactId,
                "artifact.rich_text_asset.preview_generated",
                actor,
                new
                {
                    AssetId =
                        asset.Id,

                    asset.PreviewWidth,

                    asset.PreviewHeight,

                    asset.PreviewBytes,

                    asset.PreviewSha256
                });

            try
            {
                await SaveAsync(
                    cancellationToken);
            }
            catch
            {
                await TryDeleteGeneratedPreviewAsync(
                    asset.OrganizationId,
                    generated.Stored,
                    cancellationToken);

                throw;
            }
        }
        catch (Exception exception)
        {
            if (
                generated is not null &&
                !string.Equals(
                    asset.PreviewStorageObjectKey,
                    generated.Stored.StorageObjectKey,
                    StringComparison.Ordinal))
            {
                await TryDeleteGeneratedPreviewAsync(
                    asset.OrganizationId,
                    generated.Stored,
                    cancellationToken);
            }

            if (
                asset.PreviewGenerationToken ==
                    generationToken)
            {
                asset.PreviewStatus =
                    OrganizationArtifactRichTextAssetPreviewStatuses
                        .Failed;

                asset.PreviewGenerationToken =
                    null;

                asset.PreviewGenerationStartedAtUtc =
                    null;

                asset.PreviewErrorCode =
                    ErrorCode(
                        exception);

                asset.PreviewErrorMessage =
                    Normalize(
                        exception.Message,
                        2000);

                asset.UpdatedAtUtc =
                    DateTime.UtcNow;

                asset.ConcurrencyToken =
                    Guid.NewGuid();

                try
                {
                    await SaveAsync(
                        cancellationToken);
                }
                catch (
                    OrganizationArtifactRichTextAssetConcurrencyException)
                {
                    /*
                     * Preserve the original generation failure.
                     * Another writer has already changed the asset.
                     */
                }
            }

            throw;
        }
    }

    private async Task<GeneratedPreview>
        GenerateAndStorePreviewAsync(
            OrganizationArtifactRichTextAsset asset,
            CancellationToken cancellationToken)
    {
        var original =
            await DownloadVerifiedOriginalAsync(
                asset,
                cancellationToken);

        var preview =
            GeneratePreview(
                original);

        if (
            preview.Bytes.LongLength >
                _limits.MaxPreviewBytes)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_too_large",
                "Generated inline image preview exceeds the configured preview byte limit.");
        }

        var sha256 =
            Convert.ToHexString(
                    SHA256.HashData(
                        preview.Bytes))
                .ToLowerInvariant();

        var storageObjectKey =
            CreatePreviewStorageObjectKey(
                asset.OrganizationId,
                asset.ArtifactId,
                asset.Id);

        var uploadSessionId =
            Guid.NewGuid();

        ArtifactObjectStorageSession? session =
            null;

        try
        {
            session =
                await _storage.BeginAsync(
                    new ArtifactObjectStorageSessionRequest(
                        asset.OrganizationId,
                        uploadSessionId,
                        storageObjectKey,
                        preview.Bytes.LongLength,
                        sha256,
                        1),
                    cancellationToken);

            if (
                string.IsNullOrWhiteSpace(
                    session.ProviderSessionId))
            {
                throw new
                    ArtifactObjectStorageUnavailableException(
                        "Object storage returned an invalid preview upload session.");
            }

            var destination =
                await _storage.AuthorizePartAsync(
                    new ArtifactObjectStoragePartRequest(
                        asset.OrganizationId,
                        uploadSessionId,
                        session.ProviderSessionId,
                        storageObjectKey,
                        1,
                        preview.Bytes.LongLength),
                    cancellationToken);

            var providerETag =
                await UploadPreviewPartAsync(
                    destination,
                    preview.Bytes,
                    cancellationToken);

            var stored =
                await _storage.CompleteAsync(
                    new ArtifactObjectStorageCompletionRequest(
                        asset.OrganizationId,
                        uploadSessionId,
                        session.ProviderSessionId,
                        storageObjectKey,
                        new[]
                        {
                            new ArtifactObjectStorageCompletedPart(
                                1,
                                preview.Bytes.LongLength,
                                sha256,
                                providerETag)
                        }),
                    cancellationToken);

            if (
                !string.Equals(
                    stored.StorageObjectKey,
                    storageObjectKey,
                    StringComparison.Ordinal) ||
                stored.Bytes !=
                    preview.Bytes.LongLength ||
                !string.Equals(
                    stored.Sha256,
                    sha256,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw Validation(
                    "artifact.rich_text_asset.preview_storage_integrity_mismatch",
                    "Stored inline image preview does not match its generated integrity metadata.");
            }

            return new GeneratedPreview(
                stored,
                preview.Width,
                preview.Height);
        }
        catch
        {
            if (
                session is not null &&
                !string.IsNullOrWhiteSpace(
                    session.ProviderSessionId))
            {
                try
                {
                    await _storage.AbortAsync(
                        asset.OrganizationId,
                        uploadSessionId,
                        session.ProviderSessionId,
                        storageObjectKey,
                        cancellationToken);
                }
                catch
                {
                    /*
                     * The failed preview object remains non-authoritative.
                     * Provider cleanup/expiration may remove the abandoned
                     * multipart session.
                     */
                }
            }

            throw;
        }
    }

    private PreviewBytes GeneratePreview(
        byte[] original)
    {
        using var sourceStream =
            new MemoryStream(
                original,
                writable:
                    false);

        using var codec =
            SKCodec.Create(
                sourceStream)
            ??
            throw Validation(
                "artifact.rich_text_asset.preview_decode_invalid",
                "Released image could not be decoded for inline preview generation.");

        var sourceInfo =
            codec.Info;

        if (
            sourceInfo.Width <= 0 ||
            sourceInfo.Height <= 0)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_dimensions_invalid",
                "Released image has invalid decoded dimensions.");
        }

        var decodedPixels =
            checked(
                (long)sourceInfo.Width *
                sourceInfo.Height);

        if (
            decodedPixels >
                _limits.MaxDecodedPixels)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_pixel_budget_exceeded",
                "Released image exceeds the configured decoded-pixel safety limit.");
        }

        var origin =
            codec.EncodedOrigin;

        var swapsDimensions =
            origin >=
                SKEncodedOrigin.LeftTop;

        var orientedSourceWidth =
            swapsDimensions
                ? sourceInfo.Height
                : sourceInfo.Width;

        var orientedSourceHeight =
            swapsDimensions
                ? sourceInfo.Width
                : sourceInfo.Height;

        var scale =
            Math.Min(
                1d,
                Math.Min(
                    (double)_limits.MaxWidth /
                        orientedSourceWidth,
                    (double)_limits.MaxHeight /
                        orientedSourceHeight));

        var targetWidth =
            Math.Max(
                1,
                checked(
                    (int)Math.Round(
                        orientedSourceWidth *
                        scale)));

        var targetHeight =
            Math.Max(
                1,
                checked(
                    (int)Math.Round(
                        orientedSourceHeight *
                        scale)));

        var sourceTargetWidth =
            swapsDimensions
                ? targetHeight
                : targetWidth;

        var sourceTargetHeight =
            swapsDimensions
                ? targetWidth
                : targetHeight;

        var requestedDecodeScale =
            Math.Min(
                1f,
                Math.Min(
                    (float)sourceTargetWidth /
                        sourceInfo.Width,
                    (float)sourceTargetHeight /
                        sourceInfo.Height));

        var scaledDimensions =
            codec.GetScaledDimensions(
                Math.Max(
                    requestedDecodeScale,
                    0.001f));

        if (
            scaledDimensions.Width <= 0 ||
            scaledDimensions.Height <= 0)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_scaled_dimensions_invalid",
                "Image codec returned invalid scaled preview dimensions.");
        }

        var decodeInfo =
            new SKImageInfo(
                scaledDimensions.Width,
                scaledDimensions.Height,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);

        using var decoded =
            new SKBitmap(
                decodeInfo);

        var decodeResult =
            codec.GetPixels(
                decodeInfo,
                decoded.GetPixels());

        if (
            decodeResult !=
                SKCodecResult.Success)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_decode_failed",
                $"Image decoder returned {decodeResult} while producing an inline preview.");
        }

        using var oriented =
            ApplyEncodedOrientation(
                decoded,
                origin);

        SKBitmap? resized =
            null;

        var previewBitmap =
            oriented;

        try
        {
            if (
                oriented.Width !=
                    targetWidth ||
                oriented.Height !=
                    targetHeight)
            {
                resized =
                    oriented.Resize(
                        new SKSizeI(
                            targetWidth,
                            targetHeight),
                        new SKSamplingOptions(
                            SKCubicResampler
                                .Mitchell))
                    ??
                    throw Validation(
                        "artifact.rich_text_asset.preview_resize_failed",
                        "Inline image preview could not be resized.");

                previewBitmap =
                    resized;
            }

            using var encoded =
                previewBitmap.Encode(
                    SKEncodedImageFormat.Webp,
                    _limits.WebpQuality)
                ??
                throw Validation(
                    "artifact.rich_text_asset.preview_encode_failed",
                    "Inline image preview could not be encoded.");

            var bytes =
                encoded.ToArray();

            if (
                bytes.Length <= 0)
            {
                throw Validation(
                    "artifact.rich_text_asset.preview_encode_empty",
                    "Inline image preview encoder returned empty content.");
            }

            return new PreviewBytes(
                bytes,
                previewBitmap.Width,
                previewBitmap.Height);
        }
        finally
        {
            resized?.Dispose();
        }
    }

    private static SKBitmap
        ApplyEncodedOrientation(
            SKBitmap source,
            SKEncodedOrigin origin)
    {
        var swapsDimensions =
            origin >=
                SKEncodedOrigin.LeftTop;

        var destinationWidth =
            swapsDimensions
                ? source.Height
                : source.Width;

        var destinationHeight =
            swapsDimensions
                ? source.Width
                : source.Height;

        var destination =
            new SKBitmap(
                new SKImageInfo(
                    destinationWidth,
                    destinationHeight,
                    SKColorType.Rgba8888,
                    SKAlphaType.Premul));

        using var canvas =
            new SKCanvas(
                destination);

        canvas.Clear(
            SKColors.Transparent);

        canvas.SetMatrix(
            OrientationMatrix(
                origin,
                destinationWidth,
                destinationHeight));

        canvas.DrawBitmap(
            source,
            0,
            0,
            new SKSamplingOptions(
                SKFilterMode.Nearest));

        canvas.Flush();

        return destination;
    }

    private static SKMatrix OrientationMatrix(
        SKEncodedOrigin origin,
        int width,
        int height)
    {
        return origin switch
        {
            SKEncodedOrigin.TopRight =>
                new SKMatrix(
                    -1, 0, width,
                    0, 1, 0,
                    0, 0, 1),

            SKEncodedOrigin.BottomRight =>
                new SKMatrix(
                    -1, 0, width,
                    0, -1, height,
                    0, 0, 1),

            SKEncodedOrigin.BottomLeft =>
                new SKMatrix(
                    1, 0, 0,
                    0, -1, height,
                    0, 0, 1),

            SKEncodedOrigin.LeftTop =>
                new SKMatrix(
                    0, 1, 0,
                    1, 0, 0,
                    0, 0, 1),

            SKEncodedOrigin.RightTop =>
                new SKMatrix(
                    0, -1, width,
                    1, 0, 0,
                    0, 0, 1),

            SKEncodedOrigin.RightBottom =>
                new SKMatrix(
                    0, -1, width,
                    -1, 0, height,
                    0, 0, 1),

            SKEncodedOrigin.LeftBottom =>
                new SKMatrix(
                    0, 1, 0,
                    -1, 0, height,
                    0, 0, 1),

            _ =>
                SKMatrix.Identity
        };
    }

    private async Task<byte[]>
        DownloadVerifiedOriginalAsync(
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
                    TimeSpan.FromMinutes(
                        5)),
                cancellationToken);

        ValidateDownloadAuthorization(
            authorization,
            DateTime.UtcNow);

        var client =
            _httpClientFactory.CreateClient(
                ProcessorHttpClientName);

        using var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                authorization.DownloadUri);

        ApplyRequestHeaders(
            request,
            authorization.RequiredHeaders);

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
                "artifact.rich_text_asset.preview_original_read_failed",
                "Released image could not be read for preview generation.");
        }

        if (
            response.Content.Headers
                .ContentLength.HasValue &&
            response.Content.Headers
                .ContentLength.Value !=
                asset.ExpectedBytes)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_original_size_mismatch",
                "Released image length does not match its governed integrity metadata.");
        }

        await using var source =
            await response.Content
                .ReadAsStreamAsync(
                    cancellationToken);

        using var output =
            new MemoryStream(
                checked(
                    (int)Math.Min(
                        asset.ExpectedBytes,
                        int.MaxValue)));

        using var hash =
            IncrementalHash.CreateHash(
                HashAlgorithmName.SHA256);

        var buffer =
            new byte[
                128 *
                1024];

        long total =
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

            total =
                checked(
                    total +
                    read);

            if (
                total >
                    asset.ExpectedBytes)
            {
                throw Validation(
                    "artifact.rich_text_asset.preview_original_size_mismatch",
                    "Released image exceeded its governed byte length during preview generation.");
            }

            hash.AppendData(
                buffer,
                0,
                read);

            await output.WriteAsync(
                buffer.AsMemory(
                    0,
                    read),
                cancellationToken);
        }

        if (
            total !=
                asset.ExpectedBytes)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_original_size_mismatch",
                "Released image byte length changed before preview generation.");
        }

        var sha256 =
            Convert.ToHexString(
                    hash.GetHashAndReset())
                .ToLowerInvariant();

        if (
            !string.Equals(
                sha256,
                asset.ExpectedSha256,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.rich_text_asset.preview_original_sha256_mismatch",
                "Released image SHA-256 changed before preview generation.");
        }

        return output.ToArray();
    }

    private async Task<string>
        UploadPreviewPartAsync(
            ArtifactObjectStoragePartDestination destination,
            byte[] bytes,
            CancellationToken cancellationToken)
    {
        ValidateUploadAuthorization(
            destination,
            DateTime.UtcNow);

        var client =
            _httpClientFactory.CreateClient(
                ProcessorHttpClientName);

        using var content =
            new ByteArrayContent(
                bytes);

        using var request =
            new HttpRequestMessage(
                HttpMethod.Put,
                destination.UploadUri)
            {
                Content =
                    content
            };

        ApplyRequestHeaders(
            request,
            destination.RequiredHeaders,
            content);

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
                "artifact.rich_text_asset.preview_upload_failed",
                $"Object storage rejected generated preview upload with HTTP {(int)response.StatusCode}.");
        }

        var providerETag =
            response.Headers
                .ETag
                ?.ToString();

        if (
            string.IsNullOrWhiteSpace(
                providerETag) &&
            response.Headers.TryGetValues(
                "ETag",
                out var rawEtags))
        {
            providerETag =
                rawEtags
                    .FirstOrDefault();
        }

        if (
            string.IsNullOrWhiteSpace(
                providerETag))
        {
            throw Validation(
                "artifact.rich_text_asset.preview_etag_missing",
                "Object storage did not return an ETag for the generated preview.");
        }

        return providerETag.Trim();
    }

    private static void ApplyRequestHeaders(
        HttpRequestMessage request,
        IReadOnlyDictionary<string, string>
            requiredHeaders,
        HttpContent? content = null)
    {
        foreach (
            var header
            in requiredHeaders)
        {
            ValidateHeader(
                header.Key,
                header.Value);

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
                    "artifact.rich_text_asset.preview_header_denied",
                    "Storage provider requested a prohibited preview transfer header.");
            }

            if (
                request.Headers
                    .TryAddWithoutValidation(
                        header.Key,
                        header.Value))
            {
                continue;
            }

            if (
                content is not null &&
                content.Headers
                    .TryAddWithoutValidation(
                        header.Key,
                        header.Value))
            {
                continue;
            }

            throw Validation(
                "artifact.rich_text_asset.preview_header_invalid",
                "Storage provider returned an unsupported preview transfer header.");
        }
    }

    private static void ValidateHeader(
        string name,
        string value)
    {
        if (
            string.IsNullOrWhiteSpace(
                name) ||
            name.Length > 256 ||
            name.Any(
                char.IsControl) ||
            name.Any(
                char.IsWhiteSpace) ||
            name.Contains(
                ':') ||
            value is null ||
            value.Length > 4096 ||
            value.Any(
                char.IsControl))
        {
            throw Validation(
                "artifact.rich_text_asset.preview_authorization_invalid",
                "Object storage returned invalid preview authorization headers.");
        }
    }

    private static void ValidateDownloadAuthorization(
        ArtifactObjectStorageDownloadAuthorization
            authorization,
        DateTime nowUtc)
    {
        if (
            authorization is null ||
            string.IsNullOrWhiteSpace(
                authorization.DownloadUri) ||
            !TryValidateTransferUri(
                authorization.DownloadUri) ||
            authorization.ExpiresAtUtc <=
                nowUtc ||
            authorization.ExpiresAtUtc >
                nowUtc +
                MaximumSignedTransferLifetime ||
            authorization.RequiredHeaders is null ||
            authorization.RequiredHeaders.Count >
                32)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_authorization_invalid",
                "Object storage returned an invalid preview download authorization.");
        }
    }

    private static void ValidateUploadAuthorization(
        ArtifactObjectStoragePartDestination
            authorization,
        DateTime nowUtc)
    {
        if (
            authorization is null ||
            string.IsNullOrWhiteSpace(
                authorization.UploadUri) ||
            !TryValidateTransferUri(
                authorization.UploadUri) ||
            authorization.ExpiresAtUtc <=
                nowUtc ||
            authorization.ExpiresAtUtc >
                nowUtc +
                MaximumSignedTransferLifetime ||
            authorization.RequiredHeaders is null ||
            authorization.RequiredHeaders.Count >
                32)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_authorization_invalid",
                "Object storage returned an invalid preview upload authorization.");
        }
    }

    private static bool TryValidateTransferUri(
        string value)
    {
        if (
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri) ||
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            !string.IsNullOrEmpty(
                uri.Fragment))
        {
            return false;
        }

        if (
            string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttp,
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return
            string.Equals(
                uri.Host,
                "localhost",
                StringComparison.OrdinalIgnoreCase) ||
            IPAddress.TryParse(
                uri.Host,
                out var address) &&
            IPAddress.IsLoopback(
                address);
    }

    private async Task<
        OrganizationArtifactRichTextAsset>
        RequireAssetAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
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
                "artifact.rich_text_asset.preview_identity_required",
                "Organization, Artifact, and governed image identifiers are required.");
        }

        return await _db
            .OrganizationArtifactRichTextAssets
            .SingleOrDefaultAsync(
                asset =>
                    asset.Id ==
                        assetId &&
                    asset.OrganizationId ==
                        organizationId &&
                    asset.ArtifactId ==
                        artifactId,
                cancellationToken)
            ??
            throw Validation(
                "artifact.rich_text_asset.preview_not_found",
                "Governed image was not found in the exact Organization Artifact scope.");
    }

    private static void RequireReleasedOriginal(
        OrganizationArtifactRichTextAsset asset)
    {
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
                ArtifactMalwareScanStates
                    .Clean,
                StringComparison.Ordinal) ||
            !asset.SignatureVerified ||
            !asset.SignatureVerifiedAtUtc.HasValue)
        {
            throw Validation(
                "artifact.rich_text_asset.preview_original_not_released",
                "Inline preview generation requires a signature-verified malware-clean released original.");
        }
    }

    private static bool PreviewReady(
        OrganizationArtifactRichTextAsset asset)
    {
        return
            string.Equals(
                asset.PreviewStatus,
                OrganizationArtifactRichTextAssetPreviewStatuses
                    .Ready,
                StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(
                asset.PreviewStorageObjectKey) &&
            string.Equals(
                asset.PreviewContentType,
                PreviewContentType,
                StringComparison.Ordinal) &&
            asset.PreviewBytes.HasValue &&
            asset.PreviewBytes.Value >
                0 &&
            !string.IsNullOrWhiteSpace(
                asset.PreviewSha256) &&
            asset.PreviewSha256.Length ==
                64 &&
            asset.PreviewWidth.HasValue &&
            asset.PreviewWidth.Value >
                0 &&
            asset.PreviewHeight.HasValue &&
            asset.PreviewHeight.Value >
                0 &&
            asset.PreviewGeneratedAtUtc
                .HasValue;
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
                "artifact.rich_text_asset.preview_actor_invalid",
                "Governed image preview operations require an attributed actor security context.");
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
                    System.Text.Json
                        .JsonSerializer
                        .Serialize(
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
                    "Governed image preview state changed concurrently.");
        }
    }

    private async Task
        TryDeleteGeneratedPreviewAsync(
            Guid organizationId,
            ArtifactStoredObjectInfo stored,
            CancellationToken cancellationToken)
    {
        try
        {
            await _storage.DeleteAsync(
                new ArtifactObjectStorageDeleteRequest(
                    organizationId,
                    stored.StorageObjectKey,
                    stored.Bytes,
                    stored.Sha256),
                cancellationToken);
        }
        catch
        {
            /*
             * Never hide the primary preview-generation failure.
             * An unreferenced derivative is not authoritative and
             * can be reconciled by storage maintenance.
             */
        }
    }

    private static string
        CreatePreviewStorageObjectKey(
            Guid organizationId,
            Guid artifactId,
            Guid assetId)
    {
        return string.Join(
            "/",
            "derived",
            organizationId.ToString(
                "N"),
            "library",
            artifactId.ToString(
                "N"),
            "rich-text-assets",
            assetId.ToString(
                "N"),
            "inline",
            $"{Guid.NewGuid():N}.webp");
    }

    private static string PreviewFileName(
        OrganizationArtifactRichTextAsset asset)
    {
        return
            $"{asset.Id:N}.inline.webp";
    }

    private static string ErrorCode(
        Exception exception)
    {
        return exception switch
        {
            OrganizationArtifactRichTextAssetValidationException
                validation =>
                    validation.Code,

            OrganizationArtifactRichTextAssetConcurrencyException =>
                "artifact.rich_text_asset.preview_concurrency",

            ArtifactObjectStorageUnavailableException =>
                "artifact.rich_text_asset.preview_storage_unavailable",

            NotSupportedException =>
                "artifact.rich_text_asset.preview_storage_unsupported",

            _ =>
                "artifact.rich_text_asset.preview_generation_failed"
        };
    }

    private static string? Normalize(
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

    private sealed record PreviewBytes(
        byte[] Bytes,
        int Width,
        int Height);

    private sealed record GeneratedPreview(
        ArtifactStoredObjectInfo Stored,
        int Width,
        int Height);
}

public sealed record
    AuthorizeOrganizationArtifactRichTextAssetPreviewCommand(
        Guid OrganizationId,
        Guid ArtifactId,
        Guid AssetId,
        DefinitionActorContext Actor);

public sealed record
    OrganizationArtifactRichTextAssetPreviewAuthorizationResult(
        Guid AssetId,
        Guid ArtifactId,
        string ContentType,
        long FileSizeBytes,
        string Sha256,
        int Width,
        int Height,
        string DownloadUri,
        DateTime ExpiresAtUtc,
        IReadOnlyDictionary<
            string,
            string> RequiredHeaders);
