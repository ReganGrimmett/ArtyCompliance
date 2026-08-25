using Arty.Application.Organizations.Contracts;

namespace Arty.Application.Organizations;

public interface IOrganizationWorkspaceReadService
{
    Task<OrganizationWorkspaceReadModel> GetAsync(
        GetOrganizationWorkspaceRequest request,
        CancellationToken cancellationToken);
}
