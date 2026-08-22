using Arty.Api.Data.Tenant.Artifacts;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Arty.Application.Artifacts;
using Arty.Application.Integrations.SharePoint;

namespace Arty.Api.Services.Integrations.SharePoint;

public sealed class ArtifactObjectStorageTransferService
{
    public const string HttpClientName =
        "GovernedObjectStorageTransfer";

    private const int PartSizeBytes =
        8 * 1024 * 1024;

    private const int MaximumPartCount =
        10000;

    private readonly IArtifactObjectStorage
        _storage;

    private readonly IHttpClientFactory
        _httpClientFactory;

    public ArtifactObjectStorageTransferService(
        IArtifactObjectStorage storage,
        IHttpClientFactory httpClientFactory)
    {
        _storage =
            storage;

        _httpClientFactory =
            httpClientFactory;
    }

    public async Task<ArtifactStoredObjectInfo>
        UploadAsync(
            Guid organizationId,
            Guid managedDocumentId,
            Guid idempotencyKey,
            string sourceFingerprint,
            Stream content,
            long expectedBytes,
            string expectedSha256,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            content);

        if (
            !content.CanRead ||
            !content.CanSeek)
        {
            throw Failure(
                "sharepoint.import.stream_invalid",
                "Governed import content must be a readable seekable stream.");
        }

        if (
            expectedBytes <= 0 ||
            string.IsNullOrWhiteSpace(
                expectedSha256) ||
            expectedSha256.Length != 64)
        {
            throw Failure(
                "sharepoint.import.integrity_invalid",
                "Governed import integrity metadata is invalid.");
        }

        content.Position =
            0;

        var storageObjectKey =
            SharePointManagedDocumentImportRules
                .CreateStorageObjectKey(
                    organizationId,
                    managedDocumentId,
                    idempotencyKey,
                    sourceFingerprint);

        var transferId =
            SharePointManagedDocumentImportRules
                .CreateTransferId(
                    organizationId,
                    managedDocumentId,
                    idempotencyKey);

        var partCountLong =
            (
                expectedBytes +
                PartSizeBytes -
                1L
            ) /
            PartSizeBytes;

        if (
            partCountLong <= 0 ||
            partCountLong >
                MaximumPartCount)
        {
            throw Failure(
                "sharepoint.import.part_count_invalid",
                "Governed import requires an unsupported number of storage parts.");
        }

        var partCount =
            checked(
                (int)partCountLong);

        ArtifactObjectStorageSession? session =
            null;

        try
        {
            session =
                await _storage.BeginAsync(
                    new ArtifactObjectStorageSessionRequest(
                        organizationId,
                        transferId,
                        storageObjectKey,
                        expectedBytes,
                        expectedSha256,
                        partCount),
                    cancellationToken);

            if (
                string.IsNullOrWhiteSpace(
                    session.ProviderSessionId))
            {
                throw Failure(
                    "sharepoint.import.storage_session_invalid",
                    "Object storage returned an invalid governed import session.");
            }

            var completed =
                new List<
                    ArtifactObjectStorageCompletedPart>(
                        partCount);

            var client =
                _httpClientFactory.CreateClient(
                    HttpClientName);

            long consumed =
                0;

            for (
                var partNumber = 1;
                partNumber <= partCount;
                partNumber++)
            {
                var remaining =
                    expectedBytes -
                    consumed;

                var expectedPartBytes =
                    checked(
                        (int)Math.Min(
                            remaining,
                            PartSizeBytes));

                var buffer =
                    new byte[
                        expectedPartBytes];

                var offset =
                    0;

                while (
                    offset <
                        expectedPartBytes)
                {
                    var read =
                        await content.ReadAsync(
                            buffer.AsMemory(
                                offset,
                                expectedPartBytes -
                                    offset),
                            cancellationToken);

                    if (read == 0)
                    {
                        throw Failure(
                            "sharepoint.import.stream_truncated",
                            "Governed import stream ended before the expected byte length.");
                    }

                    offset +=
                        read;
                }

                var partSha256 =
                    Convert
                        .ToHexString(
                            SHA256.HashData(
                                buffer))
                        .ToLowerInvariant();

                var destination =
                    await _storage
                        .AuthorizePartAsync(
                            new ArtifactObjectStoragePartRequest(
                                organizationId,
                                transferId,
                                session.ProviderSessionId,
                                storageObjectKey,
                                partNumber,
                                expectedPartBytes),
                            cancellationToken);

                if (
                    !Uri.TryCreate(
                        destination.UploadUri,
                        UriKind.Absolute,
                        out var uploadUri) ||
                    !string.Equals(
                        uploadUri.Scheme,
                        Uri.UriSchemeHttps,
                        StringComparison.OrdinalIgnoreCase) ||
                    !string.IsNullOrEmpty(
                        uploadUri.UserInfo) ||
                    !string.IsNullOrEmpty(
                        uploadUri.Fragment) ||
                    destination.ExpiresAtUtc <=
                        DateTime.UtcNow)
                {
                    throw Failure(
                        "sharepoint.import.storage_destination_invalid",
                        "Object storage returned an invalid governed upload destination.");
                }

                using var request =
                    new HttpRequestMessage(
                        HttpMethod.Put,
                        uploadUri);

                request.Content =
                    new ByteArrayContent(
                        buffer);

                foreach (
                    var header
                    in destination.RequiredHeaders)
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
                        throw Failure(
                            "sharepoint.import.storage_header_denied",
                            "Object storage requested a prohibited upload header.");
                    }

                    if (
                        !request.Headers
                            .TryAddWithoutValidation(
                                header.Key,
                                header.Value))
                    {
                        if (
                            !request.Content.Headers
                                .TryAddWithoutValidation(
                                    header.Key,
                                    header.Value))
                        {
                            throw Failure(
                                "sharepoint.import.storage_header_invalid",
                                "Object storage returned an unsupported upload header.");
                        }
                    }
                }

                using var response =
                    await client.SendAsync(
                        request,
                        HttpCompletionOption
                            .ResponseHeadersRead,
                        cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    throw Failure(
                        "sharepoint.import.storage_upload_failed",
                        "Governed object-storage upload failed.");
                }

                var providerETag =
                    response.Headers.ETag?.Tag;

                if (
                    string.IsNullOrWhiteSpace(
                        providerETag) &&
                    response.Headers.TryGetValues(
                        "ETag",
                        out var values))
                {
                    providerETag =
                        values.FirstOrDefault();
                }

                if (
                    string.IsNullOrWhiteSpace(
                        providerETag))
                {
                    throw Failure(
                        "sharepoint.import.storage_etag_missing",
                        "Object storage did not return required part integrity metadata.");
                }

                completed.Add(
                    new ArtifactObjectStorageCompletedPart(
                        partNumber,
                        expectedPartBytes,
                        partSha256,
                        providerETag));

                consumed +=
                    expectedPartBytes;
            }

            if (
                consumed !=
                    expectedBytes ||
                content.Position !=
                    expectedBytes)
            {
                throw Failure(
                    "sharepoint.import.storage_length_mismatch",
                    "Governed storage transfer did not consume the exact expected byte length.");
            }

            var stored =
                await _storage.CompleteAsync(
                    new ArtifactObjectStorageCompletionRequest(
                        organizationId,
                        transferId,
                        session.ProviderSessionId,
                        storageObjectKey,
                        completed),
                    cancellationToken);

            if (
                !string.Equals(
                    stored.StorageObjectKey,
                    storageObjectKey,
                    StringComparison.Ordinal) ||
                stored.Bytes !=
                    expectedBytes ||
                !string.Equals(
                    stored.Sha256,
                    expectedSha256,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw Failure(
                    "sharepoint.import.storage_integrity_mismatch",
                    "Object storage completion did not match the governed import integrity contract.");
            }

            return stored;
        }
        catch (
            ArtifactObjectStorageUnavailableException)
        {
            throw new SharePointIntegrationRuntimeException(
                StatusCodes.Status503ServiceUnavailable,
                "sharepoint.import.storage_unavailable",
                "Authoritative object storage is unavailable for SharePoint import.");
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
                        organizationId,
                        transferId,
                        session.ProviderSessionId,
                        storageObjectKey,
                        CancellationToken.None);
                }
                catch
                {
                    /*
                     * Best effort. The deterministic object key
                     * preserves retry/reconciliation identity.
                     */
                }
            }

            throw;
        }
    }

    private static SharePointIntegrationRuntimeException
        Failure(
            string code,
            string message)
    {
        return new SharePointIntegrationRuntimeException(
            StatusCodes.Status502BadGateway,
            code,
            message);
    }
}