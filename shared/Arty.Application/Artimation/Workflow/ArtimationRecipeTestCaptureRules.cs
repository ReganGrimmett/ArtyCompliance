using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Web;
namespace Arty.Application.Artimation.Workflow;
/// <summary>Private test observations have their own purpose seal; they never impersonate a production output stage.</summary>
public static class ArtimationRecipeTestCaptureRules
{
    public sealed record Capture(Guid TestRunId,Guid SnapshotId,Guid InvocationId,string OutputKey,string ContextFingerprint,
        long Bytes,string Sha256,DateTime ObservedAtUtc,string Fingerprint)
    {
        [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public Guid? TestOutputId {get;init;}
        [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string? TestOutputReceipt {get;init;}
    }
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    public static JsonObject Attach(JsonObject output,ArtimationRecipeAuthoringTestBinding purpose,Guid invocation,string key,long bytes,string hash,DateTime observed,Guid? testOutputId=null,string? testOutputReceipt=null)
    {
        if(output.ContainsKey("stageId")||output.ContainsKey("receiptFingerprint")||output.ContainsKey("testCapture"))throw Invalid();
        var seal=new Capture(purpose.TestRunId,purpose.SnapshotId,invocation,key,ArtimationNativePurposeRules.Fingerprint(purpose)!,bytes,hash,observed,""){TestOutputId=testOutputId,TestOutputReceipt=testOutputReceipt};
        seal=seal with{Fingerprint=Compute(output,seal)};output["testCapture"]=JsonSerializer.SerializeToNode(seal,Json);return output;
    }
    public static Capture Require(JsonElement value,ArtimationRecipeAuthoringTestBinding purpose,Guid? invocation=null)
    {
        if(value.ValueKind!=JsonValueKind.Object||value.TryGetProperty("stageId",out _)||value.TryGetProperty("receiptFingerprint",out _)||!value.TryGetProperty("testCapture",out var metadata))throw Invalid();
        Capture capture;try{capture=metadata.Deserialize<Capture>(Json)??throw Invalid();}catch(Exception error) when(error is JsonException or InvalidOperationException or NotSupportedException){throw Invalid();}
        if(capture.TestRunId!=purpose.TestRunId||capture.SnapshotId!=purpose.SnapshotId||capture.InvocationId==Guid.Empty||invocation.HasValue&&capture.InvocationId!=invocation||
            capture.ContextFingerprint!=ArtimationNativePurposeRules.Fingerprint(purpose)||string.IsNullOrWhiteSpace(capture.OutputKey)||capture.OutputKey.Length>128||
            capture.Bytes is <1 or >104857600||!ArtimationInvocationOutputRules.IsCanonicalHash(capture.Sha256)||capture.ObservedAtUtc.Kind!=DateTimeKind.Utc||
            capture.ObservedAtUtc>purpose.AdmittedNotAfterUtc||!ArtimationInvocationOutputRules.IsCanonicalHash(capture.Fingerprint))throw Invalid();
        if(capture.TestOutputId.HasValue&&(capture.TestOutputId==Guid.Empty||!ArtimationInvocationOutputRules.IsCanonicalHash(capture.TestOutputReceipt))||
            !capture.TestOutputId.HasValue&&capture.TestOutputReceipt is not null)throw Invalid();
        var output=JsonNode.Parse(value.GetRawText())!.AsObject();output.Remove("testCapture");if(Compute(output,capture with{Fingerprint=""})!=capture.Fingerprint)throw Invalid();
        return capture;
    }
    public static bool Matches(JsonElement value,string type,ArtimationRecipeAuthoringTestBinding purpose,string? inputs=null)
    {
        try {
            var capture=Require(value,purpose);var output=JsonNode.Parse(value.GetRawText())!.AsObject();output.Remove("testCapture");
            if(type=="table") {
                using var input=JsonDocument.Parse(inputs??"{\"selector\":\"table\",\"outputKey\":\"table\"}");_=WebRunnerTableRules.ValidateCapturedJson(output.ToJsonString(),WebRunnerTableRules.FromWorkflowInputs(input.RootElement));return capture.OutputKey=="table";
            }
            if(type is not ("file" or "screenshot")||capture.OutputKey!="file"||!value.TryGetProperty("fileName",out var name)||name.ValueKind!=JsonValueKind.String||
                string.IsNullOrWhiteSpace(name.GetString())||name.GetString()!.Length>260||!value.TryGetProperty("contentType",out var content)||content.ValueKind!=JsonValueKind.String||
                string.IsNullOrWhiteSpace(content.GetString())||content.GetString()!.Length>256||!value.TryGetProperty("bytes",out var bytes)||!bytes.TryGetInt64(out var count)||count!=capture.Bytes||
                !value.TryGetProperty("sha256",out var hash)||hash.GetString()!=capture.Sha256)return false;
            return type!="screenshot"||content.GetString()=="image/png"&&name.GetString()!.EndsWith(".png",StringComparison.Ordinal);
        } catch(Exception error) when(error is ArtimationValidationException or JsonException or InvalidOperationException or WebRunnerValidationException or WebRunnerOutputValidationException){return false;}
    }
    private static string Compute(JsonObject output,Capture capture)=>capture.TestOutputId is null ? ArtimationFingerprint.ComputeObject(new{
        Purpose="RecipeAuthoringTestCapture",capture.TestRunId,capture.SnapshotId,capture.InvocationId,capture.OutputKey,capture.ContextFingerprint,capture.Bytes,capture.Sha256,
        capture.ObservedAtUtc,Payload=JsonSerializer.Deserialize<JsonElement>(output.ToJsonString())}) : ArtimationFingerprint.ComputeObject(new{
        Purpose="RecipeAuthoringTestCapture",capture.TestRunId,capture.SnapshotId,capture.InvocationId,capture.OutputKey,capture.ContextFingerprint,capture.Bytes,capture.Sha256,
        capture.ObservedAtUtc,capture.TestOutputId,capture.TestOutputReceipt,Payload=JsonSerializer.Deserialize<JsonElement>(output.ToJsonString())});
    private static ArtimationValidationException Invalid()=>new("artimation.recipe.test.capture.invalid","Private Recipe test capture is unavailable for this exact saved scope.");
}