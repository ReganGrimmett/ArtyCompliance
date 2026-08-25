using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings;


public interface IFindingWorkspaceReadService
{

    Task<FindingWorkspaceReadModel> GetAsync(
        GetFindingWorkspaceRequest request,
        CancellationToken cancellationToken);

}
