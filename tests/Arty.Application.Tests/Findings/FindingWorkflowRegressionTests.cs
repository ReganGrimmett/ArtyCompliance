using Arty.Application.Findings;
using Arty.Application.Findings.Contracts;
using Xunit;


namespace Arty.Application.Tests.Findings;


public sealed class FindingWorkflowRegressionTests
{

    [Fact]
    public async Task Finding_can_move_through_remediation_flow()
    {

        var service =
            new FindingLifecycleService();


        var remediation =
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



        var resolved =
            await service.TransitionAsync(
                new FindingTransitionRequest
                {

                    FindingId =
                        remediation.FindingId,

                    CurrentStatus =
                        FindingLifecycleStatus.InRemediation,

                    RequestedStatus =
                        FindingLifecycleStatus.Resolved,

                    ActorOrganizationId =
                        Guid.NewGuid()

                },
                CancellationToken.None);



        Assert.Equal(
            FindingLifecycleStatus.Resolved,
            resolved.NewStatus);

    }



    [Fact]
    public async Task Closed_findings_cannot_be_reopened()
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
                        FindingLifecycleStatus.Closed,

                    RequestedStatus =
                        FindingLifecycleStatus.Open,

                    ActorOrganizationId =
                        Guid.NewGuid()

                },
                CancellationToken.None));

    }

}
