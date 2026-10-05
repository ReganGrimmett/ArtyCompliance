using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationRecipeTestRunnerService
{
    private async Task RequirePreparedAsync(Operation operation,IReadOnlyList<ArtimationNativeActionRequest> requests,CancellationToken ct)
    {
        var run=operation.Run;var payload=operation.Payload;var db=operation.Db;
        var references=ArtimationRecipeReferenceImageRules.Parse(payload.Draft.RecipeJson,payload.Plan);
        if(db.Database.IsNpgsql())foreach(var reference in references.OrderBy(x=>x.ImageVersionId))
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_reference_images WHERE \"Id\"={reference.ImageVersionId} FOR SHARE",ct);
        foreach(var reference in references) {
            var image=await db.ArtimationReferenceImages.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==reference.ImageVersionId&&x.OwnerOrganizationId==run.TargetOrganizationId&&
                x.RecipeDefinitionId==run.RecipeDefinitionId&&x.NodeId==reference.NodeId&&x.State=="Ready",ct)??throw Denied();
            var version=ArtimationReferenceImageTenantService.Version(image);
            if(version.Fingerprint!=reference.Fingerprint||version.Sha256Hex!=reference.Sha256)throw Denied();
        }
        foreach(var request in requests) {
            var row=await db.Set<ArtimationRecipeTestInvocation>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==request.InvocationId&&x.TestRunId==run.Id&&x.AttemptId==run.AttemptId,ct)??throw Denied();
            if(row.State!="Running"||row.ConcurrencyToken!=request.InvocationConcurrencyToken||ArtimationFingerprint.CanonicalizeJson(row.InputsJson)!=ArtimationFingerprint.CanonicalizeJson(request.InputsJson)||row.ActionType!=request.ActionType||
                row.ActionVersion!=request.ActionVersion||request.NotAfterUtc!=row.NotAfterUtc||!ArtimationNativePurposeRules.IsValid(request)||
                request.AuthoringTest?.TestRunId!=run.Id||request.AuthoringTest.SnapshotId!=run.SnapshotId||request.AuthoringTest.ScopeFingerprint!=payload.Scope.Fingerprint)throw Denied();
            if(request.PowerShell is not { } bound)continue;
            if(db.Database.IsNpgsql()) {
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_script_definitions WHERE \"Id\"={bound.ScriptDefinitionId} FOR SHARE",ct);
                var version=await db.ArtimationScriptVersions.FromSqlInterpolated($"SELECT * FROM artimation_script_versions WHERE \"Id\"={bound.ScriptVersionId} FOR SHARE").AsNoTracking().SingleAsync(ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_script_validation_snapshots WHERE \"Id\"={version.ValidationSnapshotId} FOR SHARE",ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_script_test_snapshots WHERE \"Id\"={version.TestSnapshotId} FOR SHARE",ct);
            }
            var source=await new ArtimationScriptTenantService(db,protector).RequireVerifiedPublishedBindingAsync(run.TargetOrganizationId,
                bound.ScriptDefinitionId,bound.ScriptVersionId,new UTF8Encoding(false,true).GetString(Convert.FromBase64String(bound.ScriptContentBase64)),ct);
            var inputs=ArtimationPowerShellActionBindingRules.Parse(request.InputsJson);
            var versionState=source.Version;
            static bool Same<T>(T left,T right)=>ArtimationFingerprint.ComputeObject(left!)==ArtimationFingerprint.ComputeObject(right!);
            if(bound.ScriptOwnerOrganizationId!=run.TargetOrganizationId||bound.ConnectionId!=payload.Connection.ConnectionId||bound.ConnectionVersionId!=payload.Connection.ConnectionVersionId||
                bound.ConnectionFingerprint!=payload.Connection.Fingerprint||bound.ScriptPublicationFingerprint!=versionState.PublicationFingerprint||
                bound.ScriptContentSha256!=versionState.ContentSha256||bound.RuntimeEngine!=versionState.RuntimeEngine||
                !Same(bound.Parameters,ArtimationPowerShellActionBindingRules.BindParameters(inputs,versionState.Parameters))||!Same(bound.Outputs,versionState.Outputs)||
                !Same(bound.RequiredModules,versionState.RequiredModules)||!Same(bound.RequiredRunnerCapabilities,versionState.RequiredRunnerCapabilities))throw Denied();
        }
    }
}