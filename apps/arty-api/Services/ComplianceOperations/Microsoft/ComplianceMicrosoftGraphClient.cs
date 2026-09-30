using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class ComplianceMicrosoftGraphClient
{
    public const string HttpClientName =
        "ComplianceMicrosoftGraph";

    private const int MaximumResponseBytes =
        8 * 1024 * 1024;

    private const int MaximumAttempts =
        3;

    private readonly IHttpClientFactory
        _httpClientFactory;

    private readonly IComplianceMicrosoftAccessTokenProvider
        _tokenProvider;

    public ComplianceMicrosoftGraphClient(
        IHttpClientFactory httpClientFactory,
        IComplianceMicrosoftAccessTokenProvider tokenProvider)
    {
        _httpClientFactory =
            httpClientFactory ??
            throw new ArgumentNullException(
                nameof(httpClientFactory));

        _tokenProvider =
            tokenProvider ??
            throw new ArgumentNullException(
                nameof(tokenProvider));
    }

    public async Task<ComplianceMicrosoftGraphPage>
        GetPageAsync(
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions,
            ComplianceMicrosoftExecutionContext execution,
            Uri uri,
            CancellationToken cancellationToken = default)
    {
        ComplianceMicrosoftRuntimeRules
            .ValidateGraphUri(
                uri,
                connection);

        var token =
            await _tokenProvider
                .GetAccessTokenAsync(
                    new ComplianceMicrosoftTokenRequest(
                        connection,
                        requiredPermissions,
                        execution),
                    cancellationToken);

        using var response =
            await SendAsync(
                uri,
                token,
                cancellationToken);

        var json =
            await ReadBoundedStringAsync(
                response.Content,
                cancellationToken);

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(
                    json);
        }
        catch (JsonException)
        {
            throw InvalidResponse();
        }

        using (document)
        {
            var root =
                document.RootElement;

            if (
                root.ValueKind !=
                    JsonValueKind.Object ||
                !root.TryGetProperty(
                    "value",
                    out var values) ||
                values.ValueKind !=
                    JsonValueKind.Array)
            {
                throw InvalidResponse();
            }

            var items =
                values
                    .EnumerateArray()
                    .Select(
                        value =>
                            value.Clone())
                    .ToArray();

            var nextLink =
                ReadOptionalGraphLink(
                    root,
                    "@odata.nextLink",
                    connection);

            var deltaLink =
                ReadOptionalGraphLink(
                    root,
                    "@odata.deltaLink",
                    connection);

            return new(
                items,
                nextLink,
                deltaLink);
        }
    }

    public async Task<JsonElement>
        GetObjectAsync(
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions,
            ComplianceMicrosoftExecutionContext execution,
            Uri uri,
            CancellationToken cancellationToken = default)
    {
        ComplianceMicrosoftRuntimeRules
            .ValidateGraphUri(
                uri,
                connection);

        var token =
            await _tokenProvider
                .GetAccessTokenAsync(
                    new ComplianceMicrosoftTokenRequest(
                        connection,
                        requiredPermissions,
                        execution),
                    cancellationToken);

        using var response =
            await SendAsync(
                uri,
                token,
                cancellationToken);

        var json =
            await ReadBoundedStringAsync(
                response.Content,
                cancellationToken);

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(
                    json);
        }
        catch (JsonException)
        {
            throw InvalidResponse();
        }

        using (document)
        {
            var root =
                document.RootElement;

            if (
                root.ValueKind !=
                    JsonValueKind.Object)
            {
                throw InvalidResponse();
            }

            /*
             * Normal Microsoft Graph entity GET responses are the root
             * object. Some generated Intune response shapes/documentation
             * expose an object under "value"; tolerate that object wrapper
             * without relaxing the expected object contract.
             */
            if (
                root.TryGetProperty(
                    "value",
                    out var wrapped) &&
                wrapped.ValueKind ==
                    JsonValueKind.Object)
            {
                return wrapped.Clone();
            }

            return root.Clone();
        }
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

            HttpResponseMessage response;

            try
            {
                response =
                    await client.SendAsync(
                        request,
                        HttpCompletionOption
                            .ResponseHeadersRead,
                        cancellationToken);
            }
            catch (OperationCanceledException)
                when (
                    !cancellationToken
                        .IsCancellationRequested)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status503ServiceUnavailable,
                    "compliance.microsoft.graph.timeout",
                    "Microsoft Graph request timed out.");
            }
            catch (HttpRequestException)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status503ServiceUnavailable,
                    "compliance.microsoft.graph.unavailable",
                    "Microsoft Graph request could not be completed.");
            }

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

            if (response.IsSuccessStatusCode)
            {
                return response;
            }

            var status =
                response.StatusCode;

            var remoteCode =
                await ReadRemoteErrorCodeAsync(
                    response.Content,
                    cancellationToken);

            response.Dispose();

            if (
                status ==
                    HttpStatusCode.TooManyRequests ||
                status ==
                    HttpStatusCode.ServiceUnavailable ||
                status ==
                    HttpStatusCode.GatewayTimeout)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status503ServiceUnavailable,
                    "compliance.microsoft.graph.unavailable",
                    "Microsoft Graph is temporarily unavailable.",
                    remoteCode);
            }

            if (
                status ==
                    HttpStatusCode.Unauthorized ||
                status ==
                    HttpStatusCode.Forbidden)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status502BadGateway,
                    "compliance.microsoft.graph.authorization_rejected",
                    "Microsoft Graph rejected the configured application authorization.",
                    remoteCode);
            }

            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.microsoft.graph.request_failed",
                "Microsoft Graph rejected the inventory request.",
                remoteCode);
        }

        throw new ComplianceMicrosoftRuntimeException(
            StatusCodes.Status503ServiceUnavailable,
            "compliance.microsoft.graph.retry_exhausted",
            "Microsoft Graph retry limit was exhausted.");
    }

    private static async Task<string?>
        ReadRemoteErrorCodeAsync(
            HttpContent content,
            CancellationToken cancellationToken)
    {
        string json;

        try
        {
            json =
                await ReadBoundedStringAsync(
                    content,
                    cancellationToken);
        }
        catch (ComplianceMicrosoftRuntimeException)
        {
            /*
             * Error metadata must never replace the primary HTTP failure.
             * Oversized or unreadable provider bodies are treated as if
             * no safe machine code was supplied.
             */
            return null;
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    json);

            var root =
                document.RootElement;

            if (
                root.ValueKind !=
                    JsonValueKind.Object ||
                !root.TryGetProperty(
                    "error",
                    out var error) ||
                error.ValueKind !=
                    JsonValueKind.Object ||
                !error.TryGetProperty(
                    "code",
                    out var codeElement) ||
                codeElement.ValueKind !=
                    JsonValueKind.String)
            {
                return null;
            }

            var code =
                codeElement.GetString()?
                    .Trim();

            if (
                string.IsNullOrWhiteSpace(
                    code) ||
                code.Length > 200 ||
                code.Any(
                    char.IsControl))
            {
                return null;
            }

            return code;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static Uri? ReadOptionalGraphLink(
        JsonElement root,
        string propertyName,
        ComplianceMicrosoftResolvedConnection connection)
    {
        if (
            !root.TryGetProperty(
                propertyName,
                out var element) ||
            element.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            element.ValueKind !=
                JsonValueKind.String ||
            !Uri.TryCreate(
                element.GetString(),
                UriKind.Absolute,
                out var uri))
        {
            throw InvalidResponse();
        }

        ComplianceMicrosoftRuntimeRules
            .ValidateGraphUri(
                uri,
                connection);

        return uri;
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
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.microsoft.graph.response_too_large",
                "Microsoft Graph response exceeded the permitted inventory metadata size.");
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
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status502BadGateway,
                    "compliance.microsoft.graph.response_too_large",
                    "Microsoft Graph response exceeded the permitted inventory metadata size.");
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
        HttpStatusCode statusCode) =>
        statusCode ==
            HttpStatusCode.TooManyRequests ||
        statusCode ==
            HttpStatusCode.ServiceUnavailable ||
        statusCode ==
            HttpStatusCode.GatewayTimeout;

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

    private static ComplianceMicrosoftRuntimeException
        InvalidResponse() =>
        new(
            StatusCodes.Status502BadGateway,
            "compliance.microsoft.graph.response_invalid",
            "Microsoft Graph returned an invalid inventory response.");
}
