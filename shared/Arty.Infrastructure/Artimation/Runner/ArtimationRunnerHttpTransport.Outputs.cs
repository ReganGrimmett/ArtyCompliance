using System.Net;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Deployment;

namespace Arty.Infrastructure.Artimation.Runner;

public interface IArtimationRunnerOutputTransport
{
    Task<ArtimationNativeActionResult> StageOutputsAsync(ArtimationRunnerClaimControl lease,
        ArtimationNativeActionRequest request, ArtimationNativeActionResult result, CancellationToken cancellationToken);
}

public sealed partial class ArtimationRunnerHttpTransport : IArtimationRunnerOutputTransport
{
    public async Task<ArtimationNativeActionResult> StageOutputsAsync(ArtimationRunnerClaimControl lease,
        ArtimationNativeActionRequest request, ArtimationNativeActionResult result, CancellationToken ct)
    {
        _ = Path(lease,"start");
        if (!result.Succeeded || request.InvocationId != result.InvocationId || request.InvocationConcurrencyToken != result.ExpectedConcurrencyToken ||
            request.TargetOrganizationId != lease.TargetOrganizationId || request.ExecutionId != lease.ExecutionId || request.AttemptId != lease.AttemptId ||
            request.RunnerInstanceId != lease.RunnerInstanceId || request.NotAfterUtc.Kind != DateTimeKind.Utc || request.NotAfterUtc <= _clock.GetUtcNow().UtcDateTime ||
            result.CapturedOutputs is not { Count: > 0 and <= 64 }) throw OutputError();
        if(result.CapturedOutputs.Any(value=>value is null || value.Content is null || value.Content.Length is < 1 or > 104857600) ||
            result.CapturedOutputs.Sum(value=>(long)value.Content.Length)>104857600) throw OutputError();
        return await StageCapturedOutputsAsync(request,result,Path(lease,$"invocations/{request.InvocationId:D}/outputs"),Envelope(lease),false,ct);
    }
    private async Task<ArtimationNativeActionResult> StageCapturedOutputsAsync(ArtimationNativeActionRequest request,
        ArtimationNativeActionResult result,string path,object envelope,bool test,CancellationToken ct)
    {
        var captures = result.CapturedOutputs!.Select(value => value with { Content = value.Content.ToArray() }).ToArray();
        try
        {
            if (captures.Select(value=>value.OutputKey).Distinct(StringComparer.Ordinal).Count()!=captures.Length ||
                captures.Sum(value=>(long)value.Content.Length)>104857600) throw OutputError();
            using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(request.NotAfterUtc-_clock.GetUtcNow().UtcDateTime);
            var states=new Dictionary<string,ArtimationInvocationOutputTransferState>(StringComparer.Ordinal);
            foreach(var capture in captures)
            {
                if(string.IsNullOrWhiteSpace(capture.OutputKey) || capture.Content.Length==0 || capture.ObservedAtUtc.Kind!=DateTimeKind.Utc ||
                    capture.ObservedAtUtc>_clock.GetUtcNow().UtcDateTime || !ArtimationInvocationOutputRules.IsCanonicalHash(capture.Sha256Hex) ||
                    Hash(capture.Content)!=capture.Sha256Hex) throw OutputError();
                var fields=System.Text.Json.JsonSerializer.SerializeToNode(envelope,new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!.AsObject();
                fields["outputKey"]=capture.OutputKey;fields["fileSizeBytes"]=capture.Content.LongLength;
                fields["sha256Hex"]=capture.Sha256Hex;fields["observedAtUtc"]=capture.ObservedAtUtc;
                var body=fields;
                var state=await RetryOutputAsync(()=>SendRequiredAsync<ArtimationInvocationOutputTransferState>(HttpMethod.Post,path+"/begin",body,deadline.Token),deadline.Token);
                ValidateOutputState(state,capture,request);
                var admittedState=state;
                if(state.Receipt is null && state.State==ArtimationInvocationOutputStageStates.Uploading)
                {
                    for(var part=1;part<=state.PartCount;part++)
                    {
                        var offset=checked((part-1)*state.PartSizeBytes); var count=Math.Min(state.PartSizeBytes,capture.Content.Length-offset);
                        var bytes=capture.Content.AsMemory(offset,count); var hash=Hash(bytes.Span);
                        var recorded=state.Parts!.SingleOrDefault(value=>value.PartNumber==part);
                        if(recorded is not null)
                        {if(recorded.FileSizeBytes!=count || recorded.Sha256Hex!=hash) throw OutputError();continue;}
                        var ordinal=part;
                        var etag=await RetryOutputAsync(async()=>
                        {
                            var destination=await SendRequiredAsync<ArtifactObjectStoragePartDestination>(HttpMethod.Post,$"{path}/{state.StageId:D}/parts/{ordinal}/authorize",envelope,deadline.Token);
                            return await PutOutputPartAsync(destination,bytes,state.ExpiresAtUtc,deadline.Token);
                        },deadline.Token);
                        var record=System.Text.Json.JsonSerializer.SerializeToNode(envelope,new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!.AsObject();
                        record["fileSizeBytes"]=(long)count;record["sha256Hex"]=hash;record["providerETag"]=etag;
                        state=await RetryOutputAsync(()=>SendRequiredAsync<ArtimationInvocationOutputTransferState>(HttpMethod.Post,$"{path}/{state.StageId:D}/parts/{ordinal}/record",record,deadline.Token),deadline.Token);
                        ValidateOutputState(state,capture,request,admittedState);
                    }
                }
                for(var attempt=1;state.Receipt is null;attempt++)
                {
                    if(state.State is not (ArtimationInvocationOutputStageStates.Uploading or ArtimationInvocationOutputStageStates.Completing)) throw OutputError();
                    var complete=System.Text.Json.JsonSerializer.SerializeToNode(envelope,new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!.AsObject();
                    complete["expectedConcurrencyToken"]=state.ConcurrencyToken;
                    try {state=await SendRequiredAsync<ArtimationInvocationOutputTransferState>(HttpMethod.Post,$"{path}/{state.StageId:D}/complete",complete,deadline.Token);}
                    catch(ArtimationRunnerHostException error) when(error.IsTransient && attempt<_options.MaximumTransportAttempts)
                    {
                        // Completion may have durably advanced its nonce or already quarantined.
                        // Refresh exact server state; never retry a stale pre-completion token.
                        state=await RetryOutputAsync(()=>SendRequiredAsync<ArtimationInvocationOutputTransferState>(HttpMethod.Post,$"{path}/{state.StageId:D}/state",envelope,deadline.Token),deadline.Token);
                    }
                    ValidateOutputState(state,capture,request,admittedState);
                }
                states.Add(capture.OutputKey,state);
            }
            return test?AttachTestOutputReceipts(request,result,states):AttachOutputReceipts(request,result,states);
        }
        finally {foreach(var capture in captures) Array.Clear(capture.Content);}
    }
    private void ValidateOutputState(ArtimationInvocationOutputTransferState state,ArtimationNativeOutputCapture capture,ArtimationNativeActionRequest request,ArtimationInvocationOutputTransferState? admitted=null)
    {
        if(admitted is not null && (state.StageId!=admitted.StageId || state.Output!=admitted.Output || state.PartSizeBytes!=admitted.PartSizeBytes ||
            state.PartCount!=admitted.PartCount || state.ExpiresAtUtc!=admitted.ExpiresAtUtc)) throw OutputError();
        if(state.StageId==Guid.Empty || state.ConcurrencyToken==Guid.Empty || state.OutputKey!=capture.OutputKey || state.Output is null ||
            state.Output.OutputKey!=capture.OutputKey || state.Output.FileSizeBytes!=capture.Content.Length || state.Output.Sha256Hex!=capture.Sha256Hex ||
            state.PartSizeBytes is < 1 or > 33554432 || state.PartCount!=(capture.Content.Length+(long)state.PartSizeBytes-1)/state.PartSizeBytes ||
            state.ExpiresAtUtc.Kind!=DateTimeKind.Utc || state.ExpiresAtUtc<=_clock.GetUtcNow().UtcDateTime || state.ExpiresAtUtc>request.NotAfterUtc || state.Parts is null ||
            state.Parts.Select(value=>value.PartNumber).Distinct().Count()!=state.Parts.Count ||
            state.Parts.Any(value=>value.PartNumber<1 || value.PartNumber>state.PartCount || value.FileSizeBytes<1 ||
                !ArtimationInvocationOutputRules.IsCanonicalHash(value.Sha256Hex) || string.IsNullOrWhiteSpace(value.ProviderETag)) ||
            state.Receipt is not null && (state.State!=ArtimationInvocationOutputStageStates.Quarantined || state.Receipt.StageId!=state.StageId ||
                !ArtimationInvocationOutputRules.IsCanonicalHash(state.Receipt.ReceiptFingerprint)) ||
            state.State==ArtimationInvocationOutputStageStates.Quarantined && state.Receipt is null) throw OutputError();
    }
    private async Task<string> PutOutputPartAsync(ArtifactObjectStoragePartDestination destination,ReadOnlyMemory<byte> bytes,DateTime stageDeadline,CancellationToken ct)
    {
        var now=_clock.GetUtcNow().UtcDateTime;
        if(!Uri.TryCreate(destination.UploadUri,UriKind.Absolute,out var uri) || uri.Scheme!=Uri.UriSchemeHttps ||
            uri.UserInfo.Length!=0 || uri.Fragment.Length!=0 || destination.ExpiresAtUtc.Kind!=DateTimeKind.Utc ||
            destination.ExpiresAtUtc<=now || destination.ExpiresAtUtc>stageDeadline || destination.RequiredHeaders is null ||
            destination.RequiredHeaders.Count>32 || destination.RequiredHeaders.Any(value=>value.Key.Length>128 || value.Value is null || value.Value.Length>8192)) throw OutputError();
        if(_outputHttp.DefaultRequestHeaders.Any() || destination.RequiredHeaders.Keys.Any(value => value.Equals("Content-Length",StringComparison.OrdinalIgnoreCase) ||
            value.Equals("Transfer-Encoding",StringComparison.OrdinalIgnoreCase) || value.Equals("Connection",StringComparison.OrdinalIgnoreCase))) throw OutputError();
        try {Step182DeploymentRules.ValidateReturnedHeaders(destination.RequiredHeaders);}
        catch(ArgumentException) {throw OutputError();}
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(new[]{destination.ExpiresAtUtc-now,TimeSpan.FromSeconds(_options.RequestTimeoutSeconds)}.Min());
        try
        {
            using var upload=new HttpRequestMessage(HttpMethod.Put,uri) {Content=new ByteArrayContent(bytes.ToArray())};
            // This client has no Entra headers, cookies or redirect behavior. The API
            // destination's scoped non-identity headers apply only to this one PUT.
            foreach(var header in destination.RequiredHeaders)
                if(!upload.Content.Headers.TryAddWithoutValidation(header.Key,header.Value) && !upload.Headers.TryAddWithoutValidation(header.Key,header.Value)) throw OutputError();
            using var response=await _outputHttp.SendAsync(upload,HttpCompletionOption.ResponseHeadersRead,deadline.Token);
            if((int)response.StatusCode is >=300 and <400) throw OutputError();
            if(!response.IsSuccessStatusCode) throw new ArtimationRunnerHostException("artimation.runner.host.output_upload_denied",(int)response.StatusCode);
            var etag=response.Headers.ETag?.ToString();
            if(string.IsNullOrWhiteSpace(etag) || etag.Length>512 || etag.Any(char.IsControl)) throw OutputError();
            return etag;
        }
        catch(OperationCanceledException) when(!ct.IsCancellationRequested) {throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");}
        catch(HttpRequestException) {throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");}
        catch(IOException) {throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");}
    }
    private async Task<T> RetryOutputAsync<T>(Func<Task<T>> action,CancellationToken ct)
    {
        for(var attempt=1;;attempt++)
        {try{return await action();}catch(ArtimationRunnerHostException error) when(error.IsTransient && attempt<_options.MaximumTransportAttempts)
            {await Task.Delay(TimeSpan.FromMilliseconds(250*attempt),ct);}}
    }
    private static ArtimationNativeActionResult AttachOutputReceipts(ArtimationNativeActionRequest request,ArtimationNativeActionResult result,
        IReadOnlyDictionary<string,ArtimationInvocationOutputTransferState> states)
    {
        var root=JsonNode.Parse(result.OutputsJson) as JsonObject ?? throw OutputError();
        if(request.ActionType=="script.powershell")
        {
            if(root["outputs"] is not JsonArray outputs || outputs.Count!=states.Count) throw OutputError();
            var keys=new HashSet<string>(StringComparer.Ordinal);
            foreach(var value in outputs)
            {
                if(value is not JsonObject output || output["key"]?.GetValue<string>() is not { } key || !keys.Add(key) || !states.TryGetValue(key,out var state)) throw OutputError();
                Attach(output,state,true);
            }
        }
        else if(request.ActionType is "browser.screenshot" or "browser.download" or "browser.extract-table")
        {
            var key=request.ActionType=="browser.extract-table"?"table":"file";
            if(states.Count!=1 || !states.TryGetValue(key,out var state) || root[key] is not JsonObject output) throw OutputError();
            Attach(output,state,key!="table");
        }
        else throw OutputError();
        return result with {OutputsJson=ArtimationInvocationRules.CanonicalObject(root.ToJsonString(),65536),CapturedOutputs=null,DownloadCapture=null};
        static void Attach(JsonObject output,ArtimationInvocationOutputTransferState state,bool metadata)
        {
            output["stageId"]=state.StageId; output["receiptFingerprint"]=state.Receipt!.ReceiptFingerprint;
            if(metadata) {output["fileName"]=state.Output!.FileName;output["contentType"]=state.Output.ContentType;
                output["bytes"]=state.Output.FileSizeBytes;output["sha256"]=state.Output.Sha256Hex;}
        }
    }
    private static string Hash(ReadOnlySpan<byte> bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static ArtimationRunnerHostException OutputError()=>new("artimation.runner.host.output_receipt_invalid");
}