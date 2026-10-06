using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
namespace Arty.Api.Data.Tenant.Artimation;
internal static class ArtimationRecipeTestOutputRules
{
    internal const int PartSize = 8 * 1024 * 1024;
    internal const long MaximumRunBytes = 100 * 1024 * 1024;
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal static ArtimationEvidenceOutputDescriptor Output(ArtimationRecipeTestOutput row) =>
        JsonSerializer.Deserialize<ArtimationEvidenceOutputDescriptor>(row.OutputJson,Json) ?? throw Invalid();
    internal static ArtimationInvocationOutputPartObservation[] Parts(ArtimationRecipeTestOutput row) =>
        JsonSerializer.Deserialize<ArtimationInvocationOutputPartObservation[]>(row.PartsJson,Json) ?? throw Invalid();
    internal static string Admission(ArtimationRecipeTestOutput row) => ArtimationFingerprint.ComputeObject(new {
        Purpose="RecipeAuthoringTestOutput",row.Id,row.TargetOrganizationId,row.TestRunId,row.InvocationId,row.AttemptId,row.SnapshotId,
        row.ClaimFingerprint,row.InputFingerprint,row.OutputKey,OutputJson=ArtimationFingerprint.CanonicalizeJson(row.OutputJson),row.ExpectedBytes,row.StorageBindingId,
        row.StorageBindingFingerprint,row.StorageObjectKey,row.CreatedAtUtc,row.UploadNotAfterUtc,row.RetainUntilUtc});
    internal static string Receipt(ArtimationRecipeTestOutput row) => ArtimationFingerprint.ComputeObject(new {
        Purpose="RecipeAuthoringTestOutput",row.AdmissionFingerprint,row.StorageObjectKey,row.ObjectVersion,
        row.ExpectedBytes,Output(row).Sha256Hex,PartsJson=ArtimationFingerprint.CanonicalizeJson(row.PartsJson),row.CompletedAtUtc});
    internal static void Require(ArtimationRecipeTestOutput row)
    {
        var output=Output(row);
        if(new[]{row.Id,row.TargetOrganizationId,row.TestRunId,row.InvocationId,row.AttemptId,row.SnapshotId,row.StorageBindingId}.Any(x=>x==Guid.Empty) ||
            new[]{row.ClaimFingerprint,row.InputFingerprint,row.StorageBindingFingerprint,row.AdmissionFingerprint,output.Sha256Hex}.Any(x=>!ArtimationInvocationOutputRules.IsCanonicalHash(x)) ||
            row.AdmissionFingerprint!=Admission(row)||row.OutputKey!=output.OutputKey||row.ExpectedBytes!=output.FileSizeBytes||
            row.ExpectedBytes is <1 or >MaximumRunBytes || row.CreatedAtUtc.Kind!=DateTimeKind.Utc ||
            row.UploadNotAfterUtc<=row.CreatedAtUtc||row.RetainUntilUtc!=row.CreatedAtUtc.AddDays(7) ||
            row.StorageObjectKey!=$"test-output/{row.TargetOrganizationId:N}/{row.TestRunId:N}/{row.InvocationId:N}/{row.Id:N}" ||
            row.State is not ("Created" or "Uploading" or "Completing" or "Quarantined") ||
            row.State=="Quarantined"&&(row.CompletedAtUtc is null||row.ReceiptFingerprint!=Receipt(row)))throw Invalid();
        _=Arty.Application.Artifacts.ArtifactUploadValidator.CreatePlan(output.FileName,output.ContentType,output.FileSizeBytes,
            output.Sha256Hex,Arty.Application.Artifacts.ArtifactUploadLimits.Default);
    }
    internal static InvalidOperationException Invalid()=>new("Recipe test output requires immutable test, invocation, storage and integrity provenance.");
}