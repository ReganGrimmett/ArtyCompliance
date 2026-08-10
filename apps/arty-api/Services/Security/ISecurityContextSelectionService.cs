using Arty.Contracts.Identity;

namespace Arty.Api.Services.Security;

public interface ISecurityContextSelectionService
{
    Task<SecurityContextResponse?> SelectOrganizationAsync(
        string userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<SecurityContextResponse?> SelectEntraOrganizationAsync(
        string userId,
        string tenantId,
        Guid organizationId,
        CancellationToken cancellationToken = default);
}
