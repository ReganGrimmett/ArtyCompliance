namespace Arty.Api.Services.Administration;

public sealed record ApplicationUserSyncAuthorityOption(
    Guid IdentityProviderId,
    string DisplayName);

public sealed record ApplicationUserSyncConnectionOption(
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string DisplayName,
    int VersionNumber,
    string CloudEnvironment);

public sealed record ApplicationUserSyncRoleOption(
    Guid RoleId,
    string DisplayName,
    string? Description);

public sealed record ApplicationUserSyncConfigurationOptionsResult(
    string TargetKind,
    Guid TargetId,
    Guid EnterpriseApplicationId,
    string EnterpriseApplicationName,
    IReadOnlyList<ApplicationUserSyncAuthorityOption> Authorities,
    IReadOnlyList<ApplicationUserSyncConnectionOption> Connections,
    IReadOnlyList<ApplicationUserSyncRoleOption> Roles);

public sealed record ApplicationUserSyncConnectionCatalogItem(
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionKey,
    int VersionNumber,
    string CloudEnvironment,
    Guid DirectoryTenantId);

public interface IApplicationUserSyncConfigurationCatalog
{
    Task<IReadOnlyList<ApplicationUserSyncConnectionCatalogItem>> ListConnectionsAsync(
        Guid targetOrganizationId,
        CancellationToken cancellationToken = default);
}
