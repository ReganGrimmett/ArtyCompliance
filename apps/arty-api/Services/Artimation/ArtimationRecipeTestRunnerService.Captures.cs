using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationRecipeTestRunnerService
{
    private static async Task RequireCapturedObservationAsync(Operation operation,ArtimationRecipeTestInvocation row,string outputs,CancellationToken ct)
    {
        if(row.ActionType is not ("script.powershell" or "browser.screenshot" or "browser.download" or "browser.extract-table"))return;
        using var document=JsonDocument.Parse(outputs);var root=document.RootElement;var purpose=Purpose(operation);
        ArtimationRecipeTestCaptureRules.Capture Require(JsonElement output,string key) {
            var capture=ArtimationRecipeTestCaptureRules.Require(output,purpose,row.Id);
            if(capture.OutputKey!=key||capture.ObservedAtUtc<row.StartedAtUtc||capture.ObservedAtUtc>Now)throw Conflict();return capture;
        }
        async Task VerifyStored(JsonElement value,string key) {
            var capture=Require(value,key);
            if(capture.TestOutputId is not Guid outputId||capture.TestOutputReceipt is null)throw Conflict();
            var asset=await operation.Db.Set<ArtimationRecipeTestOutput>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==outputId&&
                x.TargetOrganizationId==operation.Run.TargetOrganizationId&&x.TestRunId==operation.Run.Id&&x.InvocationId==row.Id&&x.AttemptId==row.AttemptId,ct)??throw Conflict();
            ArtimationRecipeTestOutputRules.Require(asset);var descriptor=ArtimationRecipeTestOutputRules.Output(asset);
            if(asset.State!="Quarantined"||asset.SnapshotId!=operation.Run.SnapshotId||asset.ClaimFingerprint!=operation.Claim.Fingerprint||
                asset.OutputKey!=key||descriptor.FileSizeBytes!=capture.Bytes||descriptor.Sha256Hex!=capture.Sha256||
                descriptor.ObservedAtUtc!=ArtimationInvocationOutputRules.Microseconds(capture.ObservedAtUtc)||asset.ReceiptFingerprint!=capture.TestOutputReceipt)throw Conflict();
        }
        if(row.ActionType!="script.powershell") {
            var key=row.ActionType=="browser.extract-table"?"table":"file";
            if(!root.TryGetProperty(key,out var output))throw Conflict();await VerifyStored(output,key);return;
        }
        var inputs=ArtimationPowerShellActionBindingRules.Parse(row.InputsJson);
        if(inputs.ScriptOwnerOrganizationId!=operation.Run.TargetOrganizationId)throw Denied();
        var version=await operation.Db.ArtimationScriptVersions.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==inputs.ScriptVersionId&&x.ScriptDefinitionId==inputs.ScriptDefinitionId,ct)??throw Denied();
        var declarations=JsonSerializer.Deserialize<ArtimationScriptOutputDefinition[]>(version.OutputsJson,Json)??throw Denied();
        if(!root.TryGetProperty("outputs",out var entries)||entries.ValueKind!=JsonValueKind.Array||entries.GetArrayLength()>64)throw Conflict();
        var keys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var entry in entries.EnumerateArray()) {
            if(!entry.TryGetProperty("key",out var property)||property.ValueKind!=JsonValueKind.String||property.GetString() is not { } key||!keys.Add(key))throw Conflict();
            var declaration=declarations.SingleOrDefault(x=>x.Key==key)??throw Conflict();var capture=Require(entry,key);await VerifyStored(entry,key);
            if(!entry.TryGetProperty("kind",out var kind)||kind.ValueKind!=JsonValueKind.String||kind.GetString()!=declaration.Kind||!entry.TryGetProperty("bytes",out var bytes)||!bytes.TryGetInt64(out var count)||count!=capture.Bytes||
                !entry.TryGetProperty("sha256",out var hash)||hash.ValueKind!=JsonValueKind.String||hash.GetString()!=capture.Sha256||declaration.Kind=="file"&&
                (!entry.TryGetProperty("fileName",out var name)||name.ValueKind!=JsonValueKind.String||name.GetString()!=declaration.FileName||!entry.TryGetProperty("contentType",out var content)||content.ValueKind!=JsonValueKind.String||content.GetString()!=declaration.ContentType))throw Conflict();
        }
        if(declarations.Any(x=>x.IsPrimary&&!keys.Contains(x.Key)))throw Conflict();
    }
}