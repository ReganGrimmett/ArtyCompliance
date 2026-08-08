using Arty.Contracts.Organizations;

namespace Arty.Api.Services;

public interface IOrganizationProvisioningService
{
    Task<OrganizationResponse> CreateAsync(
        string userId,
        CreateOrganizationRequest request,
        CancellationToken cancellationToken = default);
}