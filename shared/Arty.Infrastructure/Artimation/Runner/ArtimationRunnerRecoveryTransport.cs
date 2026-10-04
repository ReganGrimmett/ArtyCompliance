using Arty.Application.Artimation.Orchestration;

namespace Arty.Infrastructure.Artimation.Runner;

public sealed record ArtimationRunnerExpiryRecovery(int ExaminedCount, int RecoveredCount);
public sealed record ArtimationRunnerRequestSettlement(Guid RequestId, Guid TargetOrganizationId, Guid JobId,
    Guid AttemptId, Guid ExecutionId, Guid RunnerInstanceId, string LeaseFingerprint, string AttemptState, DateTime CompletedAtUtc);

// Optional recovery seam preserves compatibility of existing accepted-attempt transports.
public interface IArtimationRunnerRecoveryTransport
{
    Task<ArtimationRunnerExpiryRecovery> RecoverAsync(Guid target, CancellationToken ct = default);
    Task<ArtimationRunnerRequestSettlement?> ReadSettlementAsync(Guid target, Guid requestId, CancellationToken ct = default);
}
internal static class ArtimationRunnerRequestSettlementRules
{
    internal static void Require(ArtimationRunnerTargetSelector original, ArtimationRunnerRequestSettlement receipt,
        Guid runner, DateTime now)
    {
        if (receipt is null || original.Phase != ArtimationRunnerSelectorRules.NativeMayHaveBegun ||
            receipt.RequestId != original.RequestId || receipt.TargetOrganizationId != original.TargetOrganizationId ||
            receipt.JobId != original.JobId || receipt.AttemptId != original.AttemptId || receipt.ExecutionId != original.ExecutionId ||
            receipt.RunnerInstanceId != runner || receipt.LeaseFingerprint != original.LeaseFingerprint ||
            receipt.AttemptState is not (ArtimationAttemptStates.Succeeded or ArtimationAttemptStates.Failed or
                ArtimationAttemptStates.Cancelled or ArtimationAttemptStates.TimedOut or ArtimationAttemptStates.LeaseLost or ArtimationAttemptStates.ReviewPending) ||
            receipt.CompletedAtUtc.Kind != DateTimeKind.Utc || receipt.CompletedAtUtc == default || receipt.CompletedAtUtc > now)
            throw new ArtimationRunnerHostException("artimation.runner.host.settlement_mismatch");
    }
}