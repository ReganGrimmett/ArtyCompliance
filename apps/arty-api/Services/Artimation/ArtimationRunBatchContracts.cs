using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunBatchSelection(Guid TargetOrganizationId, Guid ArtifactDefinitionId,
    Guid ArtifactDefinitionVersionId, Guid ConnectionId, Guid ConnectionVersionId, Guid? AssessmentId = null,
    int? MaxAttempts = null, int? RetryBaseDelaySeconds = null, int? TimeoutSeconds = null);
public sealed record CreateArtimationRunBatchCommand(string Key, IReadOnlyList<ArtimationRunBatchSelection> Items);
public sealed record ArtimationRunBatchItemState(Guid Id, int Ordinal, Guid TargetOrganizationId, string Outcome,
    string DiagnosticCode, Guid? AdmissionId, Guid? JobId, DateTime? NextAttemptAtUtc);
public sealed record ArtimationRunBatchState(Guid Id, Guid OwnerOrganizationId, string Key, bool Cancelled,
    Guid ConcurrencyToken, IReadOnlyList<ArtimationRunBatchItemState> Items);

internal static class ArtimationRunBatchRules
{
    internal static string RequireRequest(CreateArtimationRunBatchCommand command)
    {
        if(command.Items is null || command.Items.Count is < 1 or > 100 || command.Items.Any(x =>
            x.TargetOrganizationId == Guid.Empty || x.ArtifactDefinitionId == Guid.Empty || x.ArtifactDefinitionVersionId == Guid.Empty ||
            x.ConnectionId == Guid.Empty || x.ConnectionVersionId == Guid.Empty || x.AssessmentId == Guid.Empty ||
            x.MaxAttempts is < 1 or > 10 || x.RetryBaseDelaySeconds is < 1 or > 3600 || x.TimeoutSeconds is < 1 or > 86400) ||
            command.Items.Select(x => x.TargetOrganizationId).Distinct().Count() != command.Items.Count)
            throw Invalid();
        try { return ArtimationOrchestrationRules.NormalizeIdempotencyKey(command.Key); }
        catch(ArgumentException) { throw Invalid(); }
    }
    internal static void RequireOwner(ActiveSecurityContext? context, Guid owner, Guid? user = null)
    {
        if(context is null || owner == Guid.Empty || context.UserId == Guid.Empty ||
            (user.HasValue && context.UserId != user) || context.ActorOrganizationId != owner || context.TargetOrganizationId != owner ||
            context.AccessPath != AccessPath.DirectMember || context.AccessGrantId.HasValue || context.AssessmentId.HasValue ||
            !ArtimationPermissionCatalog.IsGranted(context.Permissions, ArtyPermissions.Artimation.Collection.BulkCollect) ||
            !ArtimationPermissionCatalog.IsGranted(context.Permissions, ArtyPermissions.Artimation.Automation.View))
            throw new UnauthorizedAccessException("Batch orchestration requires current direct owner bulk collection authority.");
    }
    internal static string Request(Guid owner, Guid user, IReadOnlyList<ArtimationRunBatchSelection> items) =>
        ArtimationFingerprint.ComputeObject(new { SchemaVersion = 1, OwnerOrganizationId = owner, RequestedByUserId = user, Items = items });
    internal static string Manifest(ArtimationRunBatch batch, IReadOnlyList<ArtimationRunBatchItem> items) =>
        ArtimationFingerprint.ComputeObject(new { SchemaVersion = 1, batch.Id, batch.OwnerOrganizationId, batch.RequestedByUserId,
            batch.Key, batch.RequestFingerprint, batch.ItemCount, batch.CreatedAtUtc, Items = items.OrderBy(x => x.Ordinal).Select(x => new { x.Id, x.Fingerprint }).ToArray() });
    internal static string Item(ArtimationRunBatchItem x) => ArtimationFingerprint.ComputeObject(new { SchemaVersion = 1,
        x.Id, x.BatchId, x.OwnerOrganizationId, x.Ordinal, x.TargetOrganizationId, x.ArtifactDefinitionId, x.ArtifactDefinitionVersionId,
        x.ConnectionId, x.ConnectionVersionId, x.AssessmentId, x.MaxAttempts, x.RetryBaseDelaySeconds, x.TimeoutSeconds,
        x.AccessPath, x.Designation, x.AccessGrantId, x.AuthorizerAssessmentId });
    internal static void RequireSeal(ArtimationRunBatch batch, IReadOnlyList<ArtimationRunBatchItem> items)
    {
        if(batch.Id == Guid.Empty || batch.OwnerOrganizationId == Guid.Empty || batch.RequestedByUserId == Guid.Empty ||
            batch.CreatedAtUtc.Kind != DateTimeKind.Utc || batch.CreatedAtUtc.Ticks % 10 != 0 ||
            batch.ItemCount is < 1 or > 100 || items.Count != batch.ItemCount ||
            items.Select(x => x.Ordinal).Order().Where((v,i) => v != i).Any() ||
            items.Select(x => x.TargetOrganizationId).Distinct().Count() != items.Count ||
            items.Any(x => x.Id == Guid.Empty || x.BatchId != batch.Id || x.OwnerOrganizationId != batch.OwnerOrganizationId ||
                x.TargetOrganizationId == Guid.Empty || x.Fingerprint != Item(x)) || batch.Fingerprint != Manifest(batch, items)) throw Conflict();
        var selections=items.OrderBy(x=>x.Ordinal).Select(x=>new ArtimationRunBatchSelection(x.TargetOrganizationId,x.ArtifactDefinitionId,
            x.ArtifactDefinitionVersionId,x.ConnectionId,x.ConnectionVersionId,x.AssessmentId,x.MaxAttempts,x.RetryBaseDelaySeconds,x.TimeoutSeconds)).ToArray();
        if(RequireRequest(new(batch.Key,selections)) != batch.Key || batch.RequestFingerprint != Request(batch.OwnerOrganizationId,batch.RequestedByUserId,selections)) throw Conflict();
    }
    internal static string ChildKey(Guid batch, Guid item) => $"batch:{batch:N}:{item:N}";
    internal static string ChildRequest(string manual, Guid batch, Guid item, string manifest, string selection) =>
        ArtimationFingerprint.ComputeObject(new { SchemaVersion=1, OperationKind="Bulk", BatchId=batch, BatchItemId=item,
            BatchFingerprint=manifest, BatchItemFingerprint=selection, RequestFingerprint=manual });
    internal static ArtimationRunAdmissionException Conflict() => new(409,"artimation.batch.history_invalid","The immutable batch history could not be established.");
    internal static ArtimationRunAdmissionException Invalid() => new(400,"artimation.batch.request_invalid","A bounded batch of distinct explicit Target selections is required.");
}
