using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Windows;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationRecipeTestRunnerService
{
    private async Task<ArtimationNativeActionRequest> BindAsync(Operation operation,
        Arty.Api.Data.Tenant.Entities.ArtimationRecipeTestInvocation invocation,CancellationToken ct)
    {
        var run=operation.Run;var payload=operation.Payload;var connection=operation.Connection;
        var purpose=Purpose(operation);
        var native=new ArtimationNativeActionRequest(invocation.Id,invocation.ConcurrencyToken,run.ExecutionId,run.AttemptId.Value,
            run.RunnerInstanceId.Value,run.TargetOrganizationId,run.TargetOrganizationId,null,run.RecipeDefinitionId,Guid.Empty,
            invocation.ActionType,invocation.ActionVersion,invocation.InputsJson,
            Math.Max(1,Math.Min(payload.TimeoutSeconds,(int)Math.Ceiling((invocation.NotAfterUtc-Now).TotalSeconds))),invocation.NotAfterUtc,
            connection.Descriptor.ApprovedHosts,connection.Descriptor.ApprovedFileRoots,connection.Descriptor.ApprovedRegistryRoots,AuthoringTest:purpose);
        if(connection.MicrosoftDirectory is { } directory)
            native=ArtimationMicrosoftDirectoryMetadata.Bind(native,directory,payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,
                payload.Connection.Fingerprint,purpose.AdmittedNotAfterUtc);
        if(!ArtimationNativePurposeRules.IsValid(native))throw Denied();
        if(native.ActionType=="browser.download") {
            var declaration=WebRunnerDownloadRules.ParseInputs(native.InputsJson);var policy=WebRunnerDownloadRules.ParsePolicy(connection.Draft.MetadataJson);
            WebRunnerDownloadRules.ValidateDeclaration(policy,declaration);
            var download=new WebRunnerDownloadExecutionBinding(WebRunnerDownloadRules.Capability,Now,native.NotAfterUtc,native.TimeoutSeconds,
                native.InvocationId,native.InvocationConcurrencyToken,native.ExecutionId,native.AttemptId,native.RunnerInstanceId,
                native.ActorOrganizationId,native.TargetOrganizationId,null,native.ArtimationDefinitionId,Guid.Empty,Guid.Empty,Guid.Empty,
                payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,payload.Connection.Fingerprint,policy.Fingerprint,
                ArtimationFingerprint.ComputeObject(JsonSerializer.Deserialize<JsonElement>(native.InputsJson)),declaration,native.AllowedHosts,"",purpose);
            download=download with{BindingFingerprint=WebRunnerDownloadRules.ComputeBindingFingerprint(download)};
            WebRunnerDownloadRules.ValidateBinding(download,native);native=native with{WebDownload=download};
        }
        if(native.ActionType=="script.powershell") {
            if(native.AllowedFileRoots.Count!=0||native.AllowedRegistryRoots.Count!=0)throw Conflict();
            var inputs=ArtimationPowerShellActionBindingRules.Parse(native.InputsJson);
            if(inputs.ScriptOwnerOrganizationId!=run.TargetOrganizationId)throw Denied();
            var db=operation.Db;
            if(db.Database.IsNpgsql()) {
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_script_definitions WHERE \"Id\"={inputs.ScriptDefinitionId} FOR SHARE",ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_script_versions WHERE \"Id\"={inputs.ScriptVersionId} FOR SHARE",ct);
                // Immutable approvals are independently verified by the existing protected-source reader below.
            }
            var source=await new ArtimationScriptTenantService(db,protector).GetVerifiedPublishedExecutionSourceAsync(run.TargetOrganizationId,
                inputs.ScriptDefinitionId,inputs.ScriptVersionId,ct);
            var recipe=await db.ArtimationDefinitions.AsNoTracking().SingleAsync(x=>x.Id==run.RecipeDefinitionId&&x.OwnerOrganizationId==run.TargetOrganizationId,ct);
            if(source.Version.OwnerOrganizationId!=run.TargetOrganizationId||source.Version.SourceType!=recipe.SourceType||
                source.Version.ScriptDefinitionId!=inputs.ScriptDefinitionId||source.Version.ScriptVersionId!=inputs.ScriptVersionId)throw Denied();
            var parameters=ArtimationPowerShellActionBindingRules.BindParameters(inputs,source.Version.Parameters);
            var bytes=Encoding.UTF8.GetBytes(source.Content);var hash=Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            if(hash!=source.Version.ContentSha256)throw Denied();
            var environment=new List<WindowsPowerShellEnvironmentVariable>();
            if(!string.IsNullOrWhiteSpace(connection.Draft.CredentialReference)) {
                var value=await secrets.ResolveAsync(connection.Draft.CredentialReference,ct);
                if(string.IsNullOrEmpty(value))throw new ArtimationJobTenantException(503,"artimation.recipe.test.credential_unavailable","Recipe test credential authority is unavailable.");
                environment.Add(new("ARTY_SECRET_CREDENTIAL",value,true));
            }
            native=native with{PowerShell=new(payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,payload.Connection.Fingerprint,
                run.TargetOrganizationId,source.Version.ScriptDefinitionId,source.Version.ScriptVersionId,source.Version.PublicationFingerprint,
                Convert.ToBase64String(bytes),source.Version.ContentSha256,source.Version.RuntimeEngine,parameters,source.Version.Outputs,
                source.Version.RequiredModules,source.Version.RequiredRunnerCapabilities,environment)};
        }
        await operation.RequireCurrentAsync(ct);if(!ArtimationNativePurposeRules.IsValid(native))throw Denied();return native;
    }
    private static ArtimationRecipeAuthoringTestBinding Purpose(Operation operation) {
        var run=operation.Run;var payload=operation.Payload;
        return new ArtimationRecipeAuthoringTestBinding(run.Id,run.SnapshotId,run.RecipeDefinitionId,run.ExecutionId,
            run.AttemptId!.Value,run.RunnerInstanceId!.Value,run.TargetOrganizationId,run.RequestedByUserId,payload.DraftFingerprint,
            payload.Scope.Fingerprint,payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,payload.Connection.Fingerprint,run.AdmittedNotAfterUtc);
    }
}