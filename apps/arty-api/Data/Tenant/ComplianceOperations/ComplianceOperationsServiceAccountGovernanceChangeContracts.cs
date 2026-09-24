using System.Security.Cryptography;
using System.Text;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class
    ComplianceOperationsServiceAccountGovernanceChangeContracts
{
    public const string ChangeType =
        "service-accounts.governance-changed";

    public const string SourceKey =
        "ComplianceOperationsGovernance";

    public const string SourceAuthorityKey =
        "System";

    public static string BuildIdempotencyKey(
        Guid governanceHistoryId)
    {
        if (governanceHistoryId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(governanceHistoryId));
        }

        return
            $"service-account-governance:{governanceHistoryId:N}:{ChangeType}";
    }

    public static string ComputeTransitionFingerprint(
        Guid governanceHistoryId,
        Guid complianceUserId,
        string beforeSnapshotJson,
        string afterSnapshotJson)
    {
        if (
            governanceHistoryId == Guid.Empty ||
            complianceUserId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(governanceHistoryId));
        }

        var material =
            string.Join(
                "|",
                ChangeType,
                governanceHistoryId.ToString("D"),
                complianceUserId.ToString("D"),
                beforeSnapshotJson,
                afterSnapshotJson);

        return Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        material)))
            .ToLowerInvariant();
    }

    public static bool IsServiceAccountGovernanceLineage(
        ComplianceNormalizedChange change)
    {
        ArgumentNullException.ThrowIfNull(
            change);

        // STEP240OBR32FC1_IsServiceAccountGovernanceLineage
        if (ComplianceOperationsClassificationChangeContracts.HasClassificationReference(change))
        {
            return false;
        }


        return
            change.ServiceAccountGovernanceHistoryId.HasValue &&
            !change.SoftwareGovernanceHistoryId.HasValue &&
            !change.AutomationConditionId.HasValue &&
            !change.SourceBindingId.HasValue &&
            !change.BeforeObservationId.HasValue &&
            !change.TriggerObservationId.HasValue &&
            string.Equals(
                change.SourceKey,
                SourceKey,
                StringComparison.Ordinal) &&
            string.Equals(
                change.SourceAuthorityKey,
                SourceAuthorityKey,
                StringComparison.Ordinal);
    }
}
