using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

// Synthetic authenticated API wire responses exercise the native capability boundary.
// Genuine tenant/receipt/storage authority is established separately by PostgreSQL acceptance.
public sealed class ArtimationNativeOutputCapabilityTests
{
    [Theory]
    [InlineData("Authorization")]
    [InlineData("Cookie")]
    [InlineData("Host")]
    [InlineData("Content-Length")]
    [InlineData("Transfer-Encoding")]
    [InlineData("Connection")]
    [InlineData("http")]
    [InlineData("userinfo")]
    [InlineData("fragment")]
    [InlineData("expired")]
    [InlineData("extended")]
    [InlineData("null-header")]
    [InlineData("control-header")]
    [InlineData("default-auth")]
    [InlineData("redirect")]
    [InlineData("no-etag")]
    [InlineData("state-hash")]
    [InlineData("recorded-hash")]
    public async Task Unsafe_capabilities_or_integrity_fail_before_outcome_acknowledgment(string change)
    {
        using var f = new Fixture(change);
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => f.RunAsync());
        Assert.Equal("artimation.runner.host.output_receipt_invalid", error.Code);
        Assert.Equal(change is "redirect" or "no-etag" ? 1 : 0, f.Storage.Calls);
        Assert.Equal(0, f.Api.RecordCalls); Assert.Equal(0, f.Api.CompleteCalls);
        Assert.Equal(new byte[] { 1, 2, 3 }, f.Bytes); // caller-owned capture is preserved
    }

    [Theory]
    [InlineData(1)][InlineData(2)][InlineData(3)]
    public async Task Scoped_part_put_has_actual_bytes_without_API_identity_and_returns_only_receipt_metadata(int version)
    {
        using var f = new Fixture("none", version);
        var result = await f.RunAsync();
        Assert.Equal(1, f.Storage.Calls); Assert.Equal(1, f.Api.RecordCalls); Assert.Equal(1, f.Api.CompleteCalls);
        Assert.Null(result.CapturedOutputs); Assert.Null(result.DownloadCapture);
        Assert.Contains(f.Api.StageId.ToString(), result.OutputsJson);
        Assert.Contains("server-screenshot.png", result.OutputsJson);
        Assert.DoesNotContain("caller-name.exe", result.OutputsJson);
        Assert.Equal(new byte[] { 1, 2, 3 }, f.Bytes);
    }

    [Theory]
    [InlineData("rebound-stage")]
    [InlineData("rebound-descriptor")]
    public async Task Part_acknowledgment_cannot_change_the_original_stage_or_output_policy(string change)
    {
        using var f = new Fixture(change);
        var denied = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => f.RunAsync());
        Assert.Equal("artimation.runner.host.output_receipt_invalid", denied.Code);
        Assert.Equal(1, f.Storage.Calls); Assert.Equal(1, f.Api.RecordCalls); Assert.Equal(0, f.Api.CompleteCalls);
    }
    [Fact]
    public async Task Test_capture_uploads_actual_bytes_and_returns_only_private_test_receipt()
    {
        using var f=new Fixture("none",test:true);
        var result=await f.RunAsync();
        Assert.Equal(1,f.Storage.Calls);Assert.Equal(1,f.Api.CompleteCalls);Assert.Null(result.CapturedOutputs);
        using var json=JsonDocument.Parse(result.OutputsJson);
        var file=json.RootElement.GetProperty("file");
        var capture=ArtimationRecipeTestCaptureRules.Require(file,f.Request.AuthoringTest!,f.Request.InvocationId);
        Assert.Equal(f.Api.StageId,capture.TestOutputId);Assert.NotNull(capture.TestOutputReceipt);
        Assert.Equal("server-screenshot.png",file.GetProperty("fileName").GetString());
        Assert.True(ArtimationRecipeTestCaptureRules.Matches(file,"screenshot",f.Request.AuthoringTest!));
        Assert.False(file.TryGetProperty("stageId",out _));Assert.False(file.TryGetProperty("receiptFingerprint",out _));
        Assert.Equal(new byte[]{1,2,3},f.Bytes);
    }
    [Theory]
    [InlineData("Authorization")][InlineData("redirect")][InlineData("state-hash")][InlineData("rebound-stage")]
    public async Task Test_transfer_retains_the_same_capability_and_integrity_boundary(string change)
    {
        using var f=new Fixture(change,test:true);
        await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>f.RunAsync());
        Assert.Equal(0,f.Api.CompleteCalls);
    }
    private sealed class Fixture : IDisposable
    {
        public byte[] Bytes = [1, 2, 3];
        public ApiHandler Api;
        public StorageHandler Storage;
        public ArtimationRunnerHttpTransport Transport;
        public ArtimationRunnerClaimControl Lease;
        public ArtimationRecipeTestLease? TestLease;
        public ArtimationNativeActionRequest Request;
        public ArtimationNativeActionResult Result;
        public Fixture(string change, int version = 1,bool test=false)
        {
            var target = Guid.NewGuid(); var runner = Guid.NewGuid(); var now = DateTime.UtcNow;
            var options = new ArtimationRunnerHostOptions("https://api.synthetic.invalid/", runner, "Web", "1.0.0", new string('a', 64), [target]);
            Lease = new(Guid.NewGuid(), target, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), runner, 1, "Dispatching", "Dispatching",
                Guid.NewGuid(), now.AddMinutes(1), ArtimationProtocol.CurrentVersion, options.ApplicationVersion, options.BuildSha256, 120, false);
            Request = new(Guid.NewGuid(), Guid.NewGuid(), Lease.ExecutionId, Lease.AttemptId, runner, target, target, null,
                Guid.NewGuid(), Guid.NewGuid(), "browser.screenshot", version, "{}", 120, now.AddMinutes(1), [], [], []);
            var hash = Convert.ToHexString(SHA256.HashData(Bytes)).ToLowerInvariant();
            Result = new(Request.InvocationId, Request.InvocationConcurrencyToken, true, "{\"file\":{\"fileName\":\"caller-name.exe\"}}", null, null,
                CapturedOutputs: [new("file", Bytes, hash, now)]);
            if(test)
            {
                TestLease=new(Guid.NewGuid(),Guid.NewGuid(),target,Lease.ExecutionId,Lease.AttemptId,runner,runner,Lease.LeaseToken,
                    Lease.LeaseExpiresAtUtc,Lease.ProtocolVersion,Lease.ApplicationVersion,Lease.BuildSha256,120,now.AddMinutes(2),false,false,Guid.NewGuid());
                Request=Request with{AuthoringTest=ArtimationNativePurposeTests.Binding(Request) with{TestRunId=TestLease.TestRunId,SnapshotId=TestLease.SnapshotId,AdmittedNotAfterUtc=TestLease.AdmittedNotAfterUtc}};
                var file=new JsonObject{["bytes"]=3,["sha256"]=hash};
                ArtimationRecipeTestCaptureRules.Attach(file,Request.AuthoringTest!,Request.InvocationId,"file",3,hash,now);
                Result=Result with{OutputsJson=new JsonObject{["file"]=file}.ToJsonString()};
            }
            Api = new(change, Request, hash); Storage = new(change, Bytes);
            var outputClient = new HttpClient(Storage);
            if (change == "default-auth") outputClient.DefaultRequestHeaders.Authorization = new("Bearer", "forbidden");
            Transport = new(options, new Tokens(), new HttpClient(Api), TimeProvider.System, outputClient);
        }
        public Task<ArtimationNativeActionResult> RunAsync() => TestLease is null?Transport.StageOutputsAsync(Lease, Request, Result, CancellationToken.None):Transport.StageTestOutputsAsync(TestLease,Request,Result,CancellationToken.None);
        public void Dispose() => Transport.Dispose();
    }
    private sealed class Tokens : IArtimationRunnerAccessTokenProvider
    {
        public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken ct = default) =>
            Task.FromResult(new ArtimationRunnerAccessToken("synthetic-api-only-token", DateTime.UtcNow.AddMinutes(5)));
    }
    private sealed class ApiHandler(string change, ArtimationNativeActionRequest request, string hash) : HttpMessageHandler
    {
        public Guid StageId = Guid.NewGuid();
        public int RecordCalls, CompleteCalls;
        private readonly DateTime _observed = DateTime.UtcNow;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken ct)
        {
            Assert.Equal("synthetic-api-only-token", message.Headers.Authorization?.Parameter);
            object value;
            var path = message.RequestUri!.AbsolutePath;
            if (path.EndsWith("/authorize"))
            {
                var uri = change switch { "http" => "http://objects.synthetic.invalid/part", "userinfo" => "https://user@objects.synthetic.invalid/part",
                    "fragment" => "https://objects.synthetic.invalid/part#fragment", _ => "https://objects.synthetic.invalid/part?scoped=capability" };
                var expiry = change switch { "expired" => DateTime.UtcNow.AddMinutes(-1), "extended" => request.NotAfterUtc.AddSeconds(1), _ => request.NotAfterUtc };
                var headers = new Dictionary<string, string>();
                if (change is "Authorization" or "Cookie" or "Host" or "Content-Length" or "Transfer-Encoding" or "Connection") headers[change] = "forbidden";
                if (change == "null-header") headers["x-test"] = null!;
                if (change == "control-header") headers["x-test"] = "unsafe\r\nheader";
                value = new ArtifactObjectStoragePartDestination(uri, expiry, headers);
            }
            else
            {
                var parts = new List<ArtimationInvocationOutputPartObservation>();
                var state = ArtimationInvocationOutputStageStates.Uploading;
                ArtimationInvocationOutputReceiptReference? receipt = null;
                if (change == "recorded-hash") parts.Add(new(1, 3, new string('b', 64), "\"recorded\""));
                if (path.EndsWith("/record")) { RecordCalls++; parts.Add(new(1, 3, hash, "\"stored\"")); }
                if (path.EndsWith("/complete")) { CompleteCalls++; state = ArtimationInvocationOutputStageStates.Quarantined; receipt = new(StageId, new string('c', 64)); }
                var output = new ArtimationEvidenceOutputDescriptor("file", ArtimationEvidenceOutputKinds.CapturedFile, "server-screenshot.png", "image/png", 3,
                    change == "state-hash" ? new string('b', 64) : hash, true, _observed, "{}");
                if (path.EndsWith("/record") && change == "rebound-descriptor") output = output with { FileName = "substituted.png" };
                var returnedStage = path.EndsWith("/record") && change == "rebound-stage" ? Guid.NewGuid() : StageId;
                value = new ArtimationInvocationOutputTransferState(returnedStage, state, "file", 3, 1, request.NotAfterUtc, Guid.NewGuid(), receipt, parts, output);
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(value, value.GetType()) });
        }
    }
    private sealed class StorageHandler(string change, byte[] bytes) : HttpMessageHandler
    {
        public int Calls;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++; Assert.Equal(HttpMethod.Put, request.Method); Assert.Null(request.Headers.Authorization);
            Assert.False(request.Headers.Contains("Cookie")); Assert.Equal("objects.synthetic.invalid", request.RequestUri!.Host);
            Assert.Equal(bytes, await request.Content!.ReadAsByteArrayAsync(ct));
            var response = new HttpResponseMessage(change == "redirect" ? HttpStatusCode.TemporaryRedirect : HttpStatusCode.OK);
            if (change != "no-etag") response.Headers.ETag = new("\"stored\"");
            if (change == "redirect") response.Headers.Location = new("https://other.synthetic.invalid/part");
            return response;
        }
    }
}