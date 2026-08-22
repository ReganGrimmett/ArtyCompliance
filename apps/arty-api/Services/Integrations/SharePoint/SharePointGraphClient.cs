using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Arty.Application.Integrations.SharePoint;
using Arty.Application.Security;

namespace Arty.Api.Services.Integrations.SharePoint;

public sealed class SharePointGraphClient
{
    public const string HttpClientName =
        "SharePointGraph";

    private const int MaximumResponseBytes =
        4 * 1024 * 1024;

    private const int MaximumAttempts =
        3;

    private readonly IHttpClientFactory
        _httpClientFactory;

    private readonly ISharePointAccessTokenProvider
        _tokenProvider;

    public SharePointGraphClient(
        IHttpClientFactory httpClientFactory,
        ISharePointAccessTokenProvider tokenProvider)
    {
        _httpClientFactory =
            httpClientFactory;

        _tokenProvider =
            tokenProvider;
    }

    public async Task<SharePointItemDescriptor>
        GetItemAsync(
            SharePointResolvedConnection connection,
            ActiveSecurityContext actor,
            string itemId,
            CancellationToken cancellationToken = default)
    {
        itemId =
            SharePointIntegrationRules
                .ValidateItemId(
                    itemId);

        var token =
            await _tokenProvider
                .GetAccessTokenAsync(
                    new SharePointTokenRequest(
                        connection,
                        actor),
                    cancellationToken);

        var uri =
            BuildItemUri(
                connection.Profile,
                itemId,
                children: false,
                take: null);

        using var response =
            await SendAsync(
                uri,
                token,
                cancellationToken);

        var json =
            await ReadBoundedStringAsync(
                response.Content,
                cancellationToken);

        using var document =
            JsonDocument.Parse(
                json);

        return ParseItem(
            document.RootElement);
    }

    public async Task<SharePointChildrenResult>
        ListChildrenAsync(
            SharePointResolvedConnection connection,
            ActiveSecurityContext actor,
            string parentItemId,
            int take,
            CancellationToken cancellationToken = default)
    {
        parentItemId =
            SharePointIntegrationRules
                .ValidateItemId(
                    parentItemId);

        take =
            Math.Clamp(
                take <= 0
                    ? 50
                    : take,
                1,
                SharePointIntegrationRules
                    .MaximumItemsPerRequest);

        var token =
            await _tokenProvider
                .GetAccessTokenAsync(
                    new SharePointTokenRequest(
                        connection,
                        actor),
                    cancellationToken);

        var cloud =
            SharePointIntegrationRules
                .ResolveCloud(
                    connection.Profile
                        .CloudEnvironment);

        Uri? currentUri =
            BuildItemUri(
                connection.Profile,
                parentItemId,
                children: true,
                take);

        var results =
            new List<SharePointItemDescriptor>();

        var pageCount =
            0;

        while (
            currentUri is not null &&
            results.Count < take)
        {
            pageCount++;

            if (
                pageCount >
                    SharePointIntegrationRules
                        .MaximumGraphPages)
            {
                throw new SharePointIntegrationRuntimeException(
                    StatusCodes.Status502BadGateway,
                    "sharepoint.graph.page_limit",
                    "Microsoft Graph exceeded the permitted SharePoint paging boundary.");
            }

            SharePointIntegrationRules
                .ValidateGraphUri(
                    currentUri,
                    cloud);

            using var response =
                await SendAsync(
                    currentUri,
                    token,
                    cancellationToken);

            var json =
                await ReadBoundedStringAsync(
                    response.Content,
                    cancellationToken);

            using var document =
                JsonDocument.Parse(
                    json);

            var root =
                document.RootElement;

            if (
                !root.TryGetProperty(
                    "value",
                    out var values) ||
                values.ValueKind !=
                    JsonValueKind.Array)
            {
                throw InvalidGraphResponse();
            }

            foreach (
                var item
                in values.EnumerateArray())
            {
                results.Add(
                    ParseItem(item));

                if (results.Count >= take)
                {
                    break;
                }
            }

            currentUri =
                GetNextLink(
                    root,
                    cloud);
        }

        return new SharePointChildrenResult(
            parentItemId,
            results);
    }

    private async Task<HttpResponseMessage>
        SendAsync(
            Uri uri,
            string accessToken,
            CancellationToken cancellationToken)
    {
        var client =
            _httpClientFactory.CreateClient(
                HttpClientName);

        for (
            var attempt = 1;
            attempt <= MaximumAttempts;
            attempt++)
        {
            using var request =
                new HttpRequestMessage(
                    HttpMethod.Get,
                    uri);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    accessToken);

            request.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue(
                    "application/json"));

            var response =
                await client.SendAsync(
                    request,
                    HttpCompletionOption
                        .ResponseHeadersRead,
                    cancellationToken);

            if (
                IsRetryable(
                    response.StatusCode) &&
                attempt <
                    MaximumAttempts)
            {
                var delay =
                    RetryDelay(
                        response,
                        attempt);

                response.Dispose();

                await Task.Delay(
                    delay,
                    cancellationToken);

                continue;
            }

            if (
                response.IsSuccessStatusCode)
            {
                return response;
            }

            var status =
                response.StatusCode;

            response.Dispose();

            if (
                status ==
                    HttpStatusCode.NotFound)
            {
                throw new SharePointIntegrationRuntimeException(
                    StatusCodes.Status404NotFound,
                    "sharepoint.item.not_found",
                    "The requested SharePoint item was not found.");
            }

            if (
                status ==
                    HttpStatusCode.TooManyRequests ||
                status ==
                    HttpStatusCode.ServiceUnavailable ||
                status ==
                    HttpStatusCode.GatewayTimeout)
            {
                throw new SharePointIntegrationRuntimeException(
                    StatusCodes.Status503ServiceUnavailable,
                    "sharepoint.graph.unavailable",
                    "Microsoft Graph is temporarily unavailable.");
            }

            throw new SharePointIntegrationRuntimeException(
                StatusCodes.Status502BadGateway,
                "sharepoint.graph.request_failed",
                "Microsoft Graph rejected the SharePoint request.");
        }

        throw new SharePointIntegrationRuntimeException(
            StatusCodes.Status503ServiceUnavailable,
            "sharepoint.graph.retry_exhausted",
            "Microsoft Graph retry limit was exhausted.");
    }

    private static Uri BuildItemUri(
        SharePointConnectionProfile profile,
        string itemId,
        bool children,
        int? take)
    {
        var root =
            profile.GraphRoot.AbsoluteUri
                .TrimEnd('/');

        var drive =
            Uri.EscapeDataString(
                profile.DriveId);

        var itemPath =
            string.Equals(
                itemId,
                "root",
                StringComparison.OrdinalIgnoreCase)
                ? "root"
                : "items/" +
                  Uri.EscapeDataString(
                      itemId);

        var path =
            $"{root}/v1.0/drives/{drive}/{itemPath}";

        if (children)
        {
            path +=
                "/children";

            path +=
                "?$select=id,name,size,webUrl,lastModifiedDateTime,eTag,file,folder,package";

            path +=
                $"&$top={take.GetValueOrDefault(50)}";
        }
        else
        {
            path +=
                "?$select=id,name,size,webUrl,lastModifiedDateTime,eTag,file,folder,package";
        }

        var uri =
            new Uri(
                path,
                UriKind.Absolute);

        SharePointIntegrationRules
            .ValidateGraphUri(
                uri,
                SharePointIntegrationRules
                    .ResolveCloud(
                        profile.CloudEnvironment));

        return uri;
    }

    private static Uri? GetNextLink(
        JsonElement root,
        SharePointCloudProfile cloud)
    {
        if (
            !root.TryGetProperty(
                "@odata.nextLink",
                out var nextLink) ||
            nextLink.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            nextLink.ValueKind !=
                JsonValueKind.String ||
            !Uri.TryCreate(
                nextLink.GetString(),
                UriKind.Absolute,
                out var uri))
        {
            throw InvalidGraphResponse();
        }

        SharePointIntegrationRules
            .ValidateGraphUri(
                uri,
                cloud);

        return uri;
    }

    private static SharePointItemDescriptor
        ParseItem(
            JsonElement item)
    {
        if (
            item.ValueKind !=
                JsonValueKind.Object ||
            !item.TryGetProperty(
                "id",
                out var idElement) ||
            idElement.ValueKind !=
                JsonValueKind.String ||
            !item.TryGetProperty(
                "name",
                out var nameElement) ||
            nameElement.ValueKind !=
                JsonValueKind.String)
        {
            throw InvalidGraphResponse();
        }

        var id =
            SharePointIntegrationRules
                .ValidateItemId(
                    idElement.GetString() ??
                    string.Empty);

        var name =
            nameElement.GetString() ??
            string.Empty;

        if (
            string.IsNullOrWhiteSpace(
                name) ||
            name.Length > 1024)
        {
            throw InvalidGraphResponse();
        }

        var itemType =
            item.TryGetProperty(
                "folder",
                out var folder) &&
            folder.ValueKind ==
                JsonValueKind.Object
                ? "Folder"
                : item.TryGetProperty(
                      "package",
                      out var package) &&
                  package.ValueKind ==
                      JsonValueKind.Object
                    ? "Package"
                    : item.TryGetProperty(
                          "file",
                          out var file) &&
                      file.ValueKind ==
                          JsonValueKind.Object
                        ? "File"
                        : "Other";

        long? size =
            null;

        if (
            item.TryGetProperty(
                "size",
                out var sizeElement) &&
            sizeElement.ValueKind ==
                JsonValueKind.Number &&
            sizeElement.TryGetInt64(
                out var sizeValue))
        {
            size =
                sizeValue;
        }

        DateTimeOffset? lastModified =
            null;

        if (
            item.TryGetProperty(
                "lastModifiedDateTime",
                out var modifiedElement) &&
            modifiedElement.ValueKind ==
                JsonValueKind.String &&
            DateTimeOffset.TryParse(
                modifiedElement.GetString(),
                out var parsedModified))
        {
            lastModified =
                parsedModified.ToUniversalTime();
        }

        var eTag =
            OptionalString(
                item,
                "eTag");

        var webUrl =
            OptionalString(
                item,
                "webUrl");

        string? mimeType =
            null;

        if (
            item.TryGetProperty(
                "file",
                out var fileElement) &&
            fileElement.ValueKind ==
                JsonValueKind.Object)
        {
            mimeType =
                OptionalString(
                    fileElement,
                    "mimeType");
        }

        return new SharePointItemDescriptor(
            id,
            name,
            itemType,
            size,
            lastModified,
            eTag,
            webUrl,
            mimeType);
    }

    private static string? OptionalString(
        JsonElement item,
        string propertyName)
    {
        if (
            !item.TryGetProperty(
                propertyName,
                out var value) ||
            value.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            value.ValueKind !=
                JsonValueKind.String)
        {
            throw InvalidGraphResponse();
        }

        var text =
            value.GetString();

        if (
            text is not null &&
            text.Length > 4096)
        {
            throw InvalidGraphResponse();
        }

        return text;
    }

    private static async Task<string>
        ReadBoundedStringAsync(
            HttpContent content,
            CancellationToken cancellationToken)
    {
        if (
            content.Headers.ContentLength.HasValue &&
            content.Headers.ContentLength.Value >
                MaximumResponseBytes)
        {
            throw new SharePointIntegrationRuntimeException(
                StatusCodes.Status502BadGateway,
                "sharepoint.graph.response_too_large",
                "Microsoft Graph metadata response exceeded the permitted size.");
        }

        await using var input =
            await content.ReadAsStreamAsync(
                cancellationToken);

        using var output =
            new MemoryStream();

        var buffer =
            new byte[81920];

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

            if (
                output.Length + read >
                    MaximumResponseBytes)
            {
                throw new SharePointIntegrationRuntimeException(
                    StatusCodes.Status502BadGateway,
                    "sharepoint.graph.response_too_large",
                    "Microsoft Graph metadata response exceeded the permitted size.");
            }

            await output.WriteAsync(
                buffer.AsMemory(
                    0,
                    read),
                cancellationToken);
        }

        return Encoding.UTF8.GetString(
            output.ToArray());
    }

    private static bool IsRetryable(
        HttpStatusCode statusCode)
    {
        return
            statusCode ==
                HttpStatusCode.TooManyRequests ||
            statusCode ==
                HttpStatusCode.ServiceUnavailable ||
            statusCode ==
                HttpStatusCode.GatewayTimeout;
    }

    private static TimeSpan RetryDelay(
        HttpResponseMessage response,
        int attempt)
    {
        TimeSpan delay;

        if (
            response.Headers.RetryAfter?.Delta
                is TimeSpan delta)
        {
            delay =
                delta;
        }
        else if (
            response.Headers.RetryAfter?.Date
                is DateTimeOffset date)
        {
            delay =
                date -
                DateTimeOffset.UtcNow;
        }
        else
        {
            delay =
                TimeSpan.FromMilliseconds(
                    250 *
                    Math.Pow(
                        2,
                        attempt - 1));
        }

        if (delay < TimeSpan.Zero)
        {
            delay =
                TimeSpan.Zero;
        }

        if (
            delay >
                TimeSpan.FromSeconds(5))
        {
            delay =
                TimeSpan.FromSeconds(5);
        }

        return delay;
    }

    private static SharePointIntegrationRuntimeException
        InvalidGraphResponse()
    {
        return new SharePointIntegrationRuntimeException(
            StatusCodes.Status502BadGateway,
            "sharepoint.graph.response_invalid",
            "Microsoft Graph returned an invalid SharePoint metadata response.");
    }
}