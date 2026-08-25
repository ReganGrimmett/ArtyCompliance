using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings;


public interface IFindingLifecycleService
{

    Task<FindingTransitionResult> TransitionAsync(
        FindingTransitionRequest request,
        CancellationToken cancellationToken);

}
