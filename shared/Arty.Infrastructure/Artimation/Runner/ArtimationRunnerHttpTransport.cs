using System.Buffers;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;

namespace Arty.Infrastructure.Artimation.Runner;

/// <summary>No automatic operation retries. The lifecycle chooses which exact operations may safely repeat.</summary>
public sealed partial class ArtimationRunnerHttpTransport : IArtimationRunnerTransport, IArtimationRunnerRecoveryTransport, IDisposable
{
    private const int MaximumRequestBytes = 131072;
    private const int MaximumObservationBytes = 65536;
    private const int MaximumOutcomeEnvelopeBytes = 6 * MaximumObservationBytes + MaximumRequestBytes;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 64 };
    private static readonly Regex SafeCode = new(@"\Aartimation\.[a-z0-9._-]{1,180}\z", RegexOptions.NonBacktracking);
    private readonly ArtimationRunnerHostOptions _options;
    private readonly IArtimationRunnerAccessTokenProvider _tokens;
    private readonly HttpClient _http;
    private readonly HttpClient _outputHttp;
    private readonly TimeProvider _clock;
    private readonly Uri _base;

    public ArtimationRunnerHttpTransport(ArtimationRunnerHostOptions options, IArtimationRunnerAccessTokenProvider tokens)
        : this(options, tokens, new HttpClient(new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(10)
        }), TimeProvider.System) { }

    // Deliberate test seam. Production entrypoints use only the constructor above.
    internal ArtimationRunnerHttpTransport(ArtimationRunnerHostOptions options,
        IArtimationRunnerAccessTokenProvider tokens, HttpClient http, TimeProvider clock, HttpClient? outputHttp = null)
    {
        _options = options.Validate(); _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
        _http = http ?? throw new ArgumentNullException(nameof(http)); _clock = clock;
        _outputHttp = outputHttp ?? new HttpClient(new SocketsHttpHandler { AllowAutoRedirect=false, UseCookies=false, ConnectTimeout=TimeSpan.FromSeconds(10) });
        _outputHttp.Timeout = Timeout.InfiniteTimeSpan;
        _base = new Uri(_options.ApiBaseUri);
        _http.Timeout = Timeout.InfiniteTimeSpan;
    }

    public Task<ArtimationRunnerDescriptor> SelfAsync(CancellationToken ct = default) =>
        SendRequiredAsync<ArtimationRunnerDescriptor>(HttpMethod.Get, "api/artimation/runner/self", null, ct);

    public Task<ArtimationRunnerDescriptor> RegistryHeartbeatAsync(ArtimationRunnerDescriptor current, CancellationToken ct = default)
    {
        _options.RequireRegistration(current);
        return SendRequiredAsync<ArtimationRunnerDescriptor>(HttpMethod.Post, "api/artimation/runner/heartbeat",
            new ArtimationRunnerRegistryHeartbeatRequest(current.ConcurrencyToken, ArtimationProtocol.CurrentVersion,
                _options.ApplicationVersion, _options.BuildSha256), ct);
    }

    public async Task<ArtimationRunnerClaimControl?> ClaimAsync(Guid target, Guid requestId, CancellationToken ct = default)
    {
        if (!_options.TargetOrganizationIds.Contains(target) || requestId == Guid.Empty)
            throw new ArtimationRunnerHostException("artimation.runner.host.claim_selector_invalid");
        var result = await SendAsync<ArtimationRunnerClaimControl>(HttpMethod.Post,
            $"api/artimation/runner/targets/{target:D}/claim",
            new ArtimationRunnerClaimRequest(requestId, ArtimationProtocol.CurrentVersion, _options.ApplicationVersion, _options.BuildSha256), true, ct);
        if (result is not null && (result.RequestId != requestId || result.TargetOrganizationId != target))
            throw new ArtimationRunnerHostException("artimation.runner.host.claim_mismatch");
        return result;
    }

    public Task<ArtimationRunnerExpiryRecovery> RecoverAsync(Guid target, CancellationToken ct = default)
    {
        RequireRecoveryTarget(target);
        return SendRequiredAsync<ArtimationRunnerExpiryRecovery>(HttpMethod.Post,
            $"api/artimation/runner/targets/{target:D}/recover", RecoveryEnvelope(), ct);
    }
    public async Task<ArtimationRunnerRequestSettlement?> ReadSettlementAsync(Guid target, Guid requestId, CancellationToken ct = default)
    {
        RequireRecoveryTarget(target);
        if (requestId == Guid.Empty) throw new ArtimationRunnerHostException("artimation.runner.host.settlement_mismatch");
        return await SendAsync<ArtimationRunnerRequestSettlement>(HttpMethod.Post,
            $"api/artimation/runner/targets/{target:D}/requests/{requestId:D}/settlement", RecoveryEnvelope(), true, ct);
    }
    private object RecoveryEnvelope() => new { ProtocolVersion = ArtimationProtocol.CurrentVersion,
        _options.ApplicationVersion, _options.BuildSha256 };
    private void RequireRecoveryTarget(Guid target)
    {
        if (!_options.TargetOrganizationIds.Contains(target)) throw new ArtimationRunnerHostException("artimation.runner.host.target_denied");
    }
    public Task<ArtimationDispatchControl> StartAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) =>
        SendRequiredAsync<ArtimationDispatchControl>(HttpMethod.Post, Path(lease, "start"), Envelope(lease), ct);
    public Task<ArtimationDispatchControl> HeartbeatAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) =>
        SendRequiredAsync<ArtimationDispatchControl>(HttpMethod.Post, Path(lease, "heartbeat"), Envelope(lease), ct);
    public Task<ArtimationRunnerAdmission> AdmitNextAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) =>
        SendRequiredAsync<ArtimationRunnerAdmission>(HttpMethod.Post, Path(lease, "invocations/next"), Envelope(lease), ct);
    public Task<ArtimationRunnerJobCompletion> CompleteAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) =>
        SendRequiredAsync<ArtimationRunnerJobCompletion>(HttpMethod.Post, Path(lease, "complete"), Envelope(lease), ct);

    public Task<ArtimationRunnerObservationReceipt> ObserveAsync(ArtimationRunnerClaimControl lease,
        ArtimationNativeActionResult result, CancellationToken ct = default)
    {
        if (result.InvocationId == Guid.Empty || result.ExpectedConcurrencyToken == Guid.Empty || result.DownloadCapture is not null || result.CapturedOutputs is { Count: > 0 })
            throw new ArtimationRunnerHostException("artimation.runner.host.observation_invalid");
        var output = ArtimationInvocationRules.CanonicalObject(result.OutputsJson, MaximumObservationBytes);
        if (result.Succeeded && (result.FailureCode is not null || result.FailureMessage is not null))
            throw new ArtimationRunnerHostException("artimation.runner.host.observation_invalid");
        var code = result.Succeeded ? null : ArtimationInvocationRules.NormalizeFailureCode(result.FailureCode);
        // Do not forward native stderr/exception text. Result output fields are the only governed observation payload.
        return SendRequiredAsync<ArtimationRunnerObservationReceipt>(HttpMethod.Post,
            Path(lease, $"invocations/{result.InvocationId:D}/outcome"),
            new ArtimationRunnerInvocationOutcomeRequest(lease.LeaseToken, ArtimationProtocol.CurrentVersion,
                _options.ApplicationVersion, _options.BuildSha256, result.ExpectedConcurrencyToken,
                result.Succeeded, output, code, result.Succeeded ? null : "Native action did not succeed."), ct);
    }

    private ArtimationRunnerLeaseRequest Envelope(ArtimationRunnerClaimControl lease) =>
        new(lease.LeaseToken, ArtimationProtocol.CurrentVersion, _options.ApplicationVersion, _options.BuildSha256);
    private string Path(ArtimationRunnerClaimControl lease, string suffix)
    {
        if (lease is null || lease.JobId == Guid.Empty || lease.AttemptId == Guid.Empty || lease.LeaseToken == Guid.Empty ||
            lease.RunnerInstanceId != _options.RunnerInstanceId || !_options.TargetOrganizationIds.Contains(lease.TargetOrganizationId) ||
            lease.ProtocolVersion != ArtimationProtocol.CurrentVersion || lease.ApplicationVersion != _options.ApplicationVersion ||
            lease.BuildSha256 != _options.BuildSha256)
            throw new ArtimationRunnerHostException("artimation.runner.host.claim_mismatch");
        return $"api/artimation/runner/targets/{lease.TargetOrganizationId:D}/jobs/{lease.JobId:D}/attempts/{lease.AttemptId:D}/{suffix}";
    }
    private async Task<T> SendRequiredAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct) where T : class =>
        await SendAsync<T>(method, path, body, false, ct) ?? throw new ArtimationRunnerHostException("artimation.runner.host.response_invalid");

    private async Task<T?> SendAsync<T>(HttpMethod method, string path, object? body, bool allowNoWork, CancellationToken ct) where T : class
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(_options.RequestTimeoutSeconds));
        try
        {
            byte[]? bytes = body is null ? null : JsonSerializer.SerializeToUtf8Bytes(body, Json);
            var maximum = body is Arty.Application.Artimation.Recording.ArtimationLiveRecordingObservation ? 8388608 : body is ArtimationRunnerInvocationOutcomeRequest or ArtimationRecipeTestOutcomeRequest ? MaximumOutcomeEnvelopeBytes : MaximumRequestBytes;
            if (bytes?.Length > maximum)
                throw new ArtimationRunnerHostException("artimation.runner.host.request_limit");
            var token = await _tokens.GetAsync(deadline.Token);
            if (token is null || string.IsNullOrEmpty(token.Value) || token.Value.Length > 16384 ||
                token.Value.Any(char.IsWhiteSpace) || token.Value.Any(char.IsControl) ||
                token.ExpiresAtUtc.Kind != DateTimeKind.Utc || token.ExpiresAtUtc <= _clock.GetUtcNow().UtcDateTime.AddSeconds(5))
                throw new ArtimationRunnerHostException("artimation.runner.host.token_unavailable");
            using var request = new HttpRequestMessage(method, new Uri(_base, path));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (bytes is not null)
            {
                request.Content = new ByteArrayContent(bytes);
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            }
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if ((int)response.StatusCode is >= 300 and < 400)
                throw new ArtimationRunnerHostException("artimation.runner.host.redirect_rejected", (int)response.StatusCode);
            if (allowNoWork && response.StatusCode == HttpStatusCode.NoContent) return null;
            var content = await ReadBoundedAsync(response.Content, _options.MaximumResponseBytes, deadline.Token);
            if (!response.IsSuccessStatusCode)
            {
                string code = "artimation.runner.host.operation_denied";
                try
                {
                    using var problem = JsonDocument.Parse(content, new JsonDocumentOptions { MaxDepth = 16 });
                    if (problem.RootElement.ValueKind == JsonValueKind.Object && problem.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String &&
                        title.GetString() is string candidate && SafeCode.IsMatch(candidate)) code = candidate;
                }
                catch (JsonException) { }
                throw new ArtimationRunnerHostException(code, (int)response.StatusCode);
            }
            if (response.StatusCode != HttpStatusCode.OK) throw new ArtimationRunnerHostException("artimation.runner.host.response_invalid");
            return JsonSerializer.Deserialize<T>(content, Json) ?? throw new ArtimationRunnerHostException("artimation.runner.host.response_invalid");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable"); }
        catch (HttpRequestException)
        { throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable"); }
        catch (IOException)
        { throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable"); }
        catch (JsonException)
        { throw new ArtimationRunnerHostException("artimation.runner.host.response_invalid"); }
    }

    internal static async Task<byte[]> ReadBoundedAsync(HttpContent content, int maximum, CancellationToken ct)
    {
        if (content.Headers.ContentLength is long size && size > maximum)
            throw new ArtimationRunnerHostException("artimation.runner.host.response_limit");
        await using var input = await content.ReadAsStreamAsync(ct);
        using var output = new MemoryStream();
        var buffer = ArrayPool<byte>.Shared.Rent(8192);
        try
        {
            while (true)
            {
                var count = await input.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, maximum + 1 - (int)output.Length)), ct);
                if (count == 0) return output.ToArray();
                await output.WriteAsync(buffer.AsMemory(0, count), ct);
                if (output.Length > maximum) throw new ArtimationRunnerHostException("artimation.runner.host.response_limit");
            }
        }
        finally { ArrayPool<byte>.Shared.Return(buffer, clearArray: true); }
    }
    public void Dispose() { _http.Dispose(); _outputHttp.Dispose(); }
}