using Arty.Api.Services.Artimation;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Data.Tenant.Artimation;
public sealed partial class ArtimationRecipeTestRunTenantService
{
    private async Task<IReadOnlyList<ArtimationRecipeTestOutputState>> TestOutputsAsync(ArtimationRecipeTestRun run,CancellationToken ct)
    {
        var rows=await db.Set<ArtimationRecipeTestOutput>().AsNoTracking().Where(x=>x.TestRunId==run.Id&&
            x.TargetOrganizationId==run.TargetOrganizationId&&x.State=="Quarantined"&&x.RetainUntilUtc>Now)
            .OrderBy(x=>x.CreatedAtUtc).Take(64).ToArrayAsync(ct);
        var claim=rows.Length==0?null:await db.Set<ArtimationRecipeTestClaim>().AsNoTracking().SingleOrDefaultAsync(x=>x.TestRunId==run.Id&&x.TargetOrganizationId==run.TargetOrganizationId,ct);
        if(rows.Length>0&&(claim is null||claim.Fingerprint!=ArtimationRecipeTestClaimRules.Compute(claim)))throw Invalid();
        var result=new List<ArtimationRecipeTestOutputState>();
        foreach(var row in rows)
        {
            var invocation=await db.Set<ArtimationRecipeTestInvocation>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==row.InvocationId&&
                x.TestRunId==run.Id&&x.AttemptId==row.AttemptId&&x.State=="Succeeded",ct);
            if(invocation is null)continue;
            if(row.ClaimFingerprint!=claim!.Fingerprint)throw Invalid();
            RequireTestOutput(run,invocation,row);
            var descriptor=ArtimationRecipeTestOutputRules.Output(row);
            result.Add(new(row.Id,run.Id,run.TargetOrganizationId,run.RecipeDefinitionId,invocation.Id,invocation.NodeId,
                row.OutputKey,descriptor.FileName,descriptor.ContentType,descriptor.FileSizeBytes,descriptor.Sha256Hex,descriptor.ObservedAtUtc,row.RetainUntilUtc));
        }
        return result.Count==0?Array.Empty<ArtimationRecipeTestOutputState>():result;
    }
    public async Task<ArtifactObjectStorageDownloadAuthorization> DownloadTestOutputAsync(Guid owner,Guid recipe,Guid runId,Guid outputId,
        ActiveSecurityContext current,IArtifactObjectStorageBindingSessionFactory storage,CancellationToken ct=default)
    {
        _=ArtimationRecipeWorkspaceAuthority.RequireOwner(current,owner,P.Automation.View);
        var state=await GetAsync(owner,recipe,runId,current,ct);
        if(state.Outputs?.Any(x=>x.Id==outputId)!=true)throw new ArtimationNotFoundException("Test output is unavailable or expired.");
        var row=await db.Set<ArtimationRecipeTestOutput>().AsNoTracking().SingleAsync(x=>x.Id==outputId&&x.TargetOrganizationId==owner&&x.TestRunId==runId,ct);
        var binding=await storage.OpenRegisteredAsync(owner,row.StorageBindingId,row.StorageBindingFingerprint,ct);
        if(binding.OrganizationId!=owner||binding.BindingId!=row.StorageBindingId||binding.BindingFingerprint!=row.StorageBindingFingerprint)throw Invalid();
        var output=ArtimationRecipeTestOutputRules.Output(row);
        var remaining=row.RetainUntilUtc-Now;
        if(remaining<=TimeSpan.Zero)throw new ArtimationNotFoundException("Test output expired.");
        var destination=await binding.Storage.AuthorizeDownloadAsync(new(owner,row.StorageObjectKey,output.FileName,output.ContentType,
            output.FileSizeBytes,output.Sha256Hex,remaining<TimeSpan.FromMinutes(5)?remaining:TimeSpan.FromMinutes(5)),ct);
        if(destination.ExpiresAtUtc>row.RetainUntilUtc||destination.ExpiresAtUtc<=Now)throw Invalid();
        var actor=ArtimationRecipeWorkspaceAuthority.RequireOwner(current,owner,P.Automation.View);
        var run=await OwnedAsync(owner,recipe,runId,ct);
        Audit(run,actor,"artimation.recipe.test_output_download_authorized",new{run.Id,OutputId=outputId});
        await db.SaveChangesAsync(ct);
        return destination;
    }
    private static void RequireTestOutput(ArtimationRecipeTestRun run,ArtimationRecipeTestInvocation invocation,ArtimationRecipeTestOutput row)
    {
        ArtimationRecipeTestOutputRules.Require(row);
        if(row.SnapshotId!=run.SnapshotId||row.AttemptId!=run.AttemptId||row.InputFingerprint!=invocation.InputFingerprint||
            invocation.OutputsJson is null||row.ReceiptFingerprint is null)throw Invalid();
        using var json=JsonDocument.Parse(invocation.OutputsJson);
        var values=invocation.ActionType=="script.powershell"?json.RootElement.GetProperty("outputs").EnumerateArray().ToArray():
            new[]{json.RootElement.GetProperty(row.OutputKey)};
        var matches=values.Where(value=>value.TryGetProperty("testCapture",out var seal)&&seal.TryGetProperty("testOutputId",out var id)&&
            id.TryGetGuid(out var parsed)&&parsed==row.Id).ToArray();
        if(matches.Length!=1)throw Invalid();
        var capture=matches[0].GetProperty("testCapture").Deserialize<ArtimationRecipeTestCaptureRules.Capture>(Json)??throw Invalid();
        if(capture.TestRunId!=run.Id||capture.SnapshotId!=run.SnapshotId||capture.InvocationId!=invocation.Id||capture.OutputKey!=row.OutputKey||
            capture.Bytes!=row.ExpectedBytes||capture.Sha256!=ArtimationRecipeTestOutputRules.Output(row).Sha256Hex||capture.TestOutputReceipt!=row.ReceiptFingerprint||ArtimationInvocationOutputRules.Microseconds(capture.ObservedAtUtc)!=ArtimationRecipeTestOutputRules.Output(row).ObservedAtUtc)throw Invalid();
        if(invocation.OutcomeFingerprint!=ArtimationInvocationRules.OutcomeFingerprint(true,ArtimationInvocationRules.CanonicalObject(invocation.OutputsJson,65536),null,null))throw Invalid();
    }
}