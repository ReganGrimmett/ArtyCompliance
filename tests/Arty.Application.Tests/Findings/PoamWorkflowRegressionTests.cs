using Arty.Application.Findings;
using Arty.Application.Findings.Contracts;
using Xunit;


namespace Arty.Application.Tests.Findings;


public sealed class PoamWorkflowRegressionTests
{

    [Fact]
    public async Task Planned_poam_can_start_remediation()
    {

        var service =
            new PoamLifecycleService();


        var result =
            await service.UpdateStatusAsync(
                new UpdatePoamStatusRequest
                {

                    PoamId =
                        Guid.NewGuid(),

                    CurrentStatus =
                        PoamLifecycleStatus.Planned,

                    RequestedStatus =
                        PoamLifecycleStatus.InProgress,

                    ActorOrganizationId =
                        Guid.NewGuid()

                },
                CancellationToken.None);



        Assert.Equal(
            PoamLifecycleStatus.InProgress,
            result.Status);

    }



    [Fact]
    public async Task Completed_poam_can_close()
    {

        var service =
            new PoamLifecycleService();


        var result =
            await service.UpdateStatusAsync(
                new UpdatePoamStatusRequest
                {

                    PoamId =
                        Guid.NewGuid(),

                    CurrentStatus =
                        PoamLifecycleStatus.Completed,

                    RequestedStatus =
                        PoamLifecycleStatus.Closed,

                    ActorOrganizationId =
                        Guid.NewGuid()

                },
                CancellationToken.None);



        Assert.Equal(
            PoamLifecycleStatus.Closed,
            result.Status);

    }

}
