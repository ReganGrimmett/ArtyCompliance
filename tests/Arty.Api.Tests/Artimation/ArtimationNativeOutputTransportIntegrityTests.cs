using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationNativeOutputTransportIntegrityTests
{
    [Fact]
    public void Private_native_captured_bytes_never_enter_serialized_observation_result()
    {
        var bytes=Encoding.UTF8.GetBytes("PRIVATE_CAPTURE_SENTINEL_241H");
        var capture=new ArtimationNativeOutputCapture("users",bytes,Hash(bytes),DateTime.UtcNow);
        var result=new ArtimationNativeActionResult(Guid.NewGuid(),Guid.NewGuid(),true,"{}",null,null,CapturedOutputs:[capture]);
        var json=JsonSerializer.Serialize(result);
        Assert.DoesNotContain("CapturedOutputs",json); Assert.DoesNotContain("DownloadCapture",json);
        Assert.DoesNotContain(Encoding.UTF8.GetString(bytes),json); Assert.DoesNotContain(Convert.ToBase64String(bytes),json);
        Assert.DoesNotContain("Content",JsonSerializer.Serialize(capture));
    }
    [Theory]
    [InlineData("hash")]
    [InlineData("future-clock")]
    [InlineData("duplicate-key")]
    [InlineData("too-many")]
    [InlineData("no-bytes")]
    public async Task Invalid_local_capture_is_rejected_before_any_api_or_storage_request(string change)
    {
        var target=Guid.NewGuid();var runner=Guid.NewGuid();var execution=Guid.NewGuid();var attempt=Guid.NewGuid();var now=DateTime.UtcNow;
        var options=new ArtimationRunnerHostOptions("https://api.synthetic.invalid/",runner,"Windows","1.0.0",new string('a',64),[target],Guid.NewGuid());
        var lease=new ArtimationRunnerClaimControl(Guid.NewGuid(),target,Guid.NewGuid(),attempt,execution,runner,1,"Dispatching","Dispatching",Guid.NewGuid(),now.AddMinutes(1),ArtimationProtocol.CurrentVersion,"1.0.0",new string('a',64),120,false);
        var request=new ArtimationNativeActionRequest(Guid.NewGuid(),Guid.NewGuid(),execution,attempt,runner,target,target,null,Guid.NewGuid(),Guid.NewGuid(),"script.powershell",1,"{}",120,now.AddMinutes(1),[],[],[]);
        var bytes=Encoding.UTF8.GetBytes("synthetic-capture");var capture=new ArtimationNativeOutputCapture("users",bytes,Hash(bytes),now);
        ArtimationNativeOutputCapture[] captures=change switch
        {
            "hash"=>[capture with{Sha256Hex=new string('b',64)}],
            "future-clock"=>[capture with{ObservedAtUtc=now.AddHours(1)}],
            "duplicate-key"=>[capture,capture],
            "too-many"=>Enumerable.Range(0,65).Select(value=>capture with{OutputKey="output"+value}).ToArray(),
            "no-bytes"=>[capture with{Content=[]}],
            _=>throw new InvalidOperationException()
        };
        var api=new UnexpectedRequest();var storage=new UnexpectedRequest();
        using var transport=new ArtimationRunnerHttpTransport(options,new Tokens(),new HttpClient(api),TimeProvider.System,new HttpClient(storage));
        var denied=await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>transport.StageOutputsAsync(lease,request,
            new(request.InvocationId,request.InvocationConcurrencyToken,true,"{}",null,null,CapturedOutputs:captures),CancellationToken.None));
        Assert.Equal("artimation.runner.host.output_receipt_invalid",denied.Code);Assert.Equal(0,api.Calls);Assert.Equal(0,storage.Calls);
    }
    private static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private sealed class Tokens:IArtimationRunnerAccessTokenProvider
    {public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken ct=default)=>throw new InvalidOperationException("Capture must fail before token acquisition.");}
    private sealed class UnexpectedRequest:HttpMessageHandler
    {
        internal int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {Calls++;throw new InvalidOperationException("Invalid capture must not emit a request.");}
    }
}