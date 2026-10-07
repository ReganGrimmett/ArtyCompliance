using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerDownloadCaptureTests
{
    private const string Host = "download.example.test";
    private const string Inputs = """{"selector":"#export","fileName":"users.csv","contentType":"text/csv","maxBytes":4096}""";

    [Fact]
    public async Task Real_browser_link_capture_keeps_declared_file_and_target_bound_bytes()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.Page.Context.AddCookiesAsync([new()
        {
            Name = "session", Value = "test-only-cookie", Domain = Host, Path = "/", Secure = true, HttpOnly = true
        }]);
        var result = await fixture.Session.ExecuteAsync(fixture.Request);
        Assert.True(result.Succeeded);
        var capture = Assert.IsType<WebRunnerDownloadCapture>(result.DownloadCapture);
        Assert.Equal("users.csv", capture.File.FileName); // server suggested filename is ignored
        Assert.Equal("text/csv", capture.File.ContentType);
        Assert.Equal("name,value\nZoë,1\n", Encoding.UTF8.GetString(capture.File.Content));
        var payload = ArtimationEvidenceRules.FromWebRunnerDownload(capture, fixture.Request);
        Assert.Equal(capture.File.Sha256Hex, payload.Descriptor.Sha256Hex);
        var stagedCapture = Assert.Single(result.CapturedOutputs!);
        Assert.Equal("file", stagedCapture.OutputKey);
        Assert.Equal(capture.File.Content, stagedCapture.Content);
        Assert.Equal(capture.File.Sha256Hex, stagedCapture.Sha256Hex);
        Assert.Contains(fixture.Request.TargetOrganizationId.ToString(), payload.Descriptor.SourceMetadataJson);
        Assert.Equal("session=test-only-cookie", Assert.Single(fixture.Transport.Cookies));
        Assert.DoesNotContain("test-only-cookie", result.OutputsJson);
        Assert.DoesNotContain("server-name.exe", result.OutputsJson);
        using var metadata = JsonDocument.Parse(result.OutputsJson);
        Assert.Equal(capture.File.Content.Length, metadata.RootElement.GetProperty("file").GetProperty("bytes").GetInt32());
    }

    [Theory]
    [InlineData("size")]
    [InlineData("chunked-size")]
    [InlineData("mime")]
    [InlineData("empty")]
    [InlineData("encoding")]
    [InlineData("status")]
    [InlineData("redirect-host")]
    [InlineData("redirect-http")]
    [InlineData("redirect-loop")]
    [InlineData("redirect-credentials")]
    [InlineData("redirect-port")]
    [InlineData("blob")]
    [InlineData("data")]
    [InlineData("file")]
    [InlineData("not-link")]
    [InlineData("dns-unavailable")]
    public async Task Invalid_response_or_network_boundary_returns_no_capture(string scenario)
    {
        await using var fixture = await Fixture.CreateAsync(scenario);
        var result = await fixture.Session.ExecuteAsync(fixture.Request);
        Assert.False(result.Succeeded);
        Assert.Null(result.DownloadCapture);
        Assert.Equal("{}", result.OutputsJson);
        Assert.DoesNotContain("secret-in-response", result.FailureMessage ?? "");
        Assert.DoesNotContain("test-only-cookie", result.FailureMessage ?? "");
        if (scenario is "dns-unavailable" or "blob" or "data" or "file" or "not-link")
            Assert.Empty(fixture.Transport.Urls);
    }

    [Theory]
    [InlineData("dns-private", 1)]
    [InlineData("dns-mixed", 1)]
    [InlineData("dns-rebinding", 2)]
    public async Task Unrestricted_runner_does_not_filter_download_destination_addresses(string scenario, int requests)
    {
        await using var fixture = await Fixture.CreateAsync(scenario);
        var result = await fixture.Session.ExecuteAsync(fixture.Request);
        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.NotNull(result.DownloadCapture);
        Assert.Equal(requests, fixture.Transport.Urls.Count);
    }

    [Fact]
    public async Task Allowed_redirect_reselects_cookie_scope_and_rechecks_dns()
    {
        await using var fixture = await Fixture.CreateAsync("redirect-allowed");
        await fixture.Page.Context.AddCookiesAsync([new()
        {
            Name = "session", Value = "test-only-cookie", Domain = Host, Path = "/", Secure = true
        }]);
        var result = await fixture.Session.ExecuteAsync(fixture.Request);
        Assert.True(result.Succeeded);
        Assert.Equal(2, fixture.Transport.Urls.Count);
        Assert.Equal("session=test-only-cookie", fixture.Transport.Cookies[0]);
        Assert.Equal("", fixture.Transport.Cookies[1]);
        Assert.Equal(2, fixture.Dns.Calls);
    }

    [Fact]
    public async Task Missing_or_replayed_admission_never_starts_another_transfer()
    {
        await using var fixture = await Fixture.CreateAsync();
        var missing = await fixture.Session.ExecuteAsync(fixture.Request with { WebDownload = null });
        Assert.False(missing.Succeeded);
        Assert.Empty(fixture.Transport.Urls);
        Assert.True((await fixture.Session.ExecuteAsync(fixture.Request)).Succeeded);
        var replay = await fixture.Session.ExecuteAsync(fixture.Request);
        Assert.Equal(ArtimationNativeActionFailureCodes.SessionMismatch, replay.FailureCode);
        Assert.Null(replay.DownloadCapture);
        Assert.Single(fixture.Transport.Urls);
    }

    [Fact]
    public async Task Valid_second_target_envelope_cannot_reuse_browser_or_first_target_file()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.Session.ExecuteAsync(fixture.Request);
        Assert.True(first.Succeeded);
        var original = fixture.Request;
        var second = original with { InvocationId = Guid.NewGuid(), InvocationConcurrencyToken = Guid.NewGuid(),
            TargetOrganizationId = Guid.NewGuid(), ExecutionId = Guid.NewGuid(), AttemptId = Guid.NewGuid() };
        var binding = original.WebDownload! with
        {
            InvocationId = second.InvocationId, InvocationConcurrencyToken = second.InvocationConcurrencyToken,
            TargetOrganizationId = second.TargetOrganizationId, ExecutionId = second.ExecutionId, AttemptId = second.AttemptId,
            ArtifactDefinitionId = Guid.NewGuid(), ArtifactDefinitionVersionId = Guid.NewGuid(),
            ConnectionId = Guid.NewGuid(), ConnectionVersionId = Guid.NewGuid()
        };
        binding = binding with { BindingFingerprint = WebRunnerDownloadRules.ComputeBindingFingerprint(binding) };
        second = second with { WebDownload = binding };
        WebRunnerDownloadRules.ValidateBinding(binding, second);
        var rejected = await fixture.Session.ExecuteAsync(second);
        Assert.Equal(ArtimationNativeActionFailureCodes.SessionMismatch, rejected.FailureCode);
        Assert.Null(rejected.DownloadCapture);
        Assert.Single(fixture.Transport.Urls);
        Assert.Throws<ArtimationEvidenceValidationException>(() =>
            ArtimationEvidenceRules.FromWebRunnerDownload(first.DownloadCapture!, second));
    }
    [Fact]
    public async Task Cancellation_disposes_session_and_leaves_no_capture()
    {
        await using var fixture = await Fixture.CreateAsync("wait");
        using var cancellation = new CancellationTokenSource();
        var pending = fixture.Session.ExecuteAsync(fixture.Request, cancellation.Token);
        await fixture.Transport.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => fixture.Session.ExecuteAsync(fixture.Request));
    }

    [Fact]
    public async Task Deadline_failure_disposes_session_and_leaves_no_capture()
    {
        await using var fixture = await Fixture.CreateAsync("wait", timeout: 1);
        var result = await fixture.Session.ExecuteAsync(fixture.Request);
        Assert.Equal(ArtimationNativeActionFailureCodes.DeadlineExceeded, result.FailureCode);
        Assert.Null(result.DownloadCapture);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => fixture.Session.ExecuteAsync(fixture.Request));
    }

    [Theory]
    [InlineData("hash")]
    [InlineData("bytes")]
    [InlineData("name")]
    [InlineData("mime")]
    [InlineData("target")]
    [InlineData("before-admission")]
    [InlineData("after-deadline")]
    public async Task Evidence_adapter_rejects_changed_or_late_capture(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var result = await fixture.Session.ExecuteAsync(fixture.Request);
        Assert.True(result.Succeeded);
        var original = result.DownloadCapture!;
        var changed = mutation switch
        {
            "hash" => original with { File = original.File with { Sha256Hex = new('a', 64) } },
            "bytes" => original with { File = original.File with { Content = [1, 2, 3] } },
            "name" => original with { File = original.File with { FileName = "other.csv" } },
            "mime" => original with { File = original.File with { ContentType = "application/json" } },
            "target" => original with { Binding = original.Binding with { TargetOrganizationId = Guid.NewGuid() } },
            "before-admission" => original with { ObservedAtUtc = original.Binding.AdmittedAtUtc.AddSeconds(-1) },
            "after-deadline" => original with { ObservedAtUtc = original.Binding.NotAfterUtc.AddSeconds(1) },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<ArtimationEvidenceValidationException>(() =>
            ArtimationEvidenceRules.FromWebRunnerDownload(changed, fixture.Request));
        var payload = ArtimationEvidenceRules.FromWebRunnerDownload(original, fixture.Request);
        original.File.Content[0] ^= 1;
        Assert.Equal(payload.Descriptor.Sha256Hex,
            Convert.ToHexString(SHA256.HashData(payload.Content)).ToLowerInvariant());
    }

    [Theory]
    [InlineData(0, 8, false)]
    [InlineData(8, 8, true)]
    [InlineData(9, 8, false)]
    [InlineData(65536, 8, false)]
    public async Task Stream_reader_enforces_bound_even_without_content_length(int length, int limit, bool valid)
    {
        using var stream = new MemoryStream(new byte[length]);
        if (valid)
            Assert.Equal(length, (await PlaywrightDownloadCapture.ReadBoundedAsync(stream, limit, default)).Length);
        else
            await Assert.ThrowsAsync<ArtimationValidationException>(() =>
                PlaywrightDownloadCapture.ReadBoundedAsync(stream, limit, default));
        Assert.True(stream.Position <= limit + 1);
    }

    [Fact]
    public async Task Authoring_download_captures_private_bytes_with_snapshot_provenance_and_cannot_be_production_evidence()
    {
        await using var fixture=await Fixture.CreateAsync();var request=AuthoringDownload(fixture.Request);
        var result=await fixture.Session.ExecuteAsync(request);Assert.True(result.Succeeded,result.FailureMessage);
        var capture=Assert.IsType<WebRunnerDownloadCapture>(result.DownloadCapture);
        Assert.Throws<ArtimationEvidenceValidationException>(()=>ArtimationEvidenceRules.FromWebRunnerDownload(capture,request));
        var payload=ArtimationEvidenceRules.FromAuthoringTestWebRunnerDownload(capture,request);
        Assert.Contains("RecipeAuthoringTestDownload",payload.Descriptor.SourceMetadataJson);
        Assert.Contains(request.AuthoringTest!.SnapshotId.ToString(),payload.Descriptor.SourceMetadataJson);
        Assert.Equal(capture.File.Content,payload.Content);Assert.Equal(Guid.Empty,capture.Binding.ArtifactDefinitionVersionId);
    }
    [Fact]
    public async Task Authoring_download_rejects_fabricated_production_Artifact_identity_before_network_access()
    {
        await using var fixture=await Fixture.CreateAsync();var request=AuthoringDownload(fixture.Request);
        var binding=request.WebDownload! with{ArtifactDefinitionVersionId=Guid.NewGuid()};
        request=request with{WebDownload=binding with{BindingFingerprint=WebRunnerDownloadRules.ComputeBindingFingerprint(binding)}};
        var result=await fixture.Session.ExecuteAsync(request);Assert.False(result.Succeeded);Assert.Null(result.DownloadCapture);Assert.Empty(fixture.Transport.Urls);
    }
    private static ArtimationNativeActionRequest AuthoringDownload(ArtimationNativeActionRequest original)
    {
        var request=ArtimationNativePurposeTests.Authoring(original);var source=original.WebDownload!;
        var test=request.AuthoringTest! with{ConnectionId=source.ConnectionId,ConnectionVersionId=source.ConnectionVersionId,ConnectionFingerprint=source.ConnectionFingerprint};
        var binding=source with{ActorOrganizationId=request.TargetOrganizationId,AssessmentId=null,ArtimationVersionId=Guid.Empty,
            ArtifactDefinitionId=Guid.Empty,ArtifactDefinitionVersionId=Guid.Empty,AuthoringTest=test};
        binding=binding with{BindingFingerprint=WebRunnerDownloadRules.ComputeBindingFingerprint(binding)};
        return request with{AuthoringTest=test,WebDownload=binding};
    }
    private sealed class Fixture : IAsyncDisposable
    {
        public required IPlaywright Playwright { get; init; }
        public required IBrowser Browser { get; init; }
        public required IPage Page { get; init; }
        public required PlaywrightWorkflowSession Session { get; init; }
        public required ArtimationNativeActionRequest Request { get; init; }
        public required Transport Transport { get; init; }
        public required Dns Dns { get; init; }

        public static async Task<Fixture> CreateAsync(string scenario = "valid", int timeout = 30)
        {
            var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
            var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
            var context = await browser.NewContextAsync(new() { AcceptDownloads = false,
                ServiceWorkers = ServiceWorkerPolicy.Block });
            var page = await context.NewPageAsync();
            var href = scenario switch
            {
                "blob" => "blob:https://download.example.test/test",
                "data" => "data:text/csv,secret-in-response",
                "file" => "file:///C:/secret-in-response.csv",
                _ => "/export"
            };
            var html = scenario == "not-link" ? "<button id='export'>Export</button>" :
                "<a id='export' href='" + href + "'>Export</a>";
            await page.RouteAsync("**/*", route => route.FulfillAsync(new()
            {
                Status = 200, ContentType = "text/html", Body = html
            }));
            await page.GotoAsync("https://" + Host + "/");
            var request = new ArtimationNativeActionRequest(Guid.NewGuid(), Guid.NewGuid(),
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "browser.download", 1,
                Inputs, timeout, DateTime.UtcNow.AddMinutes(1), [Host], [], []);
            var declaration = WebRunnerDownloadRules.ParseInputs(Inputs);
            var binding = new WebRunnerDownloadExecutionBinding("web.download", DateTime.UtcNow,
                request.NotAfterUtc, timeout, request.InvocationId, request.InvocationConcurrencyToken,
                request.ExecutionId, request.AttemptId, request.RunnerInstanceId,
                request.ActorOrganizationId, request.TargetOrganizationId, request.AssessmentId,
                request.ArtimationDefinitionId, request.ArtimationVersionId, Guid.NewGuid(), Guid.NewGuid(),
                Guid.NewGuid(), Guid.NewGuid(), new('a', 64), new('b', 64),
                ArtimationFingerprint.ComputeObject(JsonSerializer.Deserialize<JsonElement>(Inputs)),
                declaration, request.AllowedHosts, "");
            binding = binding with { BindingFingerprint = WebRunnerDownloadRules.ComputeBindingFingerprint(binding) };
            request = request with { WebDownload = binding };
            var transport = new Transport(scenario);
            var dns = new Dns(scenario);
            return new()
            {
                Playwright = playwright, Browser = browser, Page = page,
                Session = new PlaywrightWorkflowSession(page, new WebRunnerNetworkPolicy(dns), () => transport),
                Request = request, Transport = transport, Dns = dns
            };
        }

        public async ValueTask DisposeAsync()
        {
            await Session.DisposeAsync();
            await Browser.DisposeAsync();
            Playwright.Dispose();
        }
    }

    private sealed class Dns(string scenario) : IWebRunnerDnsResolver
    {
        public int Calls { get; private set; }
        public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (scenario == "dns-unavailable") throw new System.Net.Sockets.SocketException();
            IPAddress[] addresses = scenario switch
            {
                "dns-private" => [IPAddress.Loopback],
                "dns-mixed" => [IPAddress.Parse("8.8.8.8"), IPAddress.Parse("10.0.0.1")],
                "dns-rebinding" when Calls > 1 => [IPAddress.Parse("10.0.0.1")],
                _ => [IPAddress.Parse("8.8.8.8")]
            };
            return Task.FromResult(addresses);
        }
    }

    private sealed class Transport(string scenario) : HttpMessageHandler
    {
        public List<string> Urls { get; } = [];
        public List<string> Cookies { get; } = [];
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Urls.Add(request.RequestUri!.AbsoluteUri);
            Cookies.Add(request.Headers.TryGetValues("Cookie", out var cookies) ? string.Join("; ", cookies) : "");
            Started.TrySetResult();
            if (scenario == "wait") await Task.Delay(Timeout.Infinite, cancellationToken);
            if (scenario.StartsWith("redirect-", StringComparison.Ordinal) ||
                scenario == "dns-rebinding" && Urls.Count == 1)
            {
                if (scenario == "redirect-allowed" && Urls.Count > 1) return Success();
                return new(HttpStatusCode.Redirect)
                {
                    Headers = { Location = new Uri(scenario switch
                    {
                        "redirect-host" => "https://denied.example.test/export?secret-in-response",
                        "redirect-http" => "http://" + Host + "/export",
                        "redirect-credentials" => "https://user:secret-in-response@" + Host + "/export",
                        "redirect-port" => "https://" + Host + ":444/export",
                        "redirect-allowed" => "https://other.example.test/export",
                        _ => "https://" + Host + "/export"
                    }) }
                };
            }
            return Success();
        }
        private HttpResponseMessage Success()
        {
            var bytes = Encoding.UTF8.GetBytes(scenario switch
            {
                "size" or "chunked-size" => new string('x', 4097),
                "empty" => "",
                _ => "name,value\nZoë,1\n"
            });
            HttpContent content = scenario == "chunked-size" ? new UnboundedContent(bytes) : new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue(scenario == "mime" ? "application/json" : "text/csv");
            if (scenario == "encoding") content.Headers.ContentEncoding.Add("gzip");
            content.Headers.ContentDisposition = new("attachment") { FileName = "server-name.exe" };
            return new(scenario == "status" ? HttpStatusCode.Forbidden : HttpStatusCode.OK) { Content = content };
        }
    }

    private sealed class UnboundedContent(byte[] bytes) : HttpContent
    {
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(bytes).AsTask();
        protected override Task<Stream> CreateContentReadStreamAsync() => Task.FromResult<Stream>(new MemoryStream(bytes));
    }
}
