using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class ComplianceDefenderApiClient
{
    public const string HttpClientName =
        "ComplianceDefenderApi";

    private const int MaximumResponseBytes =
        8 * 1024 * 1024;

    private const int MaximumAttempts =
        3;

    private readonly IHttpClientFactory
        _httpClientFactory;

    private readonly IComplianceDefenderAccessTokenProvider
        _tokenProvider;

    public ComplianceDefenderApiClient(
        IHttpClientFactory httpClientFactory,
        IComplianceDefenderAccessTokenProvider tokenProvider)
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

    public async Task<ComplianceDefenderApiPage>
        GetPageAsync(
            ComplianceDefenderResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions,
            ComplianceMicrosoftExecutionContext execution,
            Uri uri,
            CancellationToken cancellationToken = default)
    {
        ComplianceDefenderRuntimeRules
            .ValidateApiUri(
                uri,
                connection);

        var token =
            await _tokenProvider
                .GetAccessTokenAsync(
                    new ComplianceDefenderTokenRequest(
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
                ReadOptionalNextLink(
                    root,
                    connection);

            return new(
                items,
                nextLink);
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
                    "compliance.defender.api.timeout",
                    "Microsoft Defender request timed out.");
            }
            catch (HttpRequestException)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status503ServiceUnavailable,
                    "compliance.defender.api.unavailable",
                    "Microsoft Defender request could not be completed.");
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
                    "compliance.defender.api.unavailable",
                    "Microsoft Defender is temporarily unavailable.");
            }

            if (
                status ==
                    HttpStatusCode.Unauthorized ||
                status ==
                    HttpStatusCode.Forbidden)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status502BadGateway,
                    "compliance.defender.api.authorization_rejected",
                    "Microsoft Defender rejected the configured application authorization.");
            }

            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.defender.api.request_failed",
                "Microsoft Defender rejected the inventory request.");
        }

        throw new ComplianceMicrosoftRuntimeException(
            StatusCodes.Status503ServiceUnavailable,
            "compliance.defender.api.retry_exhausted",
            "Microsoft Defender retry limit was exhausted.");
    }

    private static Uri? ReadOptionalNextLink(
        JsonElement root,
        ComplianceDefenderResolvedConnection connection)
    {
        if (
            !root.TryGetProperty(
                "@odata.nextLink",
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

        ComplianceDefenderRuntimeRules
            .ValidateApiUri(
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
                "compliance.defender.api.response_too_large",
                "Microsoft Defender response exceeded the permitted inventory metadata size.");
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
                    "compliance.defender.api.response_too_large",
                    "Microsoft Defender response exceeded the permitted inventory metadata size.");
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
                    500 *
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
                TimeSpan.FromSeconds(
                    30))
        {
            delay =
                TimeSpan.FromSeconds(
                    30);
        }

        return delay;
    }

    private static ComplianceMicrosoftRuntimeException
        InvalidResponse() =>
        new(
            StatusCodes.Status502BadGateway,
            "compliance.defender.api.response_invalid",
            "Microsoft Defender returned an invalid inventory response.");
}