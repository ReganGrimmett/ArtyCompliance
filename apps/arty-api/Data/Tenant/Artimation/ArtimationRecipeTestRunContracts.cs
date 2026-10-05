using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
namespace Arty.Api.Data.Tenant.Artimation;
public sealed record QueueArtimationRecipeTestRequest(Guid RequestId, Guid ExpectedConcurrencyToken, string Mode, string? NodeId,
    Guid ConnectionId, Guid ConnectionVersionId, string InitialVariablesJson, int TimeoutSeconds);
public sealed record ArtimationRecipeTestSnapshotPayload(Guid SnapshotId, Guid TargetOrganizationId, Guid RecipeId,
    Guid RequestedByUserId, Guid RecipeConcurrencyToken, ArtimationRecipeDraft Draft, string DraftFingerprint,
    ArtimationRecipeTestScope Scope, ArtimationExecutablePlan Plan, ArtimationConnectionVersionDescriptor Connection,
    ArtimationPinnedRuntimeContext Runtime, int TimeoutSeconds, DateTime CreatedAtUtc, DateTime AdmittedNotAfterUtc);
public sealed record ArtimationRecipeTestRunState(Guid Id, Guid RecipeId, Guid TargetOrganizationId, Guid SnapshotId,
    Guid ExecutionId, string Mode, string? NodeId, string DraftFingerprint, string ScopeFingerprint, string State,
    DateTime CreatedAtUtc, DateTime AdmittedNotAfterUtc, DateTime? StartedAtUtc, DateTime? CompletedAtUtc,
    bool CancellationRequested, string? FailureCode, string? CompletionFingerprint, Guid ConcurrencyToken);
