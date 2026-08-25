using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings;


public sealed class FindingLifecycleService :
    IFindingLifecycleService
{


    private static readonly IReadOnlyDictionary<
        FindingLifecycleStatus,
        FindingLifecycleStatus[]>
        AllowedTransitions =
            new Dictionary<
                FindingLifecycleStatus,
                FindingLifecycleStatus[]>
            {

                {
                    FindingLifecycleStatus.Open,
                    new[]
                    {
                        FindingLifecycleStatus.InRemediation,
                        FindingLifecycleStatus.AcceptedRisk
                    }
                },


                {
                    FindingLifecycleStatus.InRemediation,
                    new[]
                    {
                        FindingLifecycleStatus.Resolved,
                        FindingLifecycleStatus.AcceptedRisk
                    }
                },


                {
                    FindingLifecycleStatus.AcceptedRisk,
                    new[]
                    {
                        FindingLifecycleStatus.Closed
                    }
                },


                {
                    FindingLifecycleStatus.Resolved,
                    new[]
                    {
                        FindingLifecycleStatus.Closed
                    }
                },


                {
                    FindingLifecycleStatus.Closed,
                    Array.Empty<FindingLifecycleStatus>()
                }

            };



    public Task<FindingTransitionResult> TransitionAsync(
        FindingTransitionRequest request,
        CancellationToken cancellationToken)
    {

        if(
            !AllowedTransitions[
                request.CurrentStatus]
            .Contains(
                request.RequestedStatus))
        {

            throw new InvalidOperationException(
                $"Invalid finding transition: {request.CurrentStatus} -> {request.RequestedStatus}");

        }



        return Task.FromResult(
            new FindingTransitionResult
            {

                FindingId =
                    request.FindingId,


                PreviousStatus =
                    request.CurrentStatus,


                NewStatus =
                    request.RequestedStatus,


                TransitionedAtUtc =
                    DateTime.UtcNow

            });

    }

}
