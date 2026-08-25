using Arty.Application.ProviderOperations.Contracts;


namespace Arty.Application.ProviderOperations;


public interface IProviderResourceManagementService
{

    Task<ProviderResourceAssignmentReadModel> AssignAsync(
        CreateProviderAssignmentRequest request,
        CancellationToken cancellationToken);



    Task<ProviderWorkloadReadModel> GetWorkloadAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken);

}
