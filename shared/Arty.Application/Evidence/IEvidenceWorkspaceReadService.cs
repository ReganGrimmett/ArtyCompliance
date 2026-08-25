using Arty.Application.Evidence.Contracts;


namespace Arty.Application.Evidence;


public interface IEvidenceWorkspaceReadService
{

    Task<EvidenceWorkspaceReadModel> GetAsync(
        GetEvidenceWorkspaceRequest request,
        CancellationToken cancellationToken);

}
