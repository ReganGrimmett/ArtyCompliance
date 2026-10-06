using Arty.Api.Data.Tenant.Artifacts;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Windows;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationRecipeTestRunnerService
{
    internal async Task<ArtimationInvocationOutputTransferState> BeginOutputAsync(HttpContext request,Guid target,Guid runId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,Guid invocationId,ArtimationInvocationOutputObservation observed,CancellationToken ct)
    {
        ArtimationRecipeTestOutput admitted;
        await using(var op=await OpenAsync(request,target,runId,attempt,envelope,ct))
        {
            var invocation=await RequireOutputInvocationAsync(op,invocationId,ct);
            var descriptor=await TestOutputDescriptorAsync(op,invocation,observed,ct);
            var prior=await op.Db.Set<ArtimationRecipeTestOutput>().SingleOrDefaultAsync(x=>x.InvocationId==invocationId&&x.OutputKey==observed.OutputKey,ct);
            if(prior is not null)
            {
                ArtimationRecipeTestOutputRules.Require(prior);
                if(ArtimationRecipeTestOutputRules.Output(prior)!=descriptor||prior.ClaimFingerprint!=op.Claim.Fingerprint)throw Conflict();
                if(prior.State!="Created"){await op.RequireCurrentAsync(ct);return OutputState(prior);}
                admitted=prior;
            }
            else
            {
                // Share the quota serialization fence with ordinary and production runner uploads.
                if(op.Db.Database.IsNpgsql())
                {
                    await op.Db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO artifact_storage_admission_budgets (\"TargetOrganizationId\") VALUES ({target}) ON CONFLICT (\"TargetOrganizationId\") DO NOTHING",ct);
                    await op.Db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artifact_storage_admission_budgets WHERE \"TargetOrganizationId\"={target} FOR UPDATE",ct);
                }
                var captured=await op.Db.Set<ArtimationRecipeTestOutput>().Where(x=>x.TestRunId==runId).SumAsync(x=>(long?)x.ExpectedBytes,ct)??0;
                if(captured>ArtimationRecipeTestOutputRules.MaximumRunBytes-observed.FileSizeBytes)throw Conflict();
                var testBytes=await op.Db.Set<ArtimationRecipeTestOutput>().Where(x=>x.TargetOrganizationId==target).SumAsync(x=>(long?)x.ExpectedBytes,ct)??0;
                var files=await op.Db.ArtifactFiles.SumAsync(x=>(long?)x.FileSizeBytes,ct)??0;
                var legacy=await op.Db.ArtifactVersions.Where(x=>!op.Db.ArtifactFiles.Any(f=>f.ArtifactVersionId==x.Id)).SumAsync(x=>(long?)x.FileSizeBytes,ct)??0;
                var reserved=await op.Db.ArtifactStorageAdmissionReservations.Where(x=>x.TargetOrganizationId==target&&(x.State=="Reserved"||x.State=="CleanupPending"))
                    .SumAsync(x=>(long?)x.ExpectedBytes,ct)??0;
                var unsettled=await op.Db.ArtifactUploadSessions.Where(x=>x.OrganizationId==target&&!x.ArtifactVersionId.HasValue&&
                    !op.Db.ArtifactStorageAdmissionReservations.Any(r=>r.ArtifactUploadSessionId==x.Id)).SumAsync(x=>(long?)x.ExpectedBytes,ct)??0;
                if(!ArtifactStorageQuotaRules.Fits(files,legacy,checked(reserved+unsettled+testBytes),observed.FileSizeBytes,ArtifactUploadLimits.Default.TenantQuotaBytes))throw Conflict();
                var binding=await storage.OpenCurrentAsync(target,ct);
                if(binding.OrganizationId!=target||binding.BindingId==Guid.Empty||!ArtimationGovernanceRules.IsSha256(binding.BindingFingerprint))throw Denied();
                admitted=new(){TargetOrganizationId=target,TestRunId=runId,InvocationId=invocationId,AttemptId=attempt,SnapshotId=op.Run.SnapshotId,
                    ClaimFingerprint=op.Claim.Fingerprint,InputFingerprint=invocation.InputFingerprint,OutputKey=descriptor.OutputKey,
                    OutputJson=ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(descriptor,Json)),ExpectedBytes=descriptor.FileSizeBytes,
                    StorageBindingId=binding.BindingId,StorageBindingFingerprint=binding.BindingFingerprint,CreatedAtUtc=ArtimationInvocationOutputRules.Microseconds(Now),
                    UploadNotAfterUtc=invocation.NotAfterUtc};
                admitted.RetainUntilUtc=admitted.CreatedAtUtc.AddDays(7);
                admitted.StorageObjectKey=$"test-output/{target:N}/{runId:N}/{invocationId:N}/{admitted.Id:N}";
                admitted.AdmissionFingerprint=ArtimationRecipeTestOutputRules.Admission(admitted);
                op.Db.Add(admitted);await op.CommitAsync(ct);
            }
        }
        // Provider I/O occurs after all live authority and tenant transaction fences are released.
        var pinned=await storage.OpenRegisteredAsync(target,admitted.StorageBindingId,admitted.StorageBindingFingerprint,ct);
        var started=await pinned.Storage.BeginAsync(new(target,admitted.Id,admitted.StorageObjectKey,admitted.ExpectedBytes,
            ArtimationRecipeTestOutputRules.Output(admitted).Sha256Hex,PartCount(admitted)),ct);
        if(string.IsNullOrWhiteSpace(started.ProviderSessionId)||started.ProviderSessionId.Length>512||started.ProviderSessionId.Any(char.IsControl)||
            Uri.TryCreate(started.ProviderSessionId,UriKind.Absolute,out _))throw Conflict();
        await using var final=await OpenAsync(request,target,runId,attempt,envelope,ct);
        var row=await RequireOutputAsync(final,invocationId,admitted.Id,ct);
        if(row.State=="Created"){row.ProviderSessionId=started.ProviderSessionId;row.State="Uploading";row.ConcurrencyToken=Guid.NewGuid();await final.CommitAsync(ct);}
        else if(row.ProviderSessionId!=started.ProviderSessionId)throw Conflict();
        return OutputState(row);
    }
    internal async Task<ArtimationInvocationOutputTransferState> ReadOutputAsync(HttpContext request,Guid target,Guid runId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,Guid invocation,Guid output,CancellationToken ct)
    {
        await using var op=await OpenAsync(request,target,runId,attempt,envelope,ct);
        var row=await RequireOutputAsync(op,invocation,output,ct);await op.RequireCurrentAsync(ct);return OutputState(row);
    }
    internal async Task<ArtifactObjectStoragePartDestination> AuthorizeOutputPartAsync(HttpContext request,Guid target,Guid runId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,Guid invocation,Guid output,int part,CancellationToken ct)
    {
        ArtimationRecipeTestOutput row;
        await using(var op=await OpenAsync(request,target,runId,attempt,envelope,ct))
        {
            row=await RequireOutputAsync(op,invocation,output,ct);
            if(row.State!="Uploading"||part<1||part>PartCount(row))throw Conflict();
            await op.RequireCurrentAsync(ct);
        }
        var pinned=await storage.OpenRegisteredAsync(target,row.StorageBindingId,row.StorageBindingFingerprint,ct);
        var destination=await pinned.Storage.AuthorizePartAsync(new(target,row.Id,row.ProviderSessionId!,row.StorageObjectKey,part,
            Math.Min(ArtimationRecipeTestOutputRules.PartSize,row.ExpectedBytes-(part-1L)*ArtimationRecipeTestOutputRules.PartSize)){
                MaximumExpiresAtUtc=row.UploadNotAfterUtc},ct);
        await using var final=await OpenAsync(request,target,runId,attempt,envelope,ct);
        var current=await RequireOutputAsync(final,invocation,output,ct);
        if(current.State!="Uploading"||destination.ExpiresAtUtc<=Now||destination.ExpiresAtUtc>row.UploadNotAfterUtc)throw Conflict();
        await final.RequireCurrentAsync(ct);return destination;
    }
    internal async Task<ArtimationInvocationOutputTransferState> RecordOutputPartAsync(HttpContext request,Guid target,Guid runId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,Guid invocation,Guid output,ArtimationInvocationOutputPartObservation part,CancellationToken ct)
    {
        await using var op=await OpenAsync(request,target,runId,attempt,envelope,ct);
        var row=await RequireOutputAsync(op,invocation,output,ct);
        ArtimationInvocationOutputRules.ValidatePart(ArtimationRecipeTestOutputRules.PartSize,part.PartNumber,part.FileSizeBytes,part.Sha256Hex,part.ProviderETag);
        if(row.State!="Uploading"||part.PartNumber>PartCount(row)||part.FileSizeBytes!=
            Math.Min(ArtimationRecipeTestOutputRules.PartSize,row.ExpectedBytes-(part.PartNumber-1L)*ArtimationRecipeTestOutputRules.PartSize))throw Conflict();
        var parts=ArtimationRecipeTestOutputRules.Parts(row);
        if(parts.SingleOrDefault(x=>x.PartNumber==part.PartNumber) is { } prior){if(prior!=part)throw Conflict();}
        else{row.PartsJson=ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(parts.Append(part).OrderBy(x=>x.PartNumber),Json));
            row.ConcurrencyToken=Guid.NewGuid();await op.CommitAsync(ct);}
        return OutputState(row);
    }
    internal async Task<ArtimationInvocationOutputTransferState> CompleteOutputAsync(HttpContext request,Guid target,Guid runId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,Guid invocation,Guid output,Guid token,CancellationToken ct)
    {
        ArtimationRecipeTestOutput row;
        await using(var op=await OpenAsync(request,target,runId,attempt,envelope,ct))
        {
            row=await RequireOutputAsync(op,invocation,output,ct);
            if(row.State=="Quarantined")return OutputState(row);
            if(token==Guid.Empty||row.ConcurrencyToken!=token||row.State is not ("Uploading" or "Completing"))throw Conflict();
            if(ArtimationRecipeTestOutputRules.Parts(row).Length!=PartCount(row))throw Conflict();
            if(row.State=="Uploading"){row.State="Completing";row.ConcurrencyToken=Guid.NewGuid();await op.CommitAsync(ct);}
            else await op.RequireCurrentAsync(ct);
        }
        var pinned=await storage.OpenRegisteredAsync(target,row.StorageBindingId,row.StorageBindingFingerprint,ct);
        var stored=await pinned.Storage.CompleteAsync(new(target,row.Id,row.ProviderSessionId!,row.StorageObjectKey,
            ArtimationRecipeTestOutputRules.Parts(row).Select(x=>new ArtifactObjectStorageCompletedPart(x.PartNumber,x.FileSizeBytes,x.Sha256Hex,x.ProviderETag)).ToArray()),ct);
        if(stored.StorageObjectKey!=row.StorageObjectKey||stored.Bytes!=row.ExpectedBytes||stored.Sha256!=ArtimationRecipeTestOutputRules.Output(row).Sha256Hex||
            stored.ObjectVersion is { } version&&(version.Length>512||version.Any(char.IsControl)||Uri.TryCreate(version,UriKind.Absolute,out _)))throw Conflict();
        await using var final=await OpenAsync(request,target,runId,attempt,envelope,ct);
        var current=await RequireOutputAsync(final,invocation,output,ct);
        if(current.State=="Quarantined")return OutputState(current);
        if(current.State!="Completing"||current.ConcurrencyToken!=row.ConcurrencyToken)throw Conflict();
        _=await storage.OpenRegisteredAsync(target,current.StorageBindingId,current.StorageBindingFingerprint,ct);
        current.ObjectVersion=stored.ObjectVersion;current.CompletedAtUtc=ArtimationInvocationOutputRules.Microseconds(Now);current.State="Quarantined";
        current.ReceiptFingerprint=ArtimationRecipeTestOutputRules.Receipt(current);current.ConcurrencyToken=Guid.NewGuid();
        final.Db.ArtimationAuditEvents.Add(new(){EventType="artimation.recipe.test_output_retained",ArtimationDefinitionId=final.Run.RecipeDefinitionId,
            UserId=final.Run.RequestedByUserId,ActorOrganizationId=target,TargetOrganizationId=target,AccessPath="DirectMember",OccurredAtUtc=Now,
            MetadataJson=JsonSerializer.Serialize(new{TestRunId=runId,InvocationId=invocation,current.Id,current.OutputKey,current.ExpectedBytes},Json)});
        await final.CommitAsync(ct);return OutputState(current);
    }
    private static async Task<ArtimationRecipeTestInvocation> RequireOutputInvocationAsync(Operation op,Guid id,CancellationToken ct)
    {
        var row=await op.Db.Set<ArtimationRecipeTestInvocation>().SingleOrDefaultAsync(x=>x.Id==id&&x.TestRunId==op.Run.Id&&x.AttemptId==op.Run.AttemptId,ct)??throw Denied();
        if(row.State!="Running"||row.NotAfterUtc<=Now||op.Run.CancellationRequested)throw Conflict();return row;
    }
    private static async Task<ArtimationRecipeTestOutput> RequireOutputAsync(Operation op,Guid invocation,Guid output,CancellationToken ct)
    {
        var action=await RequireOutputInvocationAsync(op,invocation,ct);
        var row=await op.Db.Set<ArtimationRecipeTestOutput>().SingleOrDefaultAsync(x=>x.Id==output&&x.InvocationId==invocation&&x.TestRunId==op.Run.Id&&x.TargetOrganizationId==op.Run.TargetOrganizationId,ct)??throw Denied();
        ArtimationRecipeTestOutputRules.Require(row);
        if(row.AttemptId!=op.Run.AttemptId||row.SnapshotId!=op.Run.SnapshotId||row.ClaimFingerprint!=op.Claim.Fingerprint||
            row.InputFingerprint!=action.InputFingerprint||row.UploadNotAfterUtc<=Now)throw Conflict();return row;
    }
    private async Task<ArtimationEvidenceOutputDescriptor> TestOutputDescriptorAsync(Operation op,ArtimationRecipeTestInvocation action,
        ArtimationInvocationOutputObservation observed,CancellationToken ct)
    {
        if(observed.FileSizeBytes is <1 or >ArtimationRecipeTestOutputRules.MaximumRunBytes||!ArtimationInvocationOutputRules.IsCanonicalHash(observed.Sha256Hex)||
            observed.ObservedAtUtc.Kind!=DateTimeKind.Utc||observed.ObservedAtUtc<action.StartedAtUtc||observed.ObservedAtUtc>Now)throw Conflict();
        string name;string content;
        if(action.ActionType=="browser.screenshot"&&observed.OutputKey=="file"){name=$"test-screenshot-{action.Id:N}.png";content="image/png";}
        else if(action.ActionType=="browser.extract-table"&&observed.OutputKey=="table"){name=$"test-table-{action.Id:N}.json";content="application/json";if(observed.FileSizeBytes>60000)throw Conflict();}
        else if(action.ActionType=="browser.download"&&observed.OutputKey=="file")
        {
            var declaration=WebRunnerDownloadRules.ParseInputs(action.InputsJson);
            WebRunnerDownloadRules.ValidateDeclaration(WebRunnerDownloadRules.ParsePolicy(op.Connection.Draft.MetadataJson),declaration);
            if(observed.FileSizeBytes>declaration.MaximumBytes)throw Conflict();name=declaration.FileName;content=declaration.ContentType;
        }
        else if(action.ActionType=="script.powershell")
        {
            var input=ArtimationPowerShellActionBindingRules.Parse(action.InputsJson);
            if(input.ScriptOwnerOrganizationId!=op.Run.TargetOrganizationId)throw Denied();
            var source=await new ArtimationScriptTenantService(op.Db,protector).GetVerifiedPublishedExecutionSourceAsync(input.ScriptOwnerOrganizationId,input.ScriptDefinitionId,input.ScriptVersionId,ct);
            var definition=source.Version.Outputs.SingleOrDefault(x=>x.Key==observed.OutputKey)??throw Conflict();
            name=WindowsPowerShellRunnerRules.OutputFileName(definition);content=definition.Kind=="file"?definition.ContentType!:"application/json";
        }
        else throw Conflict();
        _=ArtifactUploadValidator.CreatePlan(name,content,observed.FileSizeBytes,observed.Sha256Hex,ArtifactUploadLimits.Default);
        return new(observed.OutputKey,"CapturedFile",name,content,observed.FileSizeBytes,observed.Sha256Hex,true,
            ArtimationInvocationOutputRules.Microseconds(observed.ObservedAtUtc),"{}");
    }
    private static int PartCount(ArtimationRecipeTestOutput row)=>(int)((row.ExpectedBytes-1)/ArtimationRecipeTestOutputRules.PartSize+1);
    private static ArtimationInvocationOutputTransferState OutputState(ArtimationRecipeTestOutput row)=>new(row.Id,row.State,row.OutputKey,
        ArtimationRecipeTestOutputRules.PartSize,PartCount(row),row.UploadNotAfterUtc,row.ConcurrencyToken,
        row.ReceiptFingerprint is null?null:new(row.Id,row.ReceiptFingerprint),ArtimationRecipeTestOutputRules.Parts(row),ArtimationRecipeTestOutputRules.Output(row));
}