using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Windows;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

internal sealed record ArtimationInvocationOutputSlot(string Key, string Kind, string FileName,
    string ContentType, bool IsPrimary, long MaximumBytes);

internal sealed class ArtimationInvocationOutputPolicy : IAsyncDisposable
{
    internal ArtimationActionInvocation Invocation { get; }
    internal DateTime Deadline { get; }
    internal string Fingerprint { get; }
    internal IReadOnlyList<ArtimationInvocationOutputSlot> Slots { get; }
    private readonly ArtimationPublishedOutputPolicyLease? _script;
    private ArtimationInvocationOutputPolicy(ArtimationActionInvocation invocation, DateTime deadline,
        string fingerprint, IReadOnlyList<ArtimationInvocationOutputSlot> slots, ArtimationPublishedOutputPolicyLease? script)
    { Invocation = invocation; Deadline = deadline; Fingerprint = fingerprint; Slots = slots; _script = script; }

    internal static async Task<ArtimationInvocationOutputPolicy> AcquireAsync(ArtimationRunnerLeaseOperationScope operation,
        Guid invocationId, IArtimationConnectionExecutionAuthority connections, IArtimationPublishedOutputPolicySource scripts,
        CancellationToken ct)
    {
        var db = operation.Db; var job = operation.Job; var binding = job.ExecutionBinding;
        var invocation = await db.ArtimationActionInvocations.FromSqlInterpolated(
            $"SELECT * FROM artimation_action_invocations WHERE \"Id\"={invocationId} AND \"JobId\"={job.Id} AND \"AttemptId\"={operation.Attempt.Id} FOR UPDATE")
            .SingleOrDefaultAsync(ct) ?? throw Denied();
        if (invocation.State != ArtimationInvocationStates.Running || invocation.CompletedAtUtc.HasValue ||
            invocation.InputsJson is null || invocation.InputFingerprint != ArtimationInvocationRules.Hash(
                ArtimationInvocationRules.CanonicalObject(invocation.InputsJson, 1048576)) ||
            invocation.PlanFingerprint != binding.ExecutablePlanFingerprint || binding.ExecutablePlanJson is null)
            throw Denied();
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(binding.ExecutablePlanJson,
            binding.ExecutablePlanFingerprint!, binding.RunnerType, binding.ServiceType);
        var runtime = ArtimationRuntimeContextRules.Restore(plan, job.SchedulingContractVersion,
            job.SchedulingLimitsJson, job.InitialVariablesJson, job.ExecutionContractFingerprint, job.RuntimeContextFingerprint);
        var node = plan.Nodes.SingleOrDefault(value => value.Id == invocation.NodeId && value.Type == ArtimationWorkflowNodeTypes.Action)
            ?? throw Denied();
        using var config = JsonDocument.Parse(node.ConfigurationJson);
        if (config.RootElement.GetProperty("actionType").GetString() != invocation.ActionType ||
            config.RootElement.GetProperty("actionVersion").GetInt32() != invocation.ActionVersion ||
            !ArtimationWorkflowActionCatalog.TryGet(invocation.ActionType, invocation.ActionVersion, out var descriptor) || descriptor is null)
            throw Denied();
        var timeout = config.RootElement.TryGetProperty("timeoutSeconds", out var configured)
            ? configured.GetInt32() : Math.Min(descriptor.MaximumTimeoutSeconds, runtime.Limits.MaximumExecutionSeconds);
        if (!invocation.AdmittedNotAfterUtc.HasValue || invocation.AdmittedNotAfterUtc.Value.Kind != DateTimeKind.Utc) throw Denied();
        var deadline = new[] { operation.Attempt.LeaseExpiresAtUtc, invocation.AdmittedNotAfterUtc.Value, invocation.StartedAtUtc.AddSeconds(timeout),
            job.StartedAtUtc!.Value.AddSeconds(runtime.Limits.MaximumExecutionSeconds), operation.Attempt.StartedAtUtc!.Value.AddSeconds(job.TimeoutSeconds) }.Min();
        if (timeout < 1 || timeout > descriptor.MaximumTimeoutSeconds || deadline <= DateTime.UtcNow) throw Denied();
        var connection = await connections.RequireAsync(db, operation.Target, binding.ConnectionId,
            binding.ConnectionVersionId, binding.ConnectionFingerprint, ct);
        var request = new ArtimationNativeActionRequest(invocation.Id, invocation.ConcurrencyToken, binding.ExecutionId,
            operation.Attempt.Id, operation.Lease.RunnerInstanceId, binding.ActorOrganizationId, operation.Target,
            binding.AssessmentId, binding.ArtimationDefinitionId, binding.ArtimationVersionId, invocation.ActionType,
            invocation.ActionVersion, invocation.InputsJson, timeout, deadline, connection.Draft.ApprovedHosts,
            connection.Draft.ApprovedFileRoots, connection.Draft.ApprovedRegistryRoots);
        ArtimationPublishedOutputPolicyLease? script = null;
        try
        {
            IReadOnlyList<ArtimationInvocationOutputSlot> slots;
            string fingerprint;
            if (invocation.ActionType == "script.powershell")
            {
                script = await scripts.AcquireOutputPolicyAsync(db, operation.Target, operation.Lease, request, ct);
                var version = script.Policy;
                slots = version.Outputs.Select(output => new ArtimationInvocationOutputSlot(output.Key,
                    output.Kind == ArtimationScriptOutputKinds.File ? ArtimationEvidenceOutputKinds.CapturedFile : ArtimationEvidenceOutputKinds.Structured,
                    WindowsPowerShellRunnerRules.OutputFileName(output),
                    output.Kind == ArtimationScriptOutputKinds.File ? output.ContentType! : "application/json",
                    output.IsPrimary, WindowsPowerShellRunnerRules.MaximumCapturedOutputBytes)).ToArray();
                fingerprint = ArtimationFingerprint.ComputeObject(new { version.ScriptDefinitionId, version.ScriptVersionId,
                    version.PublicationFingerprint, version.ContractFingerprint, version.Outputs });
            }
            else
            {
                using var inputs = JsonDocument.Parse(invocation.InputsJson);
                if (invocation.ActionType == "browser.screenshot")
                    slots = [new("file", ArtimationEvidenceOutputKinds.CapturedFile,
                        $"arty-screenshot-{invocation.InvocationKey[..24]}.png", "image/png", true, WebRunnerDownloadRules.MaximumFileBytes)];
                else if (invocation.ActionType == "browser.download")
                {
                    var declaration = WebRunnerDownloadRules.ParseInputs(invocation.InputsJson);
                    var downloadPolicy = WebRunnerDownloadRules.ParsePolicy(connection.Draft.MetadataJson);
                    WebRunnerDownloadRules.ValidateDeclaration(downloadPolicy, declaration);
                    slots = [new("file", ArtimationEvidenceOutputKinds.CapturedFile, declaration.FileName,
                        declaration.ContentType, true, declaration.MaximumBytes)];
                }
                else if (invocation.ActionType == "browser.extract-table")
                    slots = [new("table", ArtimationEvidenceOutputKinds.Structured,
                        $"arty-table-{invocation.InvocationKey[..24]}.json", "application/json", true, 60000)];
                else throw Denied();
                fingerprint = ArtimationFingerprint.ComputeObject(new { descriptor.ActionType, descriptor.Version,
                    invocation.InputFingerprint, binding.ConnectionFingerprint, Slots = slots });
            }
            var result = new ArtimationInvocationOutputPolicy(invocation, deadline, fingerprint, slots, script);
            script = null; return result;
        }
        finally { if (script is not null) await script.DisposeAsync(); }
    }

    internal async Task RequireCurrentAsync(ArtimationRunnerLeaseOperationScope operation, CancellationToken ct)
    {
        if (_script is not null)
        { _script.RequireHeld(); await operation.RequireCurrentForDeliveryAsync(_script.Policy.OwnerOrganizationId, ct); _script.RequireHeld(); }
        else await operation.RequireCurrentAsync(true, true, ct);
        if (Deadline <= DateTime.UtcNow) throw Denied();
    }
    internal ArtimationEvidenceOutputDescriptor Observe(ArtimationInvocationOutputObservation value)
    {
        var slot = Slots.SingleOrDefault(item => item.Key == value.OutputKey) ?? throw Denied();
        if (value.FileSizeBytes <= 0 || value.FileSizeBytes > slot.MaximumBytes ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(value.Sha256Hex) || value.ObservedAtUtc.Kind != DateTimeKind.Utc ||
            value.ObservedAtUtc < Invocation.StartedAtUtc || value.ObservedAtUtc > DateTime.UtcNow) throw Denied();
        var descriptor = new ArtimationEvidenceOutputDescriptor(slot.Key, slot.Kind, slot.FileName, slot.ContentType, value.FileSizeBytes, value.Sha256Hex,
            slot.IsPrimary, ArtimationInvocationOutputRules.Microseconds(value.ObservedAtUtc),
            JsonSerializer.Serialize(new { PolicyVersion = 1, PolicyFingerprint = Fingerprint, Invocation.ActionType, Invocation.NodeId, DeclaredSlots = Slots,
                Script = _script is null ? null : new { _script.Policy.OwnerOrganizationId, _script.Policy.ScriptDefinitionId,
                    _script.Policy.ScriptVersionId, _script.Policy.PublicationFingerprint, _script.Policy.ContentSha256, _script.Policy.Outputs } }));
        return ArtimationEvidenceRules.NormalizeOutputs([descriptor with { IsPrimary = true }])[0] with { IsPrimary = slot.IsPrimary };
    }
    public ValueTask DisposeAsync() => _script?.DisposeAsync() ?? ValueTask.CompletedTask;
    private static ArtimationRunnerWorkloadException Denied() => ArtimationRunnerLeaseOperationAuthority.Denied();
}