using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>
/// Historical tenant provenance only. This reader does not grant current workload, lease,
/// source, quota or storage I/O authority. The later live operation coordinator must supply those.
/// A matching object-row integrity seal cannot prove that any provider validated or stored bytes.
/// </summary>
internal static class ArtimationInvocationOutputStageReader
{
    internal static ArtimationInvocationOutputStage Create(ArtimationInvocationOutputAdmission value)
    {
        var admission = ArtimationInvocationOutputRules.Normalize(value);
        return new()
        {
            Id = admission.StageId, UploadOperationId = admission.UploadOperationId,
            TargetOrganizationId = admission.TargetOrganizationId, ExecutionBindingId = admission.ExecutionBindingId,
            ExecutionId = admission.ExecutionId, JobId = admission.JobId, AttemptId = admission.AttemptId,
            InvocationId = admission.InvocationId, RunnerInstanceId = admission.RunnerInstanceId,
            WorkloadBindingId = admission.WorkloadBindingId, WorkloadIdentityFingerprint = admission.WorkloadIdentityFingerprint,
            StorageBindingId = admission.StorageBindingId, StorageBindingFingerprint = admission.StorageBindingFingerprint,
            OutputKey = admission.Output.OutputKey, ExpectedBytes = admission.Output.FileSizeBytes, PartSizeBytes = admission.PartSizeBytes, PartCount = admission.PartCount,
            AdmissionJson = ArtimationInvocationOutputRules.SerializeAdmission(admission),
            AdmissionFingerprint = ArtimationInvocationOutputRules.ComputeAdmissionFingerprint(admission),
            AdmittedAtUtc = admission.AdmittedAtUtc, ExpiresAtUtc = admission.ExpiresAtUtc
        };
    }

    internal static ArtimationInvocationOutputAdmission ReadStage(ArtimationInvocationOutputStage stage)
    {
        var admission = ArtimationInvocationOutputRules.ReadAdmission(stage.AdmissionJson);
        if (stage.Id != admission.StageId || stage.UploadOperationId != admission.UploadOperationId ||
            stage.TargetOrganizationId != admission.TargetOrganizationId || stage.ExecutionBindingId != admission.ExecutionBindingId ||
            stage.ExecutionId != admission.ExecutionId || stage.JobId != admission.JobId || stage.AttemptId != admission.AttemptId ||
            stage.InvocationId != admission.InvocationId || stage.RunnerInstanceId != admission.RunnerInstanceId ||
            stage.WorkloadBindingId != admission.WorkloadBindingId || stage.WorkloadIdentityFingerprint != admission.WorkloadIdentityFingerprint ||
            stage.StorageBindingId != admission.StorageBindingId || stage.StorageBindingFingerprint != admission.StorageBindingFingerprint ||
            stage.OutputKey != admission.Output.OutputKey || stage.ExpectedBytes != admission.Output.FileSizeBytes || stage.PartSizeBytes != admission.PartSizeBytes || stage.PartCount != admission.PartCount ||
            stage.AdmittedAtUtc != admission.AdmittedAtUtc || stage.ExpiresAtUtc != admission.ExpiresAtUtc ||
            stage.AdmissionFingerprint != ArtimationInvocationOutputRules.ComputeAdmissionFingerprint(admission))
            throw Invalid();
        return admission;
    }

    internal static void RequireNewPersistedParent(TenantDbContext db, ArtimationInvocationOutputStage stage)
    {
        // Only an already committed Execute invocation may own a new stage. A same-Save fabricated
        // invocation or a caller-supplied parent reference cannot stand in for that durable receipt.
        var job = db.ArtimationJobs.AsNoTracking().SingleOrDefault(value => value.Id == stage.JobId);
        var attempt = db.ArtimationJobAttempts.AsNoTracking().SingleOrDefault(value => value.Id == stage.AttemptId);
        var binding = db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefault(value => value.Id == stage.ExecutionBindingId);
        var invocation = db.ArtimationActionInvocations.AsNoTracking().SingleOrDefault(value => value.Id == stage.InvocationId);
        ValidateParent(stage, job, attempt, binding, invocation, requireRunning: true);
    }

    internal static async Task<ArtimationInvocationOutputHistoricalReceipt> RequireHistoricalReceiptAsync(
        TenantDbContext db, Guid targetOrganizationId, ArtimationInvocationOutputReceiptReference reference,
        CancellationToken cancellationToken = default)
    {
        if (targetOrganizationId == Guid.Empty || reference.StageId == Guid.Empty ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(reference.ReceiptFingerprint))
            throw Invalid();
        var stage = await db.ArtimationInvocationOutputStages.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == reference.StageId && value.TargetOrganizationId == targetOrganizationId, cancellationToken) ?? throw Invalid();
        var receipt = await db.ArtimationInvocationOutputStageReceipts.AsNoTracking()
            .SingleOrDefaultAsync(value => value.StageId == stage.Id, cancellationToken) ?? throw Invalid();
        var job = await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(value => value.Id == stage.JobId, cancellationToken);
        var attempt = await db.ArtimationJobAttempts.AsNoTracking().SingleOrDefaultAsync(value => value.Id == stage.AttemptId, cancellationToken);
        var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(value => value.Id == stage.ExecutionBindingId, cancellationToken);
        var invocation = await db.ArtimationActionInvocations.AsNoTracking().SingleOrDefaultAsync(value => value.Id == stage.InvocationId, cancellationToken);
        var admission = ValidateParent(stage, job, attempt, binding, invocation, requireRunning: false);
        var observed = ValidateReceipt(stage, receipt);
        var parts = await db.ArtimationInvocationOutputParts.AsNoTracking()
            .Where(value => value.StageId == stage.Id).OrderBy(value => value.PartNumber)
            .Take(stage.PartCount + 1).ToArrayAsync(cancellationToken);
        ValidatePartCoverage(stage, parts, observed.VerifiedAtUtc);
        if (observed.PartsFingerprint != ComputePartsFingerprint(stage, parts)) throw Invalid();
        if (reference.ReceiptFingerprint != receipt.ReceiptFingerprint) throw Invalid();
        cancellationToken.ThrowIfCancellationRequested();
        return new(admission, observed, receipt.ReceiptFingerprint);
    }

    internal static string ComputePartsFingerprint(ArtimationInvocationOutputStage stage,
        IReadOnlyList<ArtimationInvocationOutputPart> parts) => ArtimationInvocationOutputRules.ComputePartsFingerprint(
            ReadStage(stage), parts.Select(part => new Arty.Application.Artifacts.ArtifactObjectStorageCompletedPart(
                part.PartNumber, part.FileSizeBytes, part.Sha256Hex, part.ProviderETag)).ToArray());
    internal static void ValidatePartCoverage(ArtimationInvocationOutputStage stage,
        IReadOnlyList<ArtimationInvocationOutputPart> parts, DateTime verifiedAtUtc)
    {
        _ = ReadStage(stage);
        if (parts.Count != stage.PartCount) throw Invalid();
        for (var index = 0; index < parts.Count; index++)
        {
            var part = parts[index];
            ArtimationInvocationOutputRules.ValidatePart(stage.PartSizeBytes, part.PartNumber,
                part.FileSizeBytes, part.Sha256Hex, part.ProviderETag);
            if (part.Id == Guid.Empty || part.StageId != stage.Id || part.TargetOrganizationId != stage.TargetOrganizationId ||
                part.PartNumber != index + 1 ||
                part.FileSizeBytes != Math.Min(stage.ExpectedBytes - (long)index * stage.PartSizeBytes, stage.PartSizeBytes) ||
                part.RecordedAtUtc != ArtimationInvocationOutputRules.Microseconds(part.RecordedAtUtc) ||
                part.RecordedAtUtc < stage.AdmittedAtUtc || part.RecordedAtUtc >= stage.ExpiresAtUtc ||
                part.RecordedAtUtc > verifiedAtUtc) throw Invalid();
        }
    }

    internal static ArtimationInvocationOutputObjectReceipt ValidateReceipt(ArtimationInvocationOutputStage stage,
        ArtimationInvocationOutputStageReceipt receipt)
    {
        var admission = ReadStage(stage);
        var observed = ArtimationInvocationOutputRules.NormalizeReceipt(admission, new(receipt.SchemaVersion,
            receipt.StageId, receipt.AdmissionFingerprint, receipt.ObjectKey, receipt.ObjectVersionId,
            receipt.FileSizeBytes, receipt.Sha256Hex, receipt.PartsFingerprint, receipt.VerifiedAtUtc));
        if (receipt.TargetOrganizationId != stage.TargetOrganizationId || stage.State != ArtimationInvocationOutputStageStates.Quarantined ||
            stage.CompletedAtUtc != observed.VerifiedAtUtc || receipt.ReceiptFingerprint !=
            ArtimationInvocationOutputRules.ComputeReceiptFingerprint(admission, observed)) throw Invalid();
        return observed;
    }

    private static ArtimationInvocationOutputAdmission ValidateParent(ArtimationInvocationOutputStage stage,
        ArtimationJob? job, ArtimationJobAttempt? attempt, ArtimationExecutionBinding? binding,
        ArtimationActionInvocation? invocation, bool requireRunning)
    {
        var admission = ReadStage(stage);
        if (job is null || attempt is null || binding is null || invocation is null ||
            job.TargetOrganizationId != admission.TargetOrganizationId || binding.TargetOrganizationId != admission.TargetOrganizationId ||
            job.ExecutionBindingId != binding.Id || job.ExecutionId != binding.ExecutionId || job.ExecutionId != admission.ExecutionId ||
            job.CorrelationId != binding.CorrelationId || job.AssessmentId != binding.AssessmentId ||
            job.RunnerType != binding.RunnerType || job.CloudEnvironment != binding.CloudEnvironment ||
            binding.Id != admission.ExecutionBindingId || attempt.JobId != job.Id || invocation.JobId != job.Id ||
            invocation.AttemptId != attempt.Id || attempt.RunnerInstanceId != admission.RunnerInstanceId ||
            attempt.WorkloadBindingId != admission.WorkloadBindingId ||
            attempt.WorkloadIdentityFingerprint != admission.WorkloadIdentityFingerprint ||
            attempt.RunnerApplicationVersion != admission.RunnerApplicationVersion || attempt.RunnerBuildSha256 != admission.RunnerBuildSha256 ||
            ArtimationInvocationOutputRules.LeaseFingerprint(new(job.Id, attempt.Id, attempt.RunnerInstanceId, attempt.LeaseToken)) != admission.LeaseFingerprint ||
            job.BindingFingerprint != binding.BindingFingerprint || binding.BindingFingerprint != admission.BindingFingerprint ||
            ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
            job.ExecutablePlanSchemaVersion != binding.ExecutablePlanSchemaVersion ||
            job.ExecutablePlanFingerprint != binding.ExecutablePlanFingerprint || job.ExecutablePlanFingerprint != admission.PlanFingerprint ||
            job.ExecutablePlanJson is null || binding.ExecutablePlanJson is null ||
            job.WorkflowCompatibilityMode != binding.WorkflowCompatibilityMode ||
            invocation.InvocationKey != admission.InvocationKey || invocation.FramePath != admission.FramePath ||
            invocation.NodeId != admission.NodeId || invocation.ActionType != admission.ActionType ||
            invocation.ActionVersion != admission.ActionVersion || invocation.PlanFingerprint != admission.PlanFingerprint ||
            invocation.InputFingerprint != admission.InputFingerprint || invocation.InputsJson is null ||
            ArtimationInvocationRules.Hash(ArtimationInvocationRules.CanonicalObject(invocation.InputsJson, 1048576)) != invocation.InputFingerprint ||
            admission.AdmittedAtUtc < invocation.StartedAtUtc || admission.ExpiresAtUtc > attempt.LeaseExpiresAtUtc)
            throw Invalid();

        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(job.ExecutablePlanJson,
            admission.PlanFingerprint, binding.RunnerType, binding.ServiceType);
        var boundPlan = ArtimationWorkflowCompiler.ValidateCompiledPlan(binding.ExecutablePlanJson,
            admission.PlanFingerprint, binding.RunnerType, binding.ServiceType);
        if (plan.PlanSchemaVersion != job.ExecutablePlanSchemaVersion || plan.Fingerprint != boundPlan.Fingerprint ||
            plan.CompatibilityMode != ArtimationWorkflowCompatibilityModes.TypedGraph ||
            !plan.Nodes.Any(node => node.Id == admission.NodeId && node.Type == ArtimationWorkflowNodeTypes.Action))
            throw Invalid();

        _ = ArtimationRuntimeContextRules.Restore(plan, job.SchedulingContractVersion, job.SchedulingLimitsJson,
            job.InitialVariablesJson, job.ExecutionContractFingerprint, job.RuntimeContextFingerprint);
        var node = plan.Nodes.Single(value => value.Id == admission.NodeId);
        using var nodeConfiguration = System.Text.Json.JsonDocument.Parse(node.ConfigurationJson);
        if (!nodeConfiguration.RootElement.TryGetProperty("actionType", out var actionType) ||
            actionType.GetString() != admission.ActionType ||
            !nodeConfiguration.RootElement.TryGetProperty("actionVersion", out var actionVersion) ||
            !actionVersion.TryGetInt32(out var version) || version != admission.ActionVersion)
            throw Invalid();
        if (requireRunning && (job.State != ArtimationJobStates.Running || job.CancellationRequestedAtUtc.HasValue ||
            attempt.State != ArtimationAttemptStates.Running || attempt.CompletedAtUtc.HasValue ||
            invocation.State != ArtimationInvocationStates.Running || invocation.CompletedAtUtc.HasValue ||
            invocation.ConcurrencyToken != admission.AdmissionInvocationToken))
            throw Invalid();
        return admission;
    }

    private static ArtimationInvocationOutputValidationException Invalid() =>
        new("artimation.output_stage.provenance.invalid");
}

// Provenance DTO only: never substitute this public-hash observation for a private verified I/O completion proof.
internal sealed record ArtimationInvocationOutputHistoricalReceipt(
    ArtimationInvocationOutputAdmission Admission, ArtimationInvocationOutputObjectReceipt Object,
    string ReceiptFingerprint);