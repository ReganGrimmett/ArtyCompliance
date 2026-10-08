using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunAdmissionService
{
    private sealed record ArtimationAdmissionOrigin(string OperationKind, Guid? ParentJobId = null,
        Guid? ExpectedParentConcurrencyToken = null, Guid? ScheduleId = null, Guid? ScheduleVersionId = null,
        string? ScheduleFingerprint = null, DateTime? ScheduledForUtc = null, DateTime? CreatedAtUtc = null,
        Guid? BatchId = null, Guid? BatchItemId = null, string? BatchFingerprint = null, string? BatchItemFingerprint = null);

    // The existing coordinator and the scheduled wrapper alone call this private method after acquiring their
    // exact Connection/publication/Actor fences. It does no acquisition, SaveChanges, commit or public admission.
    private async Task<ArtimationRunAdmissionResult> StagePreparedRunAsync(TenantDbContext db, Guid target,
        AdmitManualArtimationRunCommand command, ArtimationActorContext actor, string key, string fingerprint,
        CreateArtimationJobCommand jobCommand, ArtifactDefinitionVersion artifact, PublishedArtimationRecipeDescriptor recipe,
        ArtimationConnectionAuthorityLease connection, ArtimationAdmissionOrigin origin, CancellationToken cancellationToken)
    {
        if (origin.OperationKind is not ("Manual" or "Retry" or "Rerun" or "Scheduled" or "Bulk") ||
            (origin.OperationKind is "Manual" or "Bulk" && (origin.ParentJobId.HasValue || origin.ExpectedParentConcurrencyToken.HasValue)) ||
            (origin.OperationKind is "Retry" or "Rerun" && (!origin.ParentJobId.HasValue || !origin.ExpectedParentConcurrencyToken.HasValue)) ||
            (origin.OperationKind == "Scheduled" && (origin.ParentJobId.HasValue || origin.ExpectedParentConcurrencyToken.HasValue || !origin.ScheduleId.HasValue ||
                !origin.ScheduleVersionId.HasValue || origin.ScheduledForUtc is not { Kind: DateTimeKind.Utc } ||
                !ArtimationGovernanceRules.IsSha256(origin.ScheduleFingerprint) || origin.ScheduleId == Guid.Empty || origin.ScheduleVersionId == Guid.Empty ||
                origin.ScheduledForUtc.Value.Ticks % 10 != 0 || origin.CreatedAtUtc is not { Kind: DateTimeKind.Utc } || origin.CreatedAtUtc.Value.Ticks % 10 != 0)) ||
            (origin.OperationKind == "Bulk" && (origin.BatchId is null || origin.BatchId == Guid.Empty ||
                origin.BatchItemId is null || origin.BatchItemId == Guid.Empty || !ArtimationGovernanceRules.IsSha256(origin.BatchFingerprint) ||
                !ArtimationGovernanceRules.IsSha256(origin.BatchItemFingerprint))) ||
            (origin.OperationKind != "Bulk" && (origin.BatchId.HasValue || origin.BatchItemId.HasValue || origin.BatchFingerprint is not null || origin.BatchItemFingerprint is not null)) ||
            (origin.OperationKind != "Scheduled" && (origin.ScheduleId.HasValue || origin.ScheduleVersionId.HasValue ||
                origin.ScheduleFingerprint is not null || origin.ScheduledForUtc.HasValue)))
            throw new InvalidOperationException("Admission origin must be established by the owning server coordinator.");
        var bindingState = await new ArtimationExecutionBindingTenantService(db, connectionAuthority).StageCreateAsync(
            new CreateArtimationExecutionBindingCommand(Guid.NewGuid(), command.SelectionCollectionSessionId ?? Guid.NewGuid(), target, command.AssessmentId,
                artifact.ArtifactDefinitionId, artifact.Id, command.ConnectionId, command.ConnectionVersionId,
                recipe, actor), connection, cancellationToken);
        var binding = db.ArtimationExecutionBindings.Local.Single(value => value.Id == bindingState.Id);
        var job = await jobs.StageCreateAsync(db, target, jobCommand with { ExecutionBindingId = binding.Id },
            binding, connection, cancellationToken);
        var receipt = new ArtimationRunAdmission
        {
            TargetOrganizationId = target, IdempotencyKey = key, RequestFingerprint = fingerprint,
            OperationKind = origin.OperationKind, ParentJobId = origin.ParentJobId,
            RequestedByUserId = actor.UserId!.Value, ActorOrganizationId = actor.ActorOrganizationId,
            AccessPath = actor.AccessPath, Designation = actor.Designation, AccessGrantId = actor.AccessGrantId,
            ArtifactDefinitionId = artifact.ArtifactDefinitionId, ArtifactDefinitionVersionId = artifact.Id,
            ArtimationDefinitionId = recipe.ArtimationDefinitionId, ArtimationVersionId = recipe.ArtimationVersionId,
            RecipeSourceType = recipe.SourceType, RecipeOwnerOrganizationId = recipe.OwnerOrganizationId,
            ConnectionId = command.ConnectionId, ConnectionVersionId = command.ConnectionVersionId,
            AssessmentId = command.AssessmentId, ExecutionBindingId = binding.Id, JobId = job.Id,
            ScheduleId = origin.ScheduleId, ScheduleVersionId = origin.ScheduleVersionId,
            ScheduleFingerprint = origin.ScheduleFingerprint, ScheduledForUtc = origin.ScheduledForUtc,
            BatchId = origin.BatchId, BatchItemId = origin.BatchItemId, BatchFingerprint = origin.BatchFingerprint,
            BatchItemFingerprint = origin.BatchItemFingerprint,
            CreatedAtUtc = origin.CreatedAtUtc ?? DateTime.UtcNow
        };
        db.ArtimationRunAdmissions.Add(receipt);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        // The released Manual/Retry/Rerun metadata fields and values are unchanged by this extraction.
        var metadata = origin.OperationKind == "Scheduled"
            ? JsonSerializer.Serialize(new { AdmissionId = receipt.Id, JobId = job.Id,
                receipt.RequestSchemaVersion, receipt.RequestFingerprint, receipt.OperationKind, receipt.ParentJobId,
                receipt.ScheduleId, receipt.ScheduleVersionId, receipt.ScheduleFingerprint, receipt.ScheduledForUtc,
                recipe.Fingerprint, recipe.ExecutablePlanFingerprint }, options)
            : origin.OperationKind == "Bulk"
            ? JsonSerializer.Serialize(new { AdmissionId = receipt.Id, JobId = job.Id,
                receipt.RequestSchemaVersion, receipt.RequestFingerprint, receipt.OperationKind, receipt.ParentJobId,
                receipt.BatchId, receipt.BatchItemId, receipt.BatchFingerprint, receipt.BatchItemFingerprint,
                recipe.Fingerprint, recipe.ExecutablePlanFingerprint }, options)
            : JsonSerializer.Serialize(new { AdmissionId = receipt.Id, JobId = job.Id,
                receipt.RequestSchemaVersion, receipt.RequestFingerprint, receipt.OperationKind, receipt.ParentJobId,
                ExpectedParentConcurrencyToken = origin.ExpectedParentConcurrencyToken,
                recipe.Fingerprint, recipe.ExecutablePlanFingerprint }, options);
        db.ArtimationAuditEvents.Add(new ArtimationAuditEvent
        {
            EventType = "artimation.run.admitted", ExecutionBindingId = binding.Id,
            ArtimationDefinitionId = recipe.ArtimationDefinitionId, ArtimationVersionId = recipe.ArtimationVersionId,
            ConnectionId = command.ConnectionId, ConnectionVersionId = command.ConnectionVersionId,
            AssessmentId = command.AssessmentId, UserId = actor.UserId, ActorOrganizationId = actor.ActorOrganizationId,
            TargetOrganizationId = target, AccessPath = actor.AccessPath, Designation = actor.Designation,
            AccessGrantId = actor.AccessGrantId, OccurredAtUtc = receipt.CreatedAtUtc, MetadataJson = metadata
        });
        return new(receipt.Id, job, false);
    }
}