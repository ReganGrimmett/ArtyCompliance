using Arty.Application.Dashboard;
using Arty.Application.Dashboard.Contracts;
using Xunit;

namespace Arty.Application.Tests.Dashboard;

public sealed class DashboardReadServiceTests
{

    [Fact]
    public async Task Returns_dashboard_for_target_organization()
    {
        var service =
            new DashboardReadService();


        var targetOrganizationId =
            Guid.NewGuid();


        var actorOrganizationId =
            Guid.NewGuid();


        var result =
            await service.GetDashboardAsync(
                new GetDashboardRequest(
                    new DashboardSecurityContext
                    {
                        ActorOrganizationId =
                            actorOrganizationId,

                        TargetOrganizationId =
                            targetOrganizationId,

                        IsProviderAccess =
                            true
                    }),
                CancellationToken.None);


        Assert.Equal(
            targetOrganizationId,
            result.OrganizationId);
    }


    [Fact]
    public async Task Generates_read_model_timestamp()
    {
        var service =
            new DashboardReadService();


        var result =
            await service.GetDashboardAsync(
                new GetDashboardRequest(
                    new DashboardSecurityContext
                    {
                        ActorOrganizationId =
                            Guid.NewGuid(),

                        TargetOrganizationId =
                            Guid.NewGuid(),

                        IsProviderAccess =
                            false
                    }),
                CancellationToken.None);


        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);
    }
}
