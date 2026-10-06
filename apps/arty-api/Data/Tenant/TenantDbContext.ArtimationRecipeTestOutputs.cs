using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Data.Tenant;
public partial class TenantDbContext
{
    private void EnforceArtimationRecipeTestOutputHistory()
    {
        foreach(var entry in ChangeTracker.Entries<ArtimationRecipeTestOutput>())
        {
            if(entry.State==EntityState.Deleted)throw ArtimationRecipeTestOutputRules.Invalid();
            if(entry.State is not (EntityState.Added or EntityState.Modified))continue;
            var row=entry.Entity;ArtimationRecipeTestOutputRules.Require(row);
            var run=Set<ArtimationRecipeTestRun>().AsNoTracking().SingleOrDefault(x=>x.Id==row.TestRunId);
            var invocation=Set<ArtimationRecipeTestInvocation>().AsNoTracking().SingleOrDefault(x=>x.Id==row.InvocationId);
            var claim=Set<ArtimationRecipeTestClaim>().AsNoTracking().SingleOrDefault(x=>x.TestRunId==row.TestRunId);
            if(run is null||invocation is null||claim is null||run.TargetOrganizationId!=row.TargetOrganizationId||
                run.SnapshotId!=row.SnapshotId||run.AttemptId!=row.AttemptId||run.State!="Running"||run.CancellationRequested||
                invocation.TestRunId!=row.TestRunId||invocation.AttemptId!=row.AttemptId||invocation.State!="Running"||
                invocation.InputFingerprint!=row.InputFingerprint||row.UploadNotAfterUtc!=invocation.NotAfterUtc||
                row.ClaimFingerprint!=ArtimationRecipeTestClaimRules.Compute(claim))throw ArtimationRecipeTestOutputRules.Invalid();
            if(entry.State==EntityState.Added)
            {
                if(row.State!="Created"||row.PartsJson!="[]"||row.ProviderSessionId is not null||row.CompletedAtUtc is not null||
                    row.ReceiptFingerprint is not null||row.ObjectVersion is not null)throw ArtimationRecipeTestOutputRules.Invalid();
                continue;
            }
            var old=entry.OriginalValues.GetValue<string>(nameof(row.State));
            if(old=="Quarantined"||!((old,row.State) is ("Created","Uploading") or ("Uploading","Uploading") or ("Uploading","Completing") or ("Completing","Quarantined")))
                throw ArtimationRecipeTestOutputRules.Invalid();
            foreach(var property in entry.Properties.Where(x=>x.IsModified))
                if(property.Metadata.Name is not ("State" or "PartsJson" or "ProviderSessionId" or "ObjectVersion" or "ReceiptFingerprint" or "CompletedAtUtc" or "ConcurrencyToken"))
                    throw ArtimationRecipeTestOutputRules.Invalid();
            if(row.ConcurrencyToken==entry.OriginalValues.GetValue<Guid>(nameof(row.ConcurrencyToken))||
                old!="Created"&&row.ProviderSessionId!=entry.OriginalValues.GetValue<string?>(nameof(row.ProviderSessionId)))throw ArtimationRecipeTestOutputRules.Invalid();
            var before=System.Text.Json.JsonSerializer.Deserialize<ArtimationInvocationOutputPartObservation[]>(entry.OriginalValues.GetValue<string>(nameof(row.PartsJson)),ArtimationRecipeTestOutputRules.Json)!;
            var parts=ArtimationRecipeTestOutputRules.Parts(row);
            if(before.Any(x=>!parts.Contains(x))||parts.Select(x=>x.PartNumber).Distinct().Count()!=parts.Length)throw ArtimationRecipeTestOutputRules.Invalid();
            var count=(row.ExpectedBytes-1)/ArtimationRecipeTestOutputRules.PartSize+1;
            foreach(var part in parts)
            {
                ArtimationInvocationOutputRules.ValidatePart(ArtimationRecipeTestOutputRules.PartSize,part.PartNumber,part.FileSizeBytes,part.Sha256Hex,part.ProviderETag);
                if(part.PartNumber>count||part.FileSizeBytes!=Math.Min(ArtimationRecipeTestOutputRules.PartSize,row.ExpectedBytes-(part.PartNumber-1L)*ArtimationRecipeTestOutputRules.PartSize))
                    throw ArtimationRecipeTestOutputRules.Invalid();
            }
            if(row.State is "Completing" or "Quarantined" && (parts.Length!=count||parts.Sum(x=>x.FileSizeBytes)!=row.ExpectedBytes))throw ArtimationRecipeTestOutputRules.Invalid();
        }
    }
}