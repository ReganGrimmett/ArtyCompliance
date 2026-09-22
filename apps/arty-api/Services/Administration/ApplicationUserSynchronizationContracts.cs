namespace Arty.Api.Services.Administration;

public static class ApplicationUserSyncRunStatuses
{
    public const string Running = "Running";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
}

public sealed record SynchronizeApplicationUsersRequest(
    Guid IdempotencyKey,
    Guid ExpectedSourceConcurrencyToken,
    string Reason);

public sealed record ApplicationUserSynchronizationRunResult(
    string TargetKind,
    Guid TargetId,
    Guid SourceId,
    Guid RunId,
    Guid SourceVersionId,
    int SourceVersionNumber,
    string Status,
    DateTime StartedAtUtc,
    DateTime? CompletedAtUtc,
    int ObservedUserCount,
    int EligibleDirectoryUserCount,
    int CreatedUserCount,
    int UpdatedUserCount,
    int CreatedIdentityCount,
    int CreatedMembershipCount,
    int RemovedMembershipCount,
    int PreservedMembershipCount,
    int CanonicalInactiveUserCount,
    int DisabledDirectoryUserCount,
    int CurrentPrincipalCount,
    int PagesRead,
    int IgnoredServicePrincipalAssignments,
    int IgnoredNonUserGroupMembers,
    int? FailureStatusCode,
    string? FailureCode,
    string? FailureMessage,
    bool WasReplay);

public sealed record ApplicationUserSynchronizationRunsResult(
    string TargetKind,
    Guid TargetId,
    Guid SourceId,
    IReadOnlyList<ApplicationUserSynchronizationRunResult> Items);

public sealed record ApplicationUserSynchronizationHealthResult(
    string TargetKind,
    Guid TargetId,
    Guid SourceId,
    string ConfigurationStatus,
    int CurrentVersionNumber,
    Guid SourceConcurrencyToken,
    string RunStatus,
    DateTime? LastStartedAtUtc,
    DateTime? LastCompletedAtUtc,
    DateTime? LastSucceededAtUtc,
    int CurrentPrincipalCount,
    int? FailureStatusCode,
    string? FailureCode,
    string? FailureMessage);
