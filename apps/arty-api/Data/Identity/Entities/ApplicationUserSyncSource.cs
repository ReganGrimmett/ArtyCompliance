namespace Arty.Api.Data.Identity.Entities;

/// <summary>Control-plane source approval; not another user or credential store.</summary>
public sealed class ApplicationUserSyncSource
{
    public Guid Id { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public Guid IdentityProviderId { get; set; }
    public Guid EnterpriseApplicationId { get; set; }
    public int CurrentVersionNumber { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>Append-only approval evidence. Existing versions are never edited by the service.</summary>
public sealed class ApplicationUserSyncSourceVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public int VersionNumber { get; set; }
    public Guid IdempotencyKey { get; set; }
    public string RequestFingerprint { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public Guid ConnectionId { get; set; }
    public Guid ConnectionVersionId { get; set; }
    public string ConnectionFingerprint { get; set; } = string.Empty;
    public Guid DirectoryTenantId { get; set; }
    public string AuthorityIssuer { get; set; } = string.Empty;
    public Guid ServicePrincipalId { get; set; }
    public string ApplicationName { get; set; } = string.Empty;
    public bool AssignmentRequired { get; set; }
    public Guid InitialRoleId { get; set; }
    public string InitialRoleName { get; set; } = string.Empty;
    public string RolePermissionsFingerprint { get; set; } = string.Empty;
    public DateTime AssignmentPreviewCompletedAtUtc { get; set; }
    public Guid ApprovedByUserId { get; set; }
    public Guid? ActorOrganizationId { get; set; }
    public string AccessPath { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Durable synchronization execution and health evidence.</summary>
public sealed class ApplicationUserSyncRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public Guid SourceVersionId { get; set; }
    public int SourceVersionNumber { get; set; }
    public Guid SourceConcurrencyToken { get; set; }
    public Guid IdempotencyKey { get; set; }
    public string RequestFingerprint { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public Guid RequestedByUserId { get; set; }
    public Guid? ActorOrganizationId { get; set; }
    public string AccessPath { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int ObservedUserCount { get; set; }
    public int EligibleDirectoryUserCount { get; set; }
    public int CreatedUserCount { get; set; }
    public int UpdatedUserCount { get; set; }
    public int CreatedIdentityCount { get; set; }
    public int CreatedMembershipCount { get; set; }
    public int RemovedMembershipCount { get; set; }
    public int PreservedMembershipCount { get; set; }
    public int CanonicalInactiveUserCount { get; set; }
    public int DisabledDirectoryUserCount { get; set; }
    public int CurrentPrincipalCount { get; set; }
    public int PagesRead { get; set; }
    public int IgnoredServicePrincipalAssignments { get; set; }
    public int IgnoredNonUserGroupMembers { get; set; }
    public int? FailureStatusCode { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureMessage { get; set; }
}

/// <summary>
/// Source-owned reconciliation state. It records provenance without turning
/// Microsoft application roles into Arty authorization roles.
/// </summary>
public sealed class ApplicationUserSyncManagedPrincipal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public Guid DirectoryObjectId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid? MembershipId { get; set; }
    public bool OwnsMembership { get; set; }
    public Guid? ManagedRoleId { get; set; }
    public bool IsCurrent { get; set; }
    public bool DirectoryAccountEnabled { get; set; }
    public Guid FirstSeenRunId { get; set; }
    public Guid LastSeenRunId { get; set; }
    public DateTime FirstSeenAtUtc { get; set; }
    public DateTime LastSeenAtUtc { get; set; }
    public DateTime? RemovedAtUtc { get; set; }
}
