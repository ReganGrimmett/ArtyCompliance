using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationHumanReviewSuspensionResult(
    ArtimationHumanReviewRequestSnapshot Request,
    ArtimationJobState Job,
    string AttemptState,
    bool CapacityReleaseConfirmed);

public sealed record ArtimationHumanReviewDispositionResult(
    ArtimationHumanReviewRequestSnapshot Request,
    ArtimationHumanReviewDecisionSnapshot Decision,
    ArtimationJobState Job,
    bool Replayed);

// STEP241D5EF_REVIEW_READ_CONTRACTS
public sealed record ArtimationHumanReviewReadItem(
    ArtimationHumanReviewRequestSnapshot Request,
    ArtimationHumanReviewDecisionSnapshot? Decision,
    ArtimationJobState Job,
    bool IsPending);

public sealed record ArtimationHumanReviewListResult(
    IReadOnlyList<ArtimationHumanReviewReadItem> Items,
    int Take);

public interface IArtimationReviewCapacityLeaseReleaser
{
    Task<bool> ReleaseAsync(
        Guid runnerInstanceId,
        Guid targetOrganizationId,
        Guid jobId,
        Guid attemptId,
        Guid leaseToken,
        string reason,
        CancellationToken cancellationToken = default);
}