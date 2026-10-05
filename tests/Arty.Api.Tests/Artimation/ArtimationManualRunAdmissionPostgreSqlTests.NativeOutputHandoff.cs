using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Endpoints;
using ArtimationInvocationOutputService = Arty.Api.Services.Artimation.ArtimationInvocationOutputService;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData("none")]
    [InlineData("before-proof")]
    [InlineData("lost-ack")]
    public Task PostgreSql_native_output_handoff_uploads_actual_bytes_then_settles_exact_multiple_output_receipts(string uncertainty)=>
        RunLiveOutputAsync(async(f,action,service,ct)=>
        {
            var native=NativeCapturedResult(f,action,true);
            f.Provider.VerifyStoredBytes=true;
            using var transport=NativeOutputTransport(f,action,service,uncertainty);
            var staged=await transport.StageOutputsAsync(NativeOutputLease(f,action),action.Request,native,ct);
            Assert.Null(staged.CapturedOutputs);Assert.Null(staged.DownloadCapture);
            using var output=JsonDocument.Parse(staged.OutputsJson);
            Assert.Equal(2,output.RootElement.GetProperty("outputs").GetArrayLength());
            var result=await f.Runner.Service.CompleteInvocationAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,
                f.Runner.Lease.AttemptId,f.Runner.Envelope,new(action.Request.InvocationId,action.Request.InvocationConcurrencyToken,true,staged.OutputsJson,null,null),ct);
            Assert.Equal(ArtimationScheduleStates.Succeeded,result.Decision.State);
            var finished=await f.Runner.Service.CompleteAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,f.Runner.Envelope,ct);
            Assert.Equal(ArtimationJobStates.Succeeded,finished.State);
            await using var db=f.Open();
            Assert.Equal(2,await db.ArtimationInvocationOutputStageReceipts.CountAsync(ct)); Assert.Equal(2,await db.ArtifactStorageAdmissionReservations.CountAsync(ct));
            Assert.Empty(await db.ArtifactVersions.ToArrayAsync(ct));
            Assert.Equal(uncertainty=="before-proof"?3:2,f.Provider.CompleteCalls);
        },multiple:true);

    [Theory]
    [InlineData("stage")]
    [InlineData("fingerprint")]
    [InlineData("bytes")]
    [InlineData("script-version")]
    [InlineData("missing-output")]
    public Task PostgreSql_native_output_journal_rejects_tampered_or_incomplete_receipts_without_success_history(string substitution)=>
        RunLiveOutputAsync(async(f,action,service,ct)=>
        {
            f.Provider.VerifyStoredBytes=true;
            using var transport=NativeOutputTransport(f,action,service,"none");
            var staged=await transport.StageOutputsAsync(NativeOutputLease(f,action),action.Request,NativeCapturedResult(f,action,true),ct);
            var root=JsonNode.Parse(staged.OutputsJson)!.AsObject();var items=root["outputs"]!.AsArray();var item=items[0]!.AsObject();
            switch(substitution)
            {
                case "stage":item["stageId"]=Guid.NewGuid();break;
                case "fingerprint":item["receiptFingerprint"]=new string('b',64);break;
                case "bytes":item["bytes"]=999;break;
                case "script-version":root["script"]!["versionId"]=Guid.NewGuid();break;
                case "missing-output":items.RemoveAt(1);root["manifest"]!["outputs"]!.AsArray().RemoveAt(1);break;
            }
            var denied=await Assert.ThrowsAsync<ArtimationJobTenantException>(()=>f.Runner.Service.CompleteInvocationAsync(f.Runner.Request,f.Source.Target,
                f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,f.Runner.Envelope,new(action.Request.InvocationId,action.Request.InvocationConcurrencyToken,true,root.ToJsonString(),null,null),ct));
            Assert.Equal("artimation.invocation.output_staging.invalid",denied.Code);
            await using var db=f.Open(); Assert.Equal(ArtimationInvocationStates.Running,(await db.ArtimationActionInvocations.SingleAsync(ct)).State);
            Assert.Equal(1,await db.ArtimationInvocationEvents.CountAsync(ct)); Assert.Equal(2,await db.ArtimationInvocationOutputStageReceipts.CountAsync(ct));
            Assert.Empty(await db.ArtifactVersions.ToArrayAsync(ct));
        },multiple:true);

    private static ArtimationNativeActionResult NativeCapturedResult(StorageQuotaSetup f,ArtimationAdmittedAction action,bool multiple)
    {
        var declarations=f.Source.LiveScript!.Outputs;
        var captures=declarations.Select(value=>new ArtimationNativeOutputCapture(value.Key,Encoding.UTF8.GetBytes(value.Key+"\nsynthetic-governed-row\n"),"",DateTime.UtcNow))
            .Select(value=>value with {Sha256Hex=Convert.ToHexString(SHA256.HashData(value.Content)).ToLowerInvariant()}).ToArray();
        var files=captures.Select(value=>new {key=value.OutputKey,kind="file",fileName=declarations.Single(d=>d.Key==value.OutputKey).FileName,
            contentType="text/csv",bytes=value.Content.LongLength,sha256=value.Sha256Hex}).ToArray();
        var script=f.Source.LiveScript;
        var json=JsonSerializer.Serialize(new {manifest=new {outputs=files},script=new {ownerOrganizationId=script.OwnerOrganizationId,
            definitionId=script.ScriptDefinitionId,versionId=script.ScriptVersionId,publicationFingerprint=script.PublicationFingerprint,contentSha256=script.ContentSha256},
            connection=new {id=f.Source.RuntimeId,versionId=f.Source.RuntimeVersionId,fingerprint=f.Source.RuntimeFingerprint},runner=new {instanceId=f.Runner.Lease.RunnerInstanceId},outputs=files});
        return new(action.Request.InvocationId,action.Request.InvocationConcurrencyToken,true,json,null,null,CapturedOutputs:captures);
    }
    private static ArtimationRunnerClaimControl NativeOutputLease(StorageQuotaSetup f,ArtimationAdmittedAction action)=>
        new(Guid.NewGuid(),f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,action.Request.ExecutionId,f.Runner.Lease.RunnerInstanceId,1,
            "Dispatching","Dispatching",f.Runner.Envelope.LeaseToken,action.Request.NotAfterUtc,f.Runner.Envelope.ProtocolVersion,f.Runner.Envelope.ApplicationVersion,f.Runner.Envelope.BuildSha256,120,false);
    private static ArtimationRunnerHttpTransport NativeOutputTransport(StorageQuotaSetup f,ArtimationAdmittedAction action,ArtimationInvocationOutputService service,string uncertainty)
    {
        var options=new ArtimationRunnerHostOptions("https://api.synthetic.invalid/",f.Runner.Lease.RunnerInstanceId,f.Source.CaptureRunnerType,f.Runner.Envelope.ApplicationVersion,f.Runner.Envelope.BuildSha256,[f.Source.Target],f.Source.CaptureRunnerType == ArtimationRunnerTypes.Windows ? Guid.NewGuid() : null);
        return new(options,new NativeOutputTokens(),new HttpClient(new NativeOutputApiBridge(f,action,service,uncertainty)),TimeProvider.System,
            new HttpClient(new NativeOutputPartStore(f)));
    }
    private sealed class NativeOutputTokens:IArtimationRunnerAccessTokenProvider
    {public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken ct=default)=>Task.FromResult(new ArtimationRunnerAccessToken("synthetic-native-app-only-token",DateTime.UtcNow.AddMinutes(5)));}
    // Local wire bridge is not JWT/deployed-runner acceptance. Every operation still
    // executes the real original-workload service against migrated PostgreSQL.
    private sealed class NativeOutputApiBridge(StorageQuotaSetup f,ArtimationAdmittedAction action,ArtimationInvocationOutputService service,string uncertainty):HttpMessageHandler
    {
        private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
        private bool _uncertain;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Assert.Equal("api.synthetic.invalid",request.RequestUri!.Host);Assert.Equal("synthetic-native-app-only-token",request.Headers.Authorization!.Parameter);
            var path=request.RequestUri.AbsolutePath.Trim('/').Split('/');
            Assert.Equal(f.Source.Target,Guid.Parse(path[4])); Assert.Equal(f.Runner.Lease.JobId,Guid.Parse(path[6]));
            Assert.Equal(f.Runner.Lease.AttemptId,Guid.Parse(path[8])); Assert.Equal(action.Request.InvocationId,Guid.Parse(path[10]));
            var json=await request.Content!.ReadAsStringAsync(ct);
            try
            {
                object result;
                if(path[12]=="begin")
                {var body=JsonSerializer.Deserialize<ArtimationInvocationOutputEndpoints.BeginOutputRequest>(json,Json)!;
                    result=await service.StartAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,body.Envelope(),action.Request.InvocationId,new(body.OutputKey,body.FileSizeBytes,body.Sha256Hex,body.ObservedAtUtc),ct);}
                else
                {
                    var stage=Guid.Parse(path[12]);var operation=path[^1];
                    var envelope=operation is "authorize" or "state" ? JsonSerializer.Deserialize<ArtimationInvocationOutputEndpoints.OutputLeaseRequest>(json,Json) : null;
                    if(operation=="complete")
                    {
                        var body=JsonSerializer.Deserialize<ArtimationInvocationOutputEndpoints.OutputTransitionRequest>(json,Json)!;
                        if(!_uncertain && uncertainty=="before-proof") f.Provider.FailComplete=true;
                        result=await service.CompleteAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,body.Envelope(),action.Request.InvocationId,stage,body.ExpectedConcurrencyToken,ct);
                        if(!_uncertain && uncertainty=="lost-ack") {_uncertain=true;return new(HttpStatusCode.ServiceUnavailable);}
                    }
                    else if(operation=="record")
                    {var body=JsonSerializer.Deserialize<ArtimationInvocationOutputEndpoints.OutputPartRequest>(json,Json)!;
                        result=await service.RecordPartAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,body.Envelope(),action.Request.InvocationId,stage,new(int.Parse(path[14]),body.FileSizeBytes,body.Sha256Hex,body.ProviderETag),ct);}
                    else if(operation=="authorize") result=await service.AuthorizePartAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,envelope!.Envelope(),action.Request.InvocationId,stage,int.Parse(path[14]),ct);
                    else if(operation=="state") result=await service.GetAsync(f.Runner.Request,f.Source.Target,f.Runner.Lease.JobId,f.Runner.Lease.AttemptId,envelope!.Envelope(),action.Request.InvocationId,stage,ct);
                    else throw new InvalidOperationException("Unknown exact staging wire operation.");
                }
                return new(HttpStatusCode.OK){Content=JsonContent.Create(result,result.GetType(),options:Json)};
            }
            catch(Arty.Api.Data.Tenant.Artifacts.ArtifactObjectStorageUnavailableException)
            {_uncertain=true;f.Provider.FailComplete=false;return new(HttpStatusCode.ServiceUnavailable);}
            catch(ArtimationJobTenantException error)
            {return new((HttpStatusCode)error.StatusCode){Content=JsonContent.Create(new{title=error.Code})};}
        }
    }
    private sealed class NativeOutputPartStore(StorageQuotaSetup f):HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Assert.Equal(HttpMethod.Put,request.Method);Assert.Equal("objects.synthetic.invalid",request.RequestUri!.Host);Assert.Null(request.Headers.Authorization);
            var fields=request.RequestUri.Query.TrimStart('?').Split('&').ToDictionary(value=>value.Split('=')[0],value=>value.Split('=')[1]);
            var owner=Guid.Parse(fields["owner"]);var part=int.Parse(fields["part"]);
            Assert.True(f.Provider.Sessions.ContainsKey(owner));var bytes=await request.Content!.ReadAsByteArrayAsync(ct);
            f.Provider.StoredParts[(owner,part)]=bytes;
            var response=new HttpResponseMessage(HttpStatusCode.OK);response.Headers.ETag=new System.Net.Http.Headers.EntityTagHeaderValue("\"part-"+part+"\"");return response;
        }
    }
}