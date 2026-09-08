namespace Arty.Api.Data.Tenant.RichText;

public static class
    GovernedRichTextEditLeaseResourceTypes
{
    public const string ArtifactNarrative =
        "ArtifactNarrative";

    public const string AssessmentObjectiveNarrative =
        "AssessmentObjectiveNarrative";

    public static IReadOnlyList<string>
        All { get; } =
            new[]
            {
                ArtifactNarrative,
                AssessmentObjectiveNarrative
            };

    public static bool IsDefined(
        string? value) =>
        !string.IsNullOrWhiteSpace(
            value) &&
        All.Contains(
            value,
            StringComparer.Ordinal);
}

public static class
    GovernedRichTextEditLeaseReleaseReasons
{
    public const string ClientRelease =
        "ClientRelease";

    public const string Navigation =
        "Navigation";

    public const string Expired =
        "Expired";

    public const string ConflictRecovery =
        "ConflictRecovery";

    public static IReadOnlyList<string>
        All { get; } =
            new[]
            {
                ClientRelease,
                Navigation,
                Expired,
                ConflictRecovery
            };
}

public sealed record
    AcquireGovernedRichTextEditLeaseRequest(
        string ClientInstanceId,
        Guid? AssessmentId = null);

public sealed record
    GovernedRichTextEditLeaseHeartbeatRequest(
        Guid LeaseToken,
        string ClientInstanceId,
        Guid? AssessmentId = null);

public sealed record
    ReleaseGovernedRichTextEditLeaseRequest(
        Guid LeaseToken,
        string ClientInstanceId,
        Guid? AssessmentId = null,
        string? Reason = null);

public sealed record
    GovernedRichTextEditLeaseResult(
        Guid LeaseId,
        string ResourceType,
        Guid ResourceId,
        Guid? AssessmentId,
        Guid? LeaseToken,
        Guid HolderUserId,
        Guid? ActorOrganizationId,
        string AccessPath,
        string? Designation,
        DateTime AcquiredAtUtc,
        DateTime LastHeartbeatAtUtc,
        DateTime ExpiresAtUtc,
        DateTime? ReleasedAtUtc,
        string? ReleaseReason,
        bool IsActive,
        bool IsOwnedByCurrentClient);

public sealed class
    GovernedRichTextEditLeaseTenantException
    : Exception
{
    public GovernedRichTextEditLeaseTenantException(
        int statusCode,
        string code,
        string message,
        GovernedRichTextEditLeaseResult?
            lease = null,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;

        Lease =
            lease;
    }

    public int StatusCode { get; }

    public string Code { get; }

    public GovernedRichTextEditLeaseResult?
        Lease { get; }
}
