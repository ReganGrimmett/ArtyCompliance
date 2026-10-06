using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Workflow;
namespace Arty.Infrastructure.Artimation.Runner;
public sealed partial class ArtimationRunnerHttpTransport
{
    public async Task<ArtimationNativeActionResult> StageTestOutputsAsync(ArtimationRecipeTestLease lease,
        ArtimationNativeActionRequest request,ArtimationNativeActionResult result,CancellationToken ct=default)
    {
        _=TestPath(lease,"heartbeat");
        if(!result.Succeeded||request.InvocationId!=result.InvocationId||request.InvocationConcurrencyToken!=result.ExpectedConcurrencyToken||
            request.TargetOrganizationId!=lease.TargetOrganizationId||request.ExecutionId!=lease.ExecutionId||request.AttemptId!=lease.AttemptId||
            request.RunnerInstanceId!=lease.RunnerInstanceId||request.AuthoringTest?.TestRunId!=lease.TestRunId||
            request.AuthoringTest?.SnapshotId!=lease.SnapshotId||request.NotAfterUtc.Kind!=DateTimeKind.Utc||request.NotAfterUtc<=_clock.GetUtcNow().UtcDateTime||
            result.CapturedOutputs is not {Count:>0 and <=64}||result.CapturedOutputs.Any(x=>x is null||x.Content is null||x.Content.Length is <1 or >104857600)||result.CapturedOutputs.Sum(x=>(long)x.Content.Length)>104857600)throw OutputError();
        return await StageCapturedOutputsAsync(request,result,TestPath(lease,$"invocations/{request.InvocationId:D}/outputs"),TestEnvelope(lease),true,ct);
    }
    private static ArtimationNativeActionResult AttachTestOutputReceipts(ArtimationNativeActionRequest request,ArtimationNativeActionResult result,
        IReadOnlyDictionary<string,ArtimationInvocationOutputTransferState> states)
    {
        var root=JsonNode.Parse(result.OutputsJson)!.AsObject();
        foreach(var item in states)
        {
            var output=request.ActionType=="script.powershell"?
                (root["outputs"] as JsonArray)?.OfType<JsonObject>().SingleOrDefault(x=>x["key"]?.GetValue<string>()==item.Key):
                root[item.Key] as JsonObject;
            if(output is null||item.Value.Receipt is null)throw OutputError();
            var capture=ArtimationRecipeTestCaptureRules.Require(JsonSerializer.Deserialize<JsonElement>(output.ToJsonString()),request.AuthoringTest!,request.InvocationId);
            output.Remove("testCapture");
            // The native screenshot supplies bytes/hash only. Bind download metadata
            // to the same server descriptor already checked throughout the upload.
            if(item.Key!="table") {
                output["fileName"]=item.Value.Output!.FileName;
                output["contentType"]=item.Value.Output.ContentType;
                output["bytes"]=item.Value.Output.FileSizeBytes;
                output["sha256"]=item.Value.Output.Sha256Hex;
            }
            ArtimationRecipeTestCaptureRules.Attach(output,request.AuthoringTest!,request.InvocationId,item.Key,capture.Bytes,capture.Sha256,
                capture.ObservedAtUtc,item.Value.StageId,item.Value.Receipt.ReceiptFingerprint);
        }
        return result with{OutputsJson=ArtimationInvocationRules.CanonicalObject(root.ToJsonString(),65536),CapturedOutputs=null,DownloadCapture=null};
    }
}