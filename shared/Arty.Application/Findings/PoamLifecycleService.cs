using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings;


public sealed class PoamLifecycleService :
    IPoamLifecycleService
{


    private static readonly IReadOnlyDictionary<
        PoamLifecycleStatus,
        PoamLifecycleStatus[]>
        AllowedTransitions =
            new Dictionary<
                PoamLifecycleStatus,
                PoamLifecycleStatus[]>
            {

                {
                    PoamLifecycleStatus.Planned,
                    new[]
                    {
                        PoamLifecycleStatus.InProgress,
                        PoamLifecycleStatus.AcceptedRisk
                    }
                },


                {
                    PoamLifecycleStatus.InProgress,
                    new[]
                    {
                        PoamLifecycleStatus.AwaitingValidation,
                        PoamLifecycleStatus.AcceptedRisk
                    }
                },


                {
                    PoamLifecycleStatus.AwaitingValidation,
                    new[]
                    {
                        PoamLifecycleStatus.Completed
                    }
                },


                {
                    PoamLifecycleStatus.Completed,
                    new[]
                    {
                        PoamLifecycleStatus.Closed
                    }
                },


                {
                    PoamLifecycleStatus.AcceptedRisk,
                    new[]
                    {
                        PoamLifecycleStatus.Closed
                    }
                },


                {
                    PoamLifecycleStatus.Closed,
                    Array.Empty<PoamLifecycleStatus>()
                }

            };



    public Task<PoamItemReadModel> UpdateStatusAsync(
        UpdatePoamStatusRequest request,
        CancellationToken cancellationToken)
    {

        if(
            !AllowedTransitions[
                request.CurrentStatus]
            .Contains(
                request.RequestedStatus))
        {
            throw new InvalidOperationException(
                $"Invalid POA&M transition {request.CurrentStatus} -> {request.RequestedStatus}");
        }



        return Task.FromResult(
            new PoamItemReadModel
            {

                PoamId =
                    request.PoamId,

                OrganizationId =
                    request.ActorOrganizationId,

                FindingId =
                    Guid.Empty,

                Title =
                    "POA&M remediation item",

                Status =
                    request.RequestedStatus,

                CompletionPercent =
                    request.RequestedStatus ==
                    PoamLifecycleStatus.Completed
                        ? 100
                        : 0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
