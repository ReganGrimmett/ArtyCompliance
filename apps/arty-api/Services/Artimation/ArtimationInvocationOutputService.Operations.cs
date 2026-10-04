using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationInvocationOutputService
{
    public async Task<ArtimationInvocationOutputTransferState> StartAsync(HttpContext request, Guid target, Guid job,
        Guid attempt, ArtimationRunnerLeaseRequest envelope, Guid invocation, ArtimationInvocationOutputObservation observation, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(observation);
        var admitted = await MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
        {
            var output = context.Policy.Observe(observation);
            var existing = await context.Db.ArtimationInvocationOutputStages.SingleOrDefaultAsync(value =>
                value.InvocationId == invocation && value.OutputKey == output.OutputKey, token);
            if (existing is not null)
            {
                existing = await LoadStageAsync(context, existing.Id, token);
                if (ArtimationInvocationOutputStageReader.ReadStage(existing).Output != output) throw Denied();
                return await StateAsync(context.Db, existing, token);
            }
            var storage = await _storage.OpenCurrentAsync(target, token);
            var plan = ArtifactUploadValidator.CreatePlan(output.FileName, output.ContentType, output.FileSizeBytes, output.Sha256Hex, _limits);
            var now = ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
            var operation = context.Operation; var parent = context.Policy.Invocation; var binding = operation.Job.ExecutionBinding;
            var admission = new ArtimationInvocationOutputAdmission(1, Guid.NewGuid(), Guid.NewGuid(), target,
                binding.Id, binding.ExecutionId, job, attempt, operation.Lease.RunnerInstanceId,
                operation.Attempt.WorkloadBindingId!.Value, operation.Attempt.WorkloadIdentityFingerprint!,
                ArtimationInvocationOutputRules.LeaseFingerprint(operation.Lease), operation.Attempt.RunnerApplicationVersion,
                operation.Attempt.RunnerBuildSha256, parent.Id, parent.ConcurrencyToken, parent.InvocationKey, parent.FramePath,
                parent.NodeId, parent.ActionType, parent.ActionVersion, binding.BindingFingerprint, parent.PlanFingerprint,
                parent.InputFingerprint, storage.BindingId, storage.BindingFingerprint, plan.PartSizeBytes, plan.PartCount,
                output, now, ArtimationInvocationOutputRules.Microseconds(context.Policy.Deadline));
            var stage = ArtimationInvocationOutputStageReader.Create(admission);
            context.Db.ArtimationInvocationOutputStages.Add(stage);
            await _quota.ReserveAsync(context.Scope, new(target, ArtifactStorageQuotaOwnerKinds.InvocationStage,
                invocation, stage.Id, stage.UploadOperationId, null, stage.ExpectedBytes, output.Sha256Hex,
                stage.StorageBindingId, stage.StorageBindingFingerprint, stage.AdmissionFingerprint, stage.AdmittedAtUtc), token);
            await context.Scope.SaveAndCommitAsync(token);
            return await StateAsync(context.Db, stage, token);
        }, ct);
        if (admitted.State != ArtimationInvocationOutputStageStates.Created) return admitted;
        var opened = await ProviderAsync(request, target, job, attempt, envelope, invocation, admitted.StageId,
            async (db, stage, reservation, deadline, token) =>
            {
                if (stage.State != ArtimationInvocationOutputStageStates.Created) return null;
                var identity = ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation);
                var storage = await ArtifactPinnedStorageTransferIdentity.OpenAsync(_storage, identity, token);
                ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(db);
                var output = ArtimationInvocationOutputStageReader.ReadStage(stage).Output;
                return await storage.Storage.BeginAsync(new(target, stage.Id, identity.ObjectKey, identity.Bytes, identity.Sha256, identity.PartCount), token);
            }, ct);
        return await MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
        {
            var stage = await LoadStageAsync(context, admitted.StageId, token);
            if (stage.State != ArtimationInvocationOutputStageStates.Created) return await StateAsync(context.Db, stage, token);
            if (opened is null || string.IsNullOrWhiteSpace(opened.ProviderSessionId) || opened.ProviderSessionId.Length > 512 ||
                opened.ProviderSessionId.Any(char.IsControl) || Uri.TryCreate(opened.ProviderSessionId, UriKind.Absolute, out _)) throw Denied();
            _ = await _storage.OpenRegisteredAsync(target, stage.StorageBindingId, stage.StorageBindingFingerprint, token);
            stage.ProviderSessionId = opened.ProviderSessionId;
            Touch(stage, ArtimationInvocationOutputStageStates.Uploading);
            await context.Scope.SaveAndCommitAsync(token);
            return await StateAsync(context.Db, stage, token);
        }, ct);
    }

    public Task<ArtimationInvocationOutputTransferState> GetAsync(HttpContext request, Guid target, Guid job,
        Guid attempt, ArtimationRunnerLeaseRequest envelope, Guid invocation, Guid stageId, CancellationToken ct) =>
        MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
            await StateAsync(context.Db, await LoadStageAsync(context, stageId, token), token), ct);

    public async Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(HttpContext request, Guid target, Guid job,
        Guid attempt, ArtimationRunnerLeaseRequest envelope, Guid invocation, Guid stageId, int partNumber, CancellationToken ct)
    {
        var destination = await ProviderAsync(request, target, job, attempt, envelope, invocation, stageId,
            async (db, stage, reservation, deadline, token) =>
            {
                if (stage.State != ArtimationInvocationOutputStageStates.Uploading || partNumber < 1 || partNumber > stage.PartCount) throw Denied();
                var identity = ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation);
                var storage = await ArtifactPinnedStorageTransferIdentity.OpenAsync(_storage, identity, token);
                ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(db);
                var bytes = Math.Min(stage.ExpectedBytes - (partNumber - 1L) * stage.PartSizeBytes, stage.PartSizeBytes);
                var response = await storage.Storage.AuthorizePartAsync(new(target, stage.Id, stage.ProviderSessionId!,
                    identity.ObjectKey, partNumber, bytes) { MaximumExpiresAtUtc = deadline }, token);
                if (response.ExpiresAtUtc.Kind != DateTimeKind.Utc || response.ExpiresAtUtc <= DateTime.UtcNow || response.ExpiresAtUtc > deadline)
                    throw Denied();
                return response;
            }, ct);
        return await MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
        {
            var stage = await LoadStageAsync(context, stageId, token);
            if (stage.State != ArtimationInvocationOutputStageStates.Uploading || destination.ExpiresAtUtc <= DateTime.UtcNow ||
                destination.ExpiresAtUtc > stage.ExpiresAtUtc || destination.ExpiresAtUtc > context.Policy.Deadline) throw Denied();
            _ = await _storage.OpenRegisteredAsync(target, stage.StorageBindingId, stage.StorageBindingFingerprint, token);
            return destination;
        }, ct);
    }

    public Task<ArtimationInvocationOutputTransferState> RecordPartAsync(HttpContext request, Guid target, Guid job,
        Guid attempt, ArtimationRunnerLeaseRequest envelope, Guid invocation, Guid stageId, ArtimationInvocationOutputPartObservation observation, CancellationToken ct) =>
        MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
        {
            var stage = await LoadStageAsync(context, stageId, token);
            var reservation = await RequireReservationAsync(context, stage, token);
            if (stage.State != ArtimationInvocationOutputStageStates.Uploading || reservation.State != ArtifactStorageQuotaReservationStates.Reserved) throw Denied();
            ArtimationInvocationOutputRules.ValidatePart(stage.PartSizeBytes, observation.PartNumber, observation.FileSizeBytes, observation.Sha256Hex, observation.ProviderETag);
            if (observation.PartNumber > stage.PartCount || observation.FileSizeBytes !=
                Math.Min(stage.ExpectedBytes - (observation.PartNumber - 1L) * stage.PartSizeBytes, stage.PartSizeBytes)) throw Denied();
            var existing = await context.Db.ArtimationInvocationOutputParts.AsNoTracking().SingleOrDefaultAsync(value =>
                value.StageId == stage.Id && value.PartNumber == observation.PartNumber, token);
            if (existing is not null)
            {
                if (existing.FileSizeBytes != observation.FileSizeBytes || existing.Sha256Hex != observation.Sha256Hex ||
                    existing.ProviderETag != observation.ProviderETag) throw Denied();
                return await StateAsync(context.Db, stage, token);
            }
            context.Db.ArtimationInvocationOutputParts.Add(new() { StageId = stage.Id, TargetOrganizationId = target,
                PartNumber = observation.PartNumber, FileSizeBytes = observation.FileSizeBytes, Sha256Hex = observation.Sha256Hex,
                ProviderETag = observation.ProviderETag, RecordedAtUtc = ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow) });
            Touch(stage, stage.State);
            await context.Scope.SaveAndCommitAsync(token); return await StateAsync(context.Db, stage, token);
        }, ct);

    public async Task<ArtimationInvocationOutputTransferState> CompleteAsync(HttpContext request, Guid target, Guid job,
        Guid attempt, ArtimationRunnerLeaseRequest envelope, Guid invocation, Guid stageId, Guid expectedToken, CancellationToken ct)
    {
        var completing = await MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
        {
            var stage = await LoadStageAsync(context, stageId, token);
            if (stage.State == ArtimationInvocationOutputStageStates.Quarantined) return await StateAsync(context.Db, stage, token);
            RequireToken(stage, expectedToken);
            if (stage.State is not (ArtimationInvocationOutputStageStates.Uploading or ArtimationInvocationOutputStageStates.Completing)) throw Denied();
            var reservation = await RequireReservationAsync(context, stage, token);
            if (reservation.State != ArtifactStorageQuotaReservationStates.Reserved) throw Denied();
            var parts = await context.Db.ArtimationInvocationOutputParts.AsNoTracking().Where(value => value.StageId == stage.Id).OrderBy(value => value.PartNumber).ToArrayAsync(token);
            ArtimationInvocationOutputStageReader.ValidatePartCoverage(stage, parts, ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow));
            if (stage.State != ArtimationInvocationOutputStageStates.Completing)
            { Touch(stage, ArtimationInvocationOutputStageStates.Completing); await context.Scope.SaveAndCommitAsync(token); }
            return await StateAsync(context.Db, stage, token);
        }, ct);
        if (completing.Receipt is not null) return completing;
        var proof = await ProviderAsync(request, target, job, attempt, envelope, invocation, stageId,
            async (db, stage, reservation, deadline, token) =>
            {
                if (stage.State != ArtimationInvocationOutputStageStates.Completing || stage.ConcurrencyToken != completing.ConcurrencyToken ||
                    reservation.State != ArtifactStorageQuotaReservationStates.Reserved) throw Denied();
                var parts = await db.ArtimationInvocationOutputParts.AsNoTracking().Where(value => value.StageId == stage.Id).OrderBy(value => value.PartNumber)
                    .Select(value => new ArtifactObjectStorageCompletedPart(value.PartNumber, value.FileSizeBytes, value.Sha256Hex, value.ProviderETag)).ToArrayAsync(token);
                return await ArtifactStorageVerifiedCompletion.PerformAsync(db, _storage, ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation), parts, token);
            }, ct);
        return await MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
        {
            var stage = await LoadStageAsync(context, stageId, token);
            if (stage.State == ArtimationInvocationOutputStageStates.Quarantined) return await StateAsync(context.Db, stage, token);
            RequireToken(stage, completing.ConcurrencyToken);
            var reservation = await RequireReservationAsync(context, stage, token);
            if (stage.State != ArtimationInvocationOutputStageStates.Completing || reservation.State != ArtifactStorageQuotaReservationStates.Reserved ||
                ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation) != proof.Identity) throw Denied();
            _ = await _storage.OpenRegisteredAsync(target, stage.StorageBindingId, stage.StorageBindingFingerprint, token);
            Touch(stage, ArtimationInvocationOutputStageStates.Quarantined);
            var admission = ArtimationInvocationOutputStageReader.ReadStage(stage);
            var observed = new ArtimationInvocationOutputObjectReceipt(1, stage.Id, stage.AdmissionFingerprint,
                proof.Identity.ObjectKey, proof.ObjectVersion, stage.ExpectedBytes, admission.Output.Sha256Hex,
                proof.PartsFingerprint, stage.CompletedAtUtc!.Value);
            context.Db.ArtimationInvocationOutputStageReceipts.Add(new() { StageId = stage.Id, TargetOrganizationId = target,
                AdmissionFingerprint = stage.AdmissionFingerprint, ObjectKey = observed.ObjectKey, ObjectVersionId = observed.ObjectVersionId,
                FileSizeBytes = observed.FileSizeBytes, Sha256Hex = observed.Sha256Hex, PartsFingerprint = observed.PartsFingerprint,
                VerifiedAtUtc = observed.VerifiedAtUtc, ReceiptFingerprint = ArtimationInvocationOutputRules.ComputeReceiptFingerprint(admission, observed) });
            context.Scope.AuthorizeStageCompletion(proof);
            await context.Scope.SaveAndCommitAsync(token); return await StateAsync(context.Db, stage, token);
        }, ct);
    }

    public async Task<ArtimationInvocationOutputTransferState> AbortAsync(HttpContext request, Guid target, Guid job,
        Guid attempt, ArtimationRunnerLeaseRequest envelope, Guid invocation, Guid stageId, Guid expectedToken, CancellationToken ct)
    {
        var aborted = await MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
        {
            var stage = await LoadStageAsync(context, stageId, token); var reservation = await RequireReservationAsync(context, stage, token);
            if (stage.State == ArtimationInvocationOutputStageStates.Quarantined) throw Denied();
            if (stage.State == ArtimationInvocationOutputStageStates.Aborted) return await StateAsync(context.Db, stage, token);
            RequireToken(stage, expectedToken);
            if (reservation.State != ArtifactStorageQuotaReservationStates.Reserved) throw Denied();
            Touch(stage, ArtimationInvocationOutputStageStates.Aborted);
            reservation = await _quota.LoadForSettlementAsync(context.Scope, reservation.Id, reservation.ConcurrencyToken, token);
            _quota.MarkCleanupPending(context.Scope, reservation, stage.CompletedAtUtc!.Value);
            await context.Scope.SaveAndCommitAsync(token); return await StateAsync(context.Db, stage, token);
        }, ct);
        var proof = await ProviderAsync(request, target, job, attempt, envelope, invocation, stageId,
            async (db, stage, reservation, deadline, token) =>
            {
                if (stage.State != ArtimationInvocationOutputStageStates.Aborted) throw Denied();
                if (reservation.State == ArtifactStorageQuotaReservationStates.Released) return null;
                if (reservation.State != ArtifactStorageQuotaReservationStates.CleanupPending) throw Denied();
                return await ArtifactStorageVerifiedCleanup.PerformAsync(db, _storage,
                    ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation), token);
            }, ct);
        if (proof is null) return aborted;
        return await MetadataAsync(request, target, job, attempt, envelope, invocation, async (context, token) =>
        {
            var stage = await LoadStageAsync(context, stageId, token); var reservation = await RequireReservationAsync(context, stage, token);
            if (reservation.State == ArtifactStorageQuotaReservationStates.Released) return await StateAsync(context.Db, stage, token);
            RequireToken(stage, aborted.ConcurrencyToken);
            if (stage.State != ArtimationInvocationOutputStageStates.Aborted || reservation.State != ArtifactStorageQuotaReservationStates.CleanupPending ||
                ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation) != proof.Identity) throw Denied();
            reservation = await _quota.LoadForSettlementAsync(context.Scope, reservation.Id, reservation.ConcurrencyToken, token);
            _quota.Release(context.Scope, reservation, proof, ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow));
            await context.Scope.SaveAndCommitAsync(token); return await StateAsync(context.Db, stage, token);
        }, ct);
    }
}