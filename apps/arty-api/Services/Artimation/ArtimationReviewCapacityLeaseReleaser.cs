using Arty.Api.Data.Tenant.Artimation;

namespace Arty.Api.Services.Artimation;

/// <summary>
/// Narrow adapter used by the target-tenant review service. Tenant suspension
/// commits first; global runner capacity is released only afterward.
/// </summary>
public sealed class ArtimationReviewCapacityLeaseReleaser
    : IArtimationReviewCapacityLeaseReleaser
{
    private readonly ArtimationRunnerCapacityLeaseService _capacity;

    public ArtimationReviewCapacityLeaseReleaser(
        ArtimationRunnerCapacityLeaseService capacity)
    {
        _capacity = capacity ?? throw new ArgumentNullException(nameof(capacity));
    }

    public Task<bool> ReleaseAsync(
        Guid runnerInstanceId,
        Guid targetOrganizationId,
        Guid jobId,
        Guid attemptId,
        Guid leaseToken,
        string reason,
        CancellationToken cancellationToken = default) =>
        _capacity.ReleaseAsync(
            runnerInstanceId,
            targetOrganizationId,
            jobId,
            attemptId,
            leaseToken,
            reason,
            cancellationToken);
}