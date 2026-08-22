using System.Text.RegularExpressions;

namespace Arty.Application.ProviderOperations;

public static class OrganizationDataHostingModels
{
    public const string Hosted =
        "Hosted";

    public const string ProviderManaged =
        "ProviderManaged";

    public const string OrganizationManaged =
        "OrganizationManaged";
}

public static class OrganizationDataInstancePurposes
{
    public const string Working =
        "Working";

    public const string Replica =
        "Replica";

    public const string Retained =
        "Retained";
}

public static class OrganizationDataInstanceLifecycleStates
{
    public const string Syncing =
        "Syncing";

    public const string Ready =
        "Ready";

    public const string Stale =
        "Stale";

    public const string Failed =
        "Failed";

    public const string Retired =
        "Retired";
}

public static class OrganizationAuthorityStatuses
{
    public const string Stable =
        "Stable";

    public const string Transitioning =
        "Transitioning";

    public const string ReconciliationRequired =
        "ReconciliationRequired";
}

public static class OrganizationAuthorityTransitionStates
{
    public const string Requested =
        "Requested";

    public const string Validated =
        "Validated";

    public const string ReconciliationRequired =
        "ReconciliationRequired";

    public const string Committed =
        "Committed";

    public const string Cancelled =
        "Cancelled";
}

public static class OrganizationReplicaStatuses
{
    public const string Healthy =
        "Healthy";

    public const string Lagging =
        "Lagging";

    public const string Diverged =
        "Diverged";
}

public static class OrganizationAuthorityReconciliationActions
{
    public const string RestoreSource =
        "RestoreSource";

    public const string ProceedToTarget =
        "ProceedToTarget";
}

public sealed record RegisterOrganizationReplicaRequest(
    Guid IdempotencyKey,
    string HostingModel,
    string ServerHost,
    string DatabaseName,
    string StorageBindingKey,
    Guid? ProviderOrganizationId,
    string? DatabaseCredentialReference = null);

public sealed record ReportOrganizationReplicaCheckpointRequest(
    Guid IdempotencyKey,
    long ExpectedAuthorityEpoch,
    long SourceSequence,
    long ReplicaSequence,
    string SourceFingerprint,
    string ReplicaFingerprint);

public sealed record BeginOrganizationAuthorityTransitionRequest(
    Guid IdempotencyKey,
    Guid ToInstanceId,
    long ExpectedAuthorityEpoch,
    Guid ExpectedAuthorityConcurrencyToken,
    string Reason);

public sealed record OrganizationAuthorityTransitionCommandRequest(
    Guid IdempotencyKey,
    Guid ExpectedAuthorityConcurrencyToken,
    Guid ExpectedTransitionConcurrencyToken);

public sealed record ReconcileOrganizationAuthorityTransitionRequest(
    Guid IdempotencyKey,
    Guid ExpectedAuthorityConcurrencyToken,
    Guid ExpectedTransitionConcurrencyToken,
    string Action,
    string Reason);

public sealed record OrganizationDataInstanceSummary(
    Guid Id,
    Guid OrganizationId,
    Guid? ProviderOrganizationId,
    string HostingModel,
    string Purpose,
    string LifecycleState,
    string StorageBindingKey,
    Guid? SourceInstanceId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    Guid ConcurrencyToken);

public sealed record OrganizationReplicaCheckpointSummary(
    Guid Id,
    Guid ReplicaInstanceId,
    Guid SourceAuthorityInstanceId,
    long AuthorityEpoch,
    long SourceSequence,
    long ReplicaSequence,
    string Status,
    DateTime ObservedAtUtc);

public sealed record OrganizationAuthorityTransitionSummary(
    Guid Id,
    Guid OrganizationId,
    Guid FromInstanceId,
    Guid ToInstanceId,
    long ExpectedAuthorityEpoch,
    long TransitionEpoch,
    string State,
    string Reason,
    string? ReconciliationAction,
    DateTime RequestedAtUtc,
    DateTime? ValidatedAtUtc,
    DateTime? ReconciledAtUtc,
    DateTime? CommittedAtUtc,
    DateTime? CancelledAtUtc,
    Guid ConcurrencyToken);

public sealed record OrganizationAuthoritySummary(
    Guid OrganizationId,
    Guid CurrentInstanceId,
    long AuthorityEpoch,
    string Status,
    Guid? PendingTransitionId,
    DateTime EstablishedAtUtc,
    DateTime UpdatedAtUtc,
    Guid ConcurrencyToken,
    IReadOnlyList<OrganizationDataInstanceSummary> Instances,
    OrganizationReplicaCheckpointSummary? LatestReplicaCheckpoint);

public static class Step181ProviderOperationsRules
{
    private static readonly Regex HostPattern =
        new(
            "^[A-Za-z0-9](?:[A-Za-z0-9.-]{0,252}[A-Za-z0-9])?$",
            RegexOptions.Compiled);

    private static readonly Regex DatabasePattern =
        new(
            "^[A-Za-z0-9][A-Za-z0-9_]{0,199}$",
            RegexOptions.Compiled);

    private static readonly Regex StorageBindingPattern =
        new(
            "^[A-Za-z0-9][A-Za-z0-9._:/-]{0,199}$",
            RegexOptions.Compiled);

    private static readonly Regex Sha256Pattern =
        new(
            "^[a-fA-F0-9]{64}$",
            RegexOptions.Compiled);

    public static string NormalizeHostingModel(
        string value)
    {
        if (string.Equals(
                value,
                OrganizationDataHostingModels.ProviderManaged,
                StringComparison.OrdinalIgnoreCase))
        {
            return OrganizationDataHostingModels.ProviderManaged;
        }

        if (string.Equals(
                value,
                OrganizationDataHostingModels.OrganizationManaged,
                StringComparison.OrdinalIgnoreCase))
        {
            return OrganizationDataHostingModels.OrganizationManaged;
        }

        if (string.Equals(
                value,
                OrganizationDataHostingModels.Hosted,
                StringComparison.OrdinalIgnoreCase))
        {
            return OrganizationDataHostingModels.Hosted;
        }

        throw new ArgumentException(
            "Unsupported Organization data hosting model.",
            nameof(value));
    }

    public static string RequireServerHost(
        string value)
    {
        var normalized =
            RequireText(
                value,
                254,
                "Server host");

        if (
            normalized.Contains("://",
                StringComparison.Ordinal) ||
            normalized.Contains('/',
                StringComparison.Ordinal) ||
            normalized.Contains('\\',
                StringComparison.Ordinal) ||
            normalized.Contains(';',
                StringComparison.Ordinal) ||
            !HostPattern.IsMatch(normalized))
        {
            throw new ArgumentException(
                "Server host is invalid.",
                nameof(value));
        }

        return normalized.ToLowerInvariant();
    }

    public static string RequireDatabaseName(
        string value)
    {
        var normalized =
            RequireText(
                value,
                200,
                "Database name");

        if (!DatabasePattern.IsMatch(
                normalized))
        {
            throw new ArgumentException(
                "Database name is invalid.",
                nameof(value));
        }

        return normalized;
    }

    public static string RequireStorageBindingKey(
        string value)
    {
        var normalized =
            RequireText(
                value,
                200,
                "Storage binding key");

        if (!StorageBindingPattern.IsMatch(
                normalized))
        {
            throw new ArgumentException(
                "Storage binding key is invalid.",
                nameof(value));
        }

        return normalized;
    }

    public static string RequireReason(
        string value)
    {
        return RequireText(
            value,
            1000,
            "Reason");
    }

    public static string RequireFingerprint(
        string value)
    {
        var normalized =
            RequireText(
                value,
                64,
                "Replica fingerprint")
                .ToLowerInvariant();

        if (!Sha256Pattern.IsMatch(
                normalized))
        {
            throw new ArgumentException(
                "Replica fingerprint must be a SHA-256 hexadecimal value.",
                nameof(value));
        }

        return normalized;
    }

    public static string ClassifyReplica(
        long sourceSequence,
        long replicaSequence,
        string sourceFingerprint,
        string replicaFingerprint)
    {
        if (
            sourceSequence < 0 ||
            replicaSequence < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sourceSequence),
                "Replica sequences cannot be negative.");
        }

        var source =
            RequireFingerprint(
                sourceFingerprint);

        var replica =
            RequireFingerprint(
                replicaFingerprint);

        if (replicaSequence > sourceSequence)
        {
            return OrganizationReplicaStatuses.Diverged;
        }

        if (replicaSequence < sourceSequence)
        {
            return OrganizationReplicaStatuses.Lagging;
        }

        return string.Equals(
            source,
            replica,
            StringComparison.Ordinal)
                ? OrganizationReplicaStatuses.Healthy
                : OrganizationReplicaStatuses.Diverged;
    }

    public static string NormalizeReconciliationAction(
        string value)
    {
        if (string.Equals(
                value,
                OrganizationAuthorityReconciliationActions.RestoreSource,
                StringComparison.OrdinalIgnoreCase))
        {
            return OrganizationAuthorityReconciliationActions.RestoreSource;
        }

        if (string.Equals(
                value,
                OrganizationAuthorityReconciliationActions.ProceedToTarget,
                StringComparison.OrdinalIgnoreCase))
        {
            return OrganizationAuthorityReconciliationActions.ProceedToTarget;
        }

        throw new ArgumentException(
            "Unsupported authority reconciliation action.",
            nameof(value));
    }

    private static string RequireText(
        string value,
        int maximumLength,
        string name)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            throw new ArgumentException(
                $"{name} is required.");
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length >
                maximumLength ||
            normalized.Any(
                char.IsControl))
        {
            throw new ArgumentException(
                $"{name} is invalid.");
        }

        return normalized;
    }
}