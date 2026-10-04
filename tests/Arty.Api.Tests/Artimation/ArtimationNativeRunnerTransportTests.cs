using System.Net;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

/// <summary>Local BCL wire tests only. Synthetic handler/token never establishes genuine enrolled workload authority.</summary>
public sealed class ArtimationNativeRunnerTransportTests
{
    public static IEnumerable<object[]> UnsafeConfigurations()
    {
        yield return new object[] { "http" }; yield return new object[] { "credentials" };
        yield return new object[] { "query" }; yield return new object[] { "fragment" }; yield return new object[] { "path" };
        yield return new object[] { "runner" }; yield return new object[] { "type" }; yield return new object[] { "hash" };
        yield return new object[] { "duplicate_target" }; yield return new object[] { "empty_target" };
        yield return new object[] { "windows_machine" }; yield return new object[] { "web_machine" };
        yield return new object[] { "request_timeout" }; yield return new object[] { "response_limit" }; yield return new object[] { "batch_limit" };
    }
    [Theory, MemberData(nameof(UnsafeConfigurations))]
    public void Configuration_cannot_choose_unsafe_transport_or_unbounded_local_work(string change)
    {
        var options = Options();
        options = change switch
        {
            "http" => options with { ApiBaseUri = "http://api.example.test/" },
            "credentials" => options with { ApiBaseUri = "https://user:password@api.example.test/" },
            "query" => options with { ApiBaseUri = "https://api.example.test/?token=unsafe" },
            "fragment" => options with { ApiBaseUri = "https://api.example.test/#unsafe" },
            "path" => options with { ApiBaseUri = "https://api.example.test/other/" },
            "runner" => options with { RunnerInstanceId = Guid.Empty },
            "type" => options with { RunnerType = "Shell" },
            "hash" => options with { BuildSha256 = "unverified" },
            "duplicate_target" => options with { TargetOrganizationIds = [options.TargetOrganizationIds[0], options.TargetOrganizationIds[0]] },
            "empty_target" => options with { TargetOrganizationIds = [Guid.Empty] },
            "windows_machine" => options with { RunnerType = ArtimationRunnerTypes.Windows },
            "web_machine" => options with { TargetMachineId = Guid.NewGuid() },
            "request_timeout" => options with { RequestTimeoutSeconds = 16 },
            "response_limit" => options with { MaximumResponseBytes = int.MaxValue },
            "batch_limit" => options with { MaximumActionsPerBatch = 9 },
            _ => throw new InvalidOperationException()
        };
        var error = Assert.Throws<ArtimationRunnerHostException>(() => options.Validate());
        Assert.Equal("artimation.runner.host.configuration_invalid", error.Code);
    }

    [Theory]
    [InlineData("actorOrganizationId")]
    [InlineData("targetOrganizationId")]
    [InlineData("runnerInstanceId")]
    [InlineData("leaseToken")]
    [InlineData("sourceConnectionId")]
    [InlineData("credentialReference")]
    [InlineData("success")]
    [InlineData("retryable")]
    public void Claim_body_refuses_unknown_authority_secret_and_outcome_fields(string name)
    {
        var json = "{\"requestId\":\"" + Guid.NewGuid() + "\",\"protocolVersion\":1," +
            "\"applicationVersion\":\"1.0.0\",\"buildSha256\":\"" + new string('a', 64) + "\",\"" + name + "\":\"unsafe\"}";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationRunnerClaimRequest>(json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    [Fact]
    public async Task Claim_sends_exact_selector_and_build_and_accepts_only_its_original_response()
    {
        var options = Options(); var target = options.TargetOrganizationIds[0]; var selector = Guid.NewGuid();
        var response = Claim(options, selector);
        using var handler = new Handler(async request =>
        {
            Assert.Equal("https://api.example.test/api/artimation/runner/targets/" + target.ToString("D") + "/claim", request.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.Equal("synthetic-test-token", request.Headers.Authorization.Parameter);
            using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.Equal(new[] { "applicationVersion", "buildSha256", "protocolVersion", "requestId" },
                payload.RootElement.EnumerateObject().Select(value => value.Name).Order(StringComparer.Ordinal).ToArray());
            Assert.Equal(selector, payload.RootElement.GetProperty("requestId").GetGuid());
            return JsonResponse(response);
        });
        using var transport = Transport(options, handler);
        var actual = await transport.ClaimAsync(target, selector);
        Assert.Equal(response, actual);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task NoWork_is_only204_and_is_an_ephemeral_observation()
    {
        var options = Options(); using var handler = new Handler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)));
        using var transport = Transport(options, handler);
        Assert.Null(await transport.ClaimAsync(options.TargetOrganizationIds[0], Guid.NewGuid()));
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData("request")]
    [InlineData("target")]
    public async Task Claim_response_cannot_redirect_the_stable_selector(string pin)
    {
        var options = Options(); var selector = Guid.NewGuid(); var response = Claim(options, selector);
        response = pin == "request" ? response with { RequestId = Guid.NewGuid() } : response with { TargetOrganizationId = Guid.NewGuid() };
        using var handler = new Handler(_ => Task.FromResult(JsonResponse(response)));
        using var transport = Transport(options, handler);
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => transport.ClaimAsync(options.TargetOrganizationIds[0], selector));
        Assert.Equal("artimation.runner.host.claim_mismatch", error.Code);
    }

    [Fact]
    public async Task Redirect_response_never_forwards_the_bearer_to_another_origin()
    {
        var options = Options(); using var handler = new Handler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Redirect)
        { Headers = { Location = new Uri("https://untrusted.example.test/") } }));
        using var transport = Transport(options, handler);
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => transport.SelfAsync());
        Assert.Equal("artimation.runner.host.redirect_rejected", error.Code);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Response_body_is_bounded_for_known_and_chunked_lengths(bool unknownLength)
    {
        var options = Options() with { MaximumResponseBytes = 65536 };
        var stream = new CountingStream(new byte[65538]);
        using var handler = new Handler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        { Content = unknownLength ? new StreamContent(stream) : new ByteArrayContent(new byte[65538]) }));
        using var transport = Transport(options, handler);
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => transport.SelfAsync());
        Assert.Equal("artimation.runner.host.response_limit", error.Code);
        if (unknownLength) Assert.InRange(stream.BytesRead, 0, 65537);
    }

    [Fact]
    public async Task Denial_diagnostics_discard_body_details_and_unsafe_title()
    {
        var options = Options(); using var handler = new Handler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden)
        { Content = new StringContent("{\"title\":\"Bearer private-token\",\"detail\":\"password=private\"}", Encoding.UTF8, "application/problem+json") }));
        using var transport = Transport(options, handler);
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => transport.SelfAsync());
        Assert.Equal("artimation.runner.host.operation_denied", error.Code);
        Assert.Equal(403, error.StatusCode);
        Assert.DoesNotContain("private", error.ToString());
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("whitespace")]
    public async Task Invalid_token_never_reaches_the_HTTP_handler(string change)
    {
        var options = Options(); using var handler = new Handler(_ => Task.FromResult(JsonResponse(new { })));
        var token = change == "expired" ? new ArtimationRunnerAccessToken("synthetic-test-token", DateTime.UtcNow.AddSeconds(-1))
            : new ArtimationRunnerAccessToken("Bearer injected", DateTime.UtcNow.AddMinutes(10));
        using var transport = Transport(options, handler, new Tokens(token));
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => transport.SelfAsync());
        Assert.Equal("artimation.runner.host.token_unavailable", error.Code);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task Production_unavailable_provider_has_no_synthetic_or_environment_fallback()
    {
        var options = Options(); using var handler = new Handler(_ => Task.FromResult(JsonResponse(new { })));
        using var transport = Transport(options, handler, ArtimationRunnerAccessTokenProviderUnavailable.Instance);
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => transport.SelfAsync());
        Assert.Equal("artimation.runner.host.app_only_provider_unavailable", error.Code);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task Outcome_body_keeps_original_lease_and_token_and_never_transmits_native_error_text()
    {
        var options = Options(); var claim = Claim(options, Guid.NewGuid()); var invocation = Guid.NewGuid(); var token = Guid.NewGuid();
        using var handler = new Handler(async request =>
        {
            using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.Equal(claim.LeaseToken, payload.RootElement.GetProperty("leaseToken").GetGuid());
            Assert.Equal(token, payload.RootElement.GetProperty("expectedConcurrencyToken").GetGuid());
            Assert.Equal("Native action did not succeed.", payload.RootElement.GetProperty("failureMessage").GetString());
            Assert.DoesNotContain("private", payload.RootElement.GetRawText());
            return JsonResponse(new ArtimationRunnerObservationReceipt(null!, null!));
        });
        using var transport = Transport(options, handler);
        await transport.ObserveAsync(claim, new ArtimationNativeActionResult(invocation, token, false, "{}",
            "artimation.native.failed", "password=private"));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Maximum_governed_scalar_output_survives_JSON_string_envelope_expansion()
    {
        var options = Options(); var claim = Claim(options, Guid.NewGuid());
        var output = "{\"result\":[" + string.Join(',', Enumerable.Repeat("\"a\"", 16380)) + "]}";
        var canonical = ArtimationInvocationRules.CanonicalObject(output, 65536);
        Assert.InRange(Encoding.UTF8.GetByteCount(canonical), 65000, 65536);
        using var handler = new Handler(async request =>
        {
            var bytes = await request.Content!.ReadAsByteArrayAsync();
            Assert.InRange(bytes.Length, 131073, 6 * 65536 + 131072);
            using var payload = JsonDocument.Parse(bytes);
            Assert.Equal(canonical, payload.RootElement.GetProperty("outputsJson").GetString());
            Assert.Equal(claim.LeaseToken, payload.RootElement.GetProperty("leaseToken").GetGuid());
            return JsonResponse(new ArtimationRunnerObservationReceipt(null!, null!));
        });
        using var transport = Transport(options, handler);
        await transport.ObserveAsync(claim, new ArtimationNativeActionResult(Guid.NewGuid(), Guid.NewGuid(), true, output, null, null));
        Assert.Equal(1, handler.Calls);
    }
    internal static ArtimationRunnerHostOptions Options() => new("https://api.example.test/", Guid.NewGuid(),
        ArtimationRunnerTypes.Web, "1.0.0", new string('a', 64), [Guid.NewGuid()]);
    internal static ArtimationRunnerClaimControl Claim(ArtimationRunnerHostOptions options, Guid selector) => new(selector,
        options.TargetOrganizationIds[0], Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), options.RunnerInstanceId, 1,
        "Dispatching", "Dispatching", Guid.NewGuid(), DateTime.UtcNow.AddSeconds(90), 1, options.ApplicationVersion, options.BuildSha256, 120, false);
    private static ArtimationRunnerHttpTransport Transport(ArtimationRunnerHostOptions options, Handler handler,
        IArtimationRunnerAccessTokenProvider? tokens = null) => new(options,
            tokens ?? new Tokens(new("synthetic-test-token", DateTime.UtcNow.AddMinutes(10))), new HttpClient(handler), TimeProvider.System);
    private static HttpResponseMessage JsonResponse(object value) => new(HttpStatusCode.OK)
        { Content = new StringContent(JsonSerializer.Serialize(value, new JsonSerializerOptions(JsonSerializerDefaults.Web)), Encoding.UTF8, "application/json") };
    private sealed class Tokens(ArtimationRunnerAccessToken token) : IArtimationRunnerAccessTokenProvider
    { public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(token); }
    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> read) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        { Calls++; return read(request); }
    }
    private sealed class CountingStream(byte[] bytes) : Stream
    {
        private readonly MemoryStream _stream = new(bytes);
        public int BytesRead;
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException(); public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) { var read = _stream.Read(buffer, offset, count); BytesRead += read; return read; }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        { var read = await _stream.ReadAsync(buffer, cancellationToken); BytesRead += read; return read; }
        public override void Flush() => throw new NotSupportedException(); public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException(); public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) _stream.Dispose(); base.Dispose(disposing); }
    }
}