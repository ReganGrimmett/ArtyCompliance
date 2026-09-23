namespace Arty.Api.Services.Administration;

public sealed record ApproveApplicationUserSyncSourceRequest(
    Guid IdempotencyKey,
    Guid? ExpectedConcurrencyToken,
    Guid IdentityProviderId,
    Guid EnterpriseApplicationId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    Guid InitialRoleId,
    string Reason);

public sealed record DisableApplicationUserSyncSourceRequest(
    Guid IdempotencyKey,
    Guid ExpectedConcurrencyToken,
    string Reason);

public sealed record ApplicationUserSyncSourceVersionResult(
    Guid Id,
    int VersionNumber,
    bool IsEnabled,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid DirectoryTenantId,
    string AuthorityIssuer,
    Guid ServicePrincipalId,
    string ApplicationName,
    bool AssignmentRequired,
    Guid InitialRoleId,
    string InitialRoleName,
    string RolePermissionsFingerprint,
    DateTime AssignmentPreviewCompletedAtUtc,
    Guid ApprovedByUserId,
    Guid? ActorOrganizationId,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    string Reason,
    DateTime CreatedAtUtc);

public sealed record ApplicationUserSyncSourceResult(
    string TargetKind,
    Guid TargetId,
    Guid SourceId,
    Guid IdentityProviderId,
    Guid EnterpriseApplicationId,
    Guid ConcurrencyToken,
    int CurrentVersionNumber,
    ApplicationUserSyncSourceVersionResult Version)
{
    public string ConfigurationStatus => Version.IsEnabled ? "Approved" : "Disabled";
    // Configuration approval is not collection, provisioning, or a health check.
    public bool ProvisioningPerformedByThisOperation => false;
}

public sealed record ApplicationUserSyncSourceChangeResult(
    ApplicationUserSyncSourceResult Source,
    ApplicationUserSyncSourceVersionResult AppliedVersion,
    bool WasReplay);

public sealed record ApplicationUserSyncSourcesResult(
    string TargetKind,
    Guid TargetId,
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<ApplicationUserSyncSourceResult> Items);

public sealed record ApplicationUserSyncSourceHistoryResult(
    string TargetKind,
    Guid TargetId,
    Guid SourceId,
    IReadOnlyList<ApplicationUserSyncSourceVersionResult> Items,
    int? NextBeforeVersion);

public interface IApplicationUserSyncPreviewService
{
    Task<ApplicationUserSyncPreviewResult> PreviewAsync(
        ApplicationUserDirectoryTarget target,
        ApplicationUserSyncPreviewRequest request,
        CancellationToken cancellationToken = default);

    Task<ApplicationUserSyncPreviewResult> PreviewScheduledAsync(
        ApplicationUserDirectoryTarget target,
        ApplicationUserSyncPreviewRequest request,
        CancellationToken cancellationToken = default);}
