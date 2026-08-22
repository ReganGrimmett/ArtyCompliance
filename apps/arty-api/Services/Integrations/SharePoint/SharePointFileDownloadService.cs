using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Arty.Application.Integrations.SharePoint;

namespace Arty.Api.Services.Integrations.SharePoint;

public sealed class SharePointDownloadedFile
    : IAsyncDisposable
{
    public SharePointDownloadedFile(
        FileStream content,
        long bytes,
        string sha256)
    {
        Content = content;
        Bytes = bytes;
        Sha256 = sha256;
    }

    public FileStream Content { get; }

    public long Bytes { get; }

    public string Sha256 { get; }

    public ValueTask DisposeAsync()
    {
        return Content.DisposeAsync();
    }
}

public sealed class SharePointFileDownloadService
{
    public const string DownloadHttpClientName =
        "SharePointPreauthenticatedDownload";

    private const int MaximumRedirects =
        3;

    private readonly IHttpClientFactory
        _httpClientFactory;

    private readonly ISharePointAccessTokenProvider
        _tokenProvider;

    public SharePointFileDownloadService(
        IHttpClientFactory httpClientFactory,
        ISharePointAccessTokenProvider tokenProvider)
    {
        _httpClientFactory =
            httpClientFactory;

        _tokenProvider =
            tokenProvider;
    }

    public async Task<SharePointDownloadedFile>
        DownloadAsync(
            SharePointAuthorizedConnection authorized,
            string itemId,
            long expectedBytes,
            CancellationToken cancellationToken = default)
    {
        itemId =
            SharePointIntegrationRules
                .ValidateItemId(
                    itemId);

        if (
            expectedBytes <= 0 ||
            expectedBytes >
                SharePointManagedDocumentImportRules
                    .MaximumImportBytes)
        {
            throw Failure(
                "sharepoint.download.size_invalid",
                "SharePoint download size is outside the permitted import boundary.");
        }

        var profile =
            authorized.Connection.Profile;

        var token =
            await _tokenProvider
                .GetAccessTokenAsync(
                    new SharePointTokenRequest(
                        authorized.Connection,
                        authorized.Actor),
                    cancellationToken);

        var graphRoot =
            profile.GraphRoot.AbsoluteUri
                .TrimEnd('/');

        var driveId =
            Uri.EscapeDataString(
                profile.DriveId);

        var stableItemId =
            Uri.EscapeDataString(
                itemId);

        var contentUri =
            new Uri(
                $"{graphRoot}/v1.0/drives/{driveId}/items/{stableItemId}/content",
                UriKind.Absolute);

        SharePointIntegrationRules
            .ValidateGraphUri(
                contentUri,
                SharePointIntegrationRules
                    .ResolveCloud(
                        profile.CloudEnvironment));

        var graphClient =
            _httpClientFactory.CreateClient(
                SharePointGraphClient
                    .HttpClientName);

        using var graphRequest =
            new HttpRequestMessage(
                HttpMethod.Get,
                contentUri);

        graphRequest.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        using var graphResponse =
            await graphClient.SendAsync(
                graphRequest,
                HttpCompletionOption
                    .ResponseHeadersRead,
                cancellationToken);

        if (
            graphResponse.StatusCode !=
                HttpStatusCode.Redirect ||
            graphResponse.Headers.Location
                is not Uri location)
        {
            throw Failure(
                "sharepoint.download.redirect_missing",
                "Microsoft Graph did not return the expected preauthenticated SharePoint download redirect.");
        }

        if (!location.IsAbsoluteUri)
        {
            location =
                new Uri(
                    contentUri,
                    location);
        }

        return await DownloadPreauthenticatedAsync(
            location,
            expectedBytes,
            cancellationToken);
    }

    private async Task<SharePointDownloadedFile>
        DownloadPreauthenticatedAsync(
            Uri initialUri,
            long expectedBytes,
            CancellationToken cancellationToken)
    {
        var client =
            _httpClientFactory.CreateClient(
                DownloadHttpClientName);

        var currentUri =
            initialUri;

        HttpResponseMessage? response =
            null;

        try
        {
            for (
                var redirect = 0;
                redirect <= MaximumRedirects;
                redirect++)
            {
                SharePointDownloadNetworkPolicy
                    .ValidateUri(
                        currentUri);

                using var request =
                    new HttpRequestMessage(
                        HttpMethod.Get,
                        currentUri);

                /*
                 * Intentionally no Authorization header.
                 * The destination is preauthenticated by
                 * Microsoft Graph.
                 */
                response =
                    await client.SendAsync(
                        request,
                        HttpCompletionOption
                            .ResponseHeadersRead,
                        cancellationToken);

                if (
                    IsRedirect(
                        response.StatusCode))
                {
                    if (
                        redirect ==
                            MaximumRedirects ||
                        response.Headers.Location
                            is not Uri next)
                    {
                        throw Failure(
                            "sharepoint.download.redirect_invalid",
                            "SharePoint download redirect chain exceeded the permitted boundary.");
                    }

                    if (!next.IsAbsoluteUri)
                    {
                        next =
                            new Uri(
                                currentUri,
                                next);
                    }

                    response.Dispose();
                    response = null;

                    currentUri =
                        next;

                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw Failure(
                        "sharepoint.download.failed",
                        "SharePoint file download failed.");
                }

                break;
            }

            if (
                response is null ||
                !response.IsSuccessStatusCode)
            {
                throw Failure(
                    "sharepoint.download.failed",
                    "SharePoint file download did not complete successfully.");
            }

            if (
                response.Content.Headers
                    .ContentLength.HasValue &&
                response.Content.Headers
                    .ContentLength.Value >
                    expectedBytes)
            {
                throw Failure(
                    "sharepoint.download.length_mismatch",
                    "SharePoint download exceeded the expected source size.");
            }

            var tempPath =
                Path.Combine(
                    Path.GetTempPath(),
                    "arty-sharepoint-" +
                    Guid.NewGuid()
                        .ToString("N") +
                    ".tmp");

            FileStream? output =
                null;

            try
            {
                output =
                    new FileStream(
                        tempPath,
                        FileMode.CreateNew,
                        FileAccess.ReadWrite,
                        FileShare.None,
                        131072,
                        FileOptions.Asynchronous |
                        FileOptions.SequentialScan |
                        FileOptions.DeleteOnClose);

                await using var input =
                    await response.Content
                        .ReadAsStreamAsync(
                            cancellationToken);

                using var hash =
                    IncrementalHash.CreateHash(
                        HashAlgorithmName.SHA256);

                var buffer =
                    new byte[131072];

                long total =
                    0;

                while (true)
                {
                    var read =
                        await input.ReadAsync(
                            buffer.AsMemory(
                                0,
                                buffer.Length),
                            cancellationToken);

                    if (read == 0)
                    {
                        break;
                    }

                    total +=
                        read;

                    if (
                        total >
                            expectedBytes ||
                        total >
                            SharePointManagedDocumentImportRules
                                .MaximumImportBytes)
                    {
                        throw Failure(
                            "sharepoint.download.length_mismatch",
                            "SharePoint download exceeded the expected governed size.");
                    }

                    hash.AppendData(
                        buffer.AsSpan(
                            0,
                            read));

                    await output.WriteAsync(
                        buffer.AsMemory(
                            0,
                            read),
                        cancellationToken);
                }

                if (total != expectedBytes)
                {
                    throw Failure(
                        "sharepoint.download.length_mismatch",
                        "Downloaded SharePoint bytes do not match the source metadata size.");
                }

                await output.FlushAsync(
                    cancellationToken);

                output.Position =
                    0;

                var sha256 =
                    Convert
                        .ToHexString(
                            hash.GetHashAndReset())
                        .ToLowerInvariant();

                var result =
                    new SharePointDownloadedFile(
                        output,
                        total,
                        sha256);

                output =
                    null;

                return result;
            }
            finally
            {
                if (output is not null)
                {
                    await output.DisposeAsync();
                }
            }
        }
        finally
        {
            response?.Dispose();
        }
    }

    private static bool IsRedirect(
        HttpStatusCode statusCode)
    {
        return
            statusCode ==
                HttpStatusCode.MovedPermanently ||
            statusCode ==
                HttpStatusCode.Redirect ||
            statusCode ==
                HttpStatusCode.RedirectMethod ||
            statusCode ==
                HttpStatusCode.TemporaryRedirect ||
            statusCode ==
                HttpStatusCode.PermanentRedirect;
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