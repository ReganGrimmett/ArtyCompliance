using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationInvocationJournalTenantService
{
    // Called only inside the original owned success mutation. These immutable
    // records are historical lookup evidence, never new storage-I/O credentials.
    private async Task RequireStagedOutputsAsync(TenantDbContext db,Authority authority,
        ArtimationActionInvocation invocation,string outputs,CancellationToken ct)
    {
        if(!ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter(invocation.ActionType, invocation.ActionVersion)) return;
        try
        {
            if (!invocation.AdmittedNotAfterUtc.HasValue || invocation.AdmittedNotAfterUtc.Value <= UtcNow) throw InvalidStagedOutput();
            using var document=JsonDocument.Parse(outputs);
            var root=document.RootElement;
            var keyed=new Dictionary<string,JsonElement>(StringComparer.Ordinal);
            if(invocation.ActionType=="script.powershell")
            {
                foreach(var value in root.GetProperty("outputs").EnumerateArray())
                    if(!keyed.TryAdd(value.GetProperty("key").GetString()!,value)) throw InvalidStagedOutput();
            }
            else {var key=invocation.ActionType=="browser.extract-table"?"table":"file";keyed.Add(key,root.GetProperty(key));}
            if(keyed.Count is <1 or >64) throw InvalidStagedOutput();
            string? policyFingerprint=null; string? declaredFingerprint=null;
            HashSet<string>? declared=null;
            JsonElement scriptPolicy=default;
            foreach(var item in keyed)
            {
                var reference=new ArtimationInvocationOutputReceiptReference(item.Value.GetProperty("stageId").GetGuid(),
                    item.Value.GetProperty("receiptFingerprint").GetString()!);
                var historical=await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(db,authority.Binding.TargetOrganizationId,reference,ct);
                var admission=historical.Admission;
                if(admission.Output.OutputKey!=item.Key || admission.JobId!=authority.Job.Id || admission.AttemptId!=authority.Attempt.Id ||
                    admission.InvocationId!=invocation.Id || admission.AdmissionInvocationToken!=invocation.ConcurrencyToken ||
                    admission.ExecutionBindingId!=authority.Binding.Id || admission.ExecutionId!=authority.Binding.ExecutionId ||
                    admission.RunnerInstanceId!=authority.Lease.RunnerInstanceId || admission.WorkloadBindingId!=authority.Attempt.WorkloadBindingId ||
                    admission.WorkloadIdentityFingerprint!=authority.Attempt.WorkloadIdentityFingerprint ||
                    admission.LeaseFingerprint!=ArtimationInvocationOutputRules.LeaseFingerprint(authority.Lease) ||
                    admission.RunnerApplicationVersion!=authority.Attempt.RunnerApplicationVersion || admission.RunnerBuildSha256!=authority.Attempt.RunnerBuildSha256 ||
                    admission.InvocationKey!=invocation.InvocationKey || admission.FramePath!=invocation.FramePath || admission.NodeId!=invocation.NodeId ||
                    admission.ActionType!=invocation.ActionType || admission.ActionVersion!=invocation.ActionVersion ||
                    admission.InputFingerprint!=invocation.InputFingerprint || admission.PlanFingerprint!=invocation.PlanFingerprint ||
                    admission.BindingFingerprint!=authority.Binding.BindingFingerprint || historical.Object.VerifiedAtUtc>admission.ExpiresAtUtc)
                    throw InvalidStagedOutput();
                var reservation=await db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleOrDefaultAsync(value=>
                    value.TargetOrganizationId==admission.TargetOrganizationId && value.InvocationOutputStageId==admission.StageId,ct) ?? throw InvalidStagedOutput();
                if(reservation.State!=ArtifactStorageQuotaReservationStates.Reserved || reservation.OwnerKind!=ArtifactStorageQuotaOwnerKinds.InvocationStage ||
                    reservation.OwnerId!=admission.StageId || reservation.OwnerResourceId!=invocation.Id || reservation.OperationId!=admission.UploadOperationId)
                    throw InvalidStagedOutput();
                var stage=await db.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(value=>value.Id==admission.StageId,ct);
                _=ArtifactPinnedStorageTransferIdentity.FromStage(stage,reservation);
                using var policy=JsonDocument.Parse(admission.Output.SourceMetadataJson);
                var metadata=policy.RootElement;
                var fingerprint=metadata.GetProperty("PolicyFingerprint").GetString()!;
                var slots=metadata.GetProperty("DeclaredSlots");
                var slotsHash=ArtimationInvocationRules.Hash(ArtimationInvocationRules.CanonicalObject(JsonSerializer.Serialize(new{slots}),65536));
                if(metadata.GetProperty("PolicyVersion").GetInt32()!=1 || metadata.GetProperty("ActionType").GetString()!=invocation.ActionType ||
                    metadata.GetProperty("NodeId").GetString()!=invocation.NodeId || !ArtimationInvocationOutputRules.IsCanonicalHash(fingerprint) ||
                    policyFingerprint is not null && policyFingerprint!=fingerprint || declaredFingerprint is not null && declaredFingerprint!=slotsHash)
                    throw InvalidStagedOutput();
                policyFingerprint=fingerprint;declaredFingerprint=slotsHash;
                var declarations=slots.EnumerateArray().ToArray();
                if(declarations.Length is <1 or >64 || declarations.Select(value=>value.GetProperty("Key").GetString()).Distinct(StringComparer.Ordinal).Count()!=declarations.Length)
                    throw InvalidStagedOutput();
                declared ??= declarations.Select(value=>value.GetProperty("Key").GetString()!).ToHashSet(StringComparer.Ordinal);
                var slot=declarations.Single(value=>value.GetProperty("Key").GetString()==item.Key);
                if(slot.GetProperty("Kind").GetString()!=admission.Output.Kind || slot.GetProperty("FileName").GetString()!=admission.Output.FileName ||
                    slot.GetProperty("ContentType").GetString()!=admission.Output.ContentType || slot.GetProperty("IsPrimary").GetBoolean()!=admission.Output.IsPrimary ||
                    slot.GetProperty("MaximumBytes").GetInt64()<admission.Output.FileSizeBytes) throw InvalidStagedOutput();
                if(invocation.ActionType=="browser.extract-table")
                {
                    var table=JsonNode.Parse(item.Value.GetRawText()) as JsonObject ?? throw InvalidStagedOutput();
                    table.Remove("stageId");table.Remove("receiptFingerprint");
                    var bytes=Encoding.UTF8.GetBytes(ArtimationInvocationRules.CanonicalObject(table.ToJsonString(),60000));
                    if(bytes.LongLength!=admission.Output.FileSizeBytes || ArtimationInvocationRules.Hash(Encoding.UTF8.GetString(bytes))!=admission.Output.Sha256Hex)
                        throw InvalidStagedOutput();
                }
                else RequireOutputMetadata(item.Value,admission.Output);
                if(invocation.ActionType=="script.powershell")
                {
                    scriptPolicy=metadata.GetProperty("Script").Clone();
                    RequireScriptIdentity(root,scriptPolicy,invocation,authority);
                    var manifest=root.GetProperty("manifest").GetProperty("outputs").EnumerateArray().ToArray();
                    if(manifest.Length!=keyed.Count || manifest.Select(value=>value.GetProperty("key").GetString()).Distinct(StringComparer.Ordinal).Count()!=manifest.Length) throw InvalidStagedOutput();
                    var observed=manifest.Single(value=>value.GetProperty("key").GetString()==item.Key);
                    RequireOutputMetadata(observed,admission.Output);
                    var nativeDeclaration=scriptPolicy.GetProperty("Outputs").EnumerateArray().Single(value=>value.GetProperty("Key").GetString()==item.Key);
                    if(observed.GetProperty("kind").GetString()!=nativeDeclaration.GetProperty("Kind").GetString() ||
                        item.Value.GetProperty("kind").GetString()!=nativeDeclaration.GetProperty("Kind").GetString()) throw InvalidStagedOutput();
                }
            }
            if(declared is null || !declared.SetEquals(keyed.Keys)) throw InvalidStagedOutput();
        }
        catch(OperationCanceledException){throw;}
        catch(ArtimationJobTenantException){throw;}
        catch(Exception error) when(error is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or ArgumentException or
            ArtimationInvocationOutputValidationException or ArtimationEvidenceValidationException or ArtifactObjectStorageUnavailableException)
        {throw InvalidStagedOutput();}
    }
    private static void RequireOutputMetadata(JsonElement value,ArtimationEvidenceOutputDescriptor output)
    {
        if(value.GetProperty("fileName").GetString()!=output.FileName || value.GetProperty("contentType").GetString()!=output.ContentType ||
            value.GetProperty("bytes").GetInt64()!=output.FileSizeBytes || value.GetProperty("sha256").GetString()!=output.Sha256Hex) throw InvalidStagedOutput();
    }
    private static void RequireScriptIdentity(JsonElement root,JsonElement policy,ArtimationActionInvocation invocation,Authority authority)
    {
        using var inputs=JsonDocument.Parse(invocation.InputsJson!);
        var script=root.GetProperty("script"); var connection=root.GetProperty("connection");var runner=root.GetProperty("runner");
        if(script.GetProperty("ownerOrganizationId").GetGuid()!=policy.GetProperty("OwnerOrganizationId").GetGuid() ||
            script.GetProperty("definitionId").GetGuid()!=policy.GetProperty("ScriptDefinitionId").GetGuid() ||
            script.GetProperty("versionId").GetGuid()!=policy.GetProperty("ScriptVersionId").GetGuid() ||
            script.GetProperty("publicationFingerprint").GetString()!=policy.GetProperty("PublicationFingerprint").GetString() ||
            script.GetProperty("contentSha256").GetString()!=policy.GetProperty("ContentSha256").GetString() ||
            script.GetProperty("ownerOrganizationId").GetGuid()!=inputs.RootElement.GetProperty("scriptOwnerOrganizationId").GetGuid() ||
            script.GetProperty("definitionId").GetGuid()!=inputs.RootElement.GetProperty("scriptDefinitionId").GetGuid() ||
            script.GetProperty("versionId").GetGuid()!=inputs.RootElement.GetProperty("scriptVersionId").GetGuid() ||
            connection.GetProperty("id").GetGuid()!=authority.Binding.ConnectionId || connection.GetProperty("versionId").GetGuid()!=authority.Binding.ConnectionVersionId ||
            connection.GetProperty("fingerprint").GetString()!=authority.Binding.ConnectionFingerprint || runner.GetProperty("instanceId").GetGuid()!=authority.Lease.RunnerInstanceId)
            throw InvalidStagedOutput();
    }
    private static ArtimationJobTenantException InvalidStagedOutput()=>Conflict("output_staging.invalid","Successful captured outputs require exact original quarantined receipts and the complete immutable declared output set.");
}