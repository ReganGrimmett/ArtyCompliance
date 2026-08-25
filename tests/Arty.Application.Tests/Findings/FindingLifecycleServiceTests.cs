using Arty.Application.Findings;
using Arty.Application.Findings.Contracts;
using Xunit;


namespace Arty.Application.Tests.Findings;


public sealed class FindingLifecycleServiceTests
{

    [Fact]
    public async Task Allows_open_to_remediation()
    {

        var service =
            new FindingLifecycleService();


        var result =
            await service.TransitionAsync(
                new FindingTransitionRequest
                {

                    FindingId =
                        Guid.NewGuid(),

                    CurrentStatus =
                        FindingLifecycleStatus.Open,

                    RequestedStatus =
                        FindingLifecycleStatus.InRemediation,

                    ActorOrganizationId =
                        Guid.NewGuid()

                },
                CancellationToken.None);


        Assert.Equal(
            FindingLifecycleStatus.InRemediation,
            result.NewStatus);

    }



    [Fact]
    public async Task Rejects_invalid_transition()
    {

        var service =
            new FindingLifecycleService();


        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await service.TransitionAsync(
                    new FindingTransitionRequest
                    {

                        FindingId =
                            Guid.NewGuid(),

                        CurrentStatus =
                            FindingLifecycleStatus.Open,

                        RequestedStatus =
                            FindingLifecycleStatus.Closed,

                        ActorOrganizationId =
                            Guid.NewGuid()

                    },
                    CancellationToken.None));

    }

}
