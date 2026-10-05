using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
namespace Arty.Infrastructure.Artimation.Runner;
internal static class ArtimationRecipeTestCaptureObserver
{
    internal static ArtimationNativeActionResult Prepare(ArtimationNativeActionRequest request,ArtimationNativeActionResult result,DateTime now)
    {
        var staged=request.ActionType is "script.powershell" or "browser.screenshot" or "browser.download" or "browser.extract-table";
        if(!result.Succeeded) {
            if(result.CapturedOutputs is {Count:>0}||result.DownloadCapture is not null)throw Invalid();
            return result with{OutputsJson="{}",FailureMessage=null};
        }
        if(!staged) {
            if(result.CapturedOutputs is {Count:>0}||result.DownloadCapture is not null)throw Invalid();return result;
        }
        var purpose=request.AuthoringTest??throw Invalid();var captures=result.CapturedOutputs;
        if(captures is not {Count:>0 and <=64}||captures.Any(x=>x is null||x.Content is null||x.Content.Length is <1 or >104857600)||
            captures.Sum(x=>(long)x.Content.Length)>104857600||captures.Select(x=>x.OutputKey).Distinct(StringComparer.Ordinal).Count()!=captures.Count)throw Invalid();
        var outputs=JsonNode.Parse(result.OutputsJson)?.AsObject()??throw Invalid();
        foreach(var capture in captures) {
            if(capture.ObservedAtUtc.Kind!=DateTimeKind.Utc||capture.ObservedAtUtc>now||capture.ObservedAtUtc>request.NotAfterUtc||
                Convert.ToHexString(SHA256.HashData(capture.Content)).ToLowerInvariant()!=capture.Sha256Hex)throw Invalid();
            JsonObject output;
            if(request.ActionType=="script.powershell") {
                var entries=outputs["outputs"] as JsonArray??throw Invalid();if(entries.Count!=captures.Count)throw Invalid();
                output=entries.OfType<JsonObject>().SingleOrDefault(x=>x["key"]?.GetValue<string>()==capture.OutputKey)??throw Invalid();
            } else output=outputs[capture.OutputKey] as JsonObject??throw Invalid();
            if(capture.OutputKey=="table") {
                var raw=new UTF8Encoding(false,true).GetString(capture.Content);
                if(ArtimationFingerprint.CanonicalizeJson(raw)!=ArtimationFingerprint.CanonicalizeJson(output.ToJsonString()))throw Invalid();
            } else if(output["bytes"]?.GetValue<long>()!=capture.Content.LongLength||output["sha256"]?.GetValue<string>()!=capture.Sha256Hex)throw Invalid();
            ArtimationRecipeTestCaptureRules.Attach(output,purpose,request.InvocationId,capture.OutputKey,capture.Content.LongLength,capture.Sha256Hex,capture.ObservedAtUtc);
        }
        return result with{OutputsJson=ArtimationInvocationRules.CanonicalObject(outputs.ToJsonString(),65536),CapturedOutputs=null,DownloadCapture=null,FailureMessage=null};
    }
    private static ArtimationRunnerHostException Invalid()=>ArtimationRunnerPollingOptions.Error("test_capture_invalid");
}