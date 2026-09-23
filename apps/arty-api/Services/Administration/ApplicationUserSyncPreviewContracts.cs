using System.Text.Json;
using Arty.Api.Services.ComplianceOperations.Microsoft;

namespace Arty.Api.Services.Administration;

/// <summary>
/// A candidate source for a read-only preview, NOT an approved synchronization
/// configuration. Applying a preview supplied by a client is never supported.
/// </summary>
public sealed record ApplicationUserSyncPreviewRequest(
    Guid IdentityProviderId,
    Guid EnterpriseApplicationId,
    Guid ConnectionId,
    Guid ConnectionVersionId);

public sealed record ApplicationUserAssignmentOrigin(
    string AssignmentId,
    Guid ApplicationRoleId,
    string ApplicationRoleName,
    string? ApplicationRoleValue,
    Guid? AssignedGroupId,
    string? AssignedGroupName);

public sealed record ApplicationUserAssignedIdentity(
    Guid ObjectId,
    string DisplayName,
    string? Email,
    string? UserPrincipalName,
    bool AccountEnabled,
    IReadOnlyList<ApplicationUserAssignmentOrigin> Origins);

public sealed record ApplicationUserAssignmentSnapshot(
    Guid ApplicationId,
    Guid ServicePrincipalId,
    string ApplicationName,
    bool ApplicationEnabled,
    bool AssignmentRequired,
    DateTime StartedAtUtc,
    DateTime CompletedAtUtc,
    int PagesRead,
    int IgnoredServicePrincipalAssignments,
    int IgnoredNonUserGroupMembers,
    IReadOnlyList<ApplicationUserAssignedIdentity> Users);

public sealed record ApplicationUserSyncPreviewItem(
    Guid DirectoryObjectId,
    string DisplayName,
    string? Email,
    string? UserPrincipalName,
    bool DirectoryAccountEnabled,
    string TargetDirectoryState,
    string? TargetUserId,
    IReadOnlyList<ApplicationUserAssignmentOrigin> AssignmentOrigins);

public sealed record ApplicationUserSyncPreviewResult(
    string TargetKind,
    Guid TargetId,
    Guid IdentityProviderId,
    Guid EnterpriseApplicationId,
    Guid ServicePrincipalId,
    string ApplicationName,
    bool ApplicationEnabled,
    bool AssignmentRequired,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    DateTime StartedAtUtc,
    DateTime CompletedAtUtc,
    int PagesRead,
    int IgnoredServicePrincipalAssignments,
    int IgnoredNonUserGroupMembers,
    IReadOnlyList<ApplicationUserSyncPreviewItem> Users)
{
    public string Mode => "PreviewOnly";
    public string Coverage => "ExplicitAssignmentsAndDirectGroupMembers";
    public bool AllRequestedPagesRead => true;
    public bool IsTransactionalDirectorySnapshot => false;
    public bool CanApply => false;
    public bool ApplicationIdentitiesChanged => false;
    public bool RoleAssignmentsChanged => false;
}

public sealed record ApplicationUserSyncPreviewLimits(
    int MaximumPages = 2000,
    int MaximumUsers = 10000,
    int MaximumAssignments = 20000,
    int MaximumOrigins = 50000);

public interface IApplicationUserAssignmentPages
{
    Task<ComplianceMicrosoftGraphPage> ReadAsync(
        ComplianceMicrosoftResolvedConnection connection,
        IReadOnlyCollection<string> permissions,
        ComplianceMicrosoftExecutionContext execution,
        Uri uri,
        CancellationToken cancellationToken);
}

/// <summary>Adapter only. The existing governed transport owns tokens, retry,
/// response-size limits, and approved-cloud enforcement.</summary>
public sealed class ApplicationUserAssignmentPages(ComplianceMicrosoftGraphClient graph)
    : IApplicationUserAssignmentPages
{
    public Task<ComplianceMicrosoftGraphPage> ReadAsync(
        ComplianceMicrosoftResolvedConnection connection,
        IReadOnlyCollection<string> permissions,
        ComplianceMicrosoftExecutionContext execution,
        Uri uri,
        CancellationToken cancellationToken) =>
        graph.GetPageAsync(connection, permissions, execution, uri, cancellationToken);
}

public interface IApplicationUserSyncConnectionResolver
{
    Task<ComplianceMicrosoftResolvedConnection> ResolveAsync(
        Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        CancellationToken cancellationToken);

    Task<ComplianceMicrosoftResolvedConnection>
        ResolveForScheduledSynchronizationAsync(
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken);
}
