using Arty.Contracts.Identity;
using Arty.Contracts.Organizations;

namespace Arty.Api.Services.Authentication;

public interface IEntraOrganizationResolver
{
    Task<IReadOnlyList<OrganizationResponse>> GetOrganizationsAsync(
        string userId,
        string tenantId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkspaceContextResponse>> GetWorkspacesAsync(
        string userId,
        string tenantId,
        CancellationToken cancellationToken = default);
}