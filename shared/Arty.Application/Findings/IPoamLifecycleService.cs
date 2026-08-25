using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings;


public interface IPoamLifecycleService
{

    Task<PoamItemReadModel> UpdateStatusAsync(
        UpdatePoamStatusRequest request,
        CancellationToken cancellationToken);

}
