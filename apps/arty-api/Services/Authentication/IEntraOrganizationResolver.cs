using Arty.Contracts.Organizations;

namespace Arty.Api.Services.Authentication;

public interface IEntraOrganizationResolver
{
    Task<IReadOnlyList<OrganizationResponse>> GetOrganizationsAsync(
        string userId,
        string tenantId,
        CancellationToken cancellationToken = default);
}
