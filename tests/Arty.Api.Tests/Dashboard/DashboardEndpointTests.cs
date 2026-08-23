using Xunit;

namespace Arty.Api.Tests.Dashboard;

public class DashboardEndpointTests
{
    [Fact]
    public void DashboardEndpointClass_ShouldExist()
    {
        Assert.True(
            typeof(
                Arty.Api.Endpoints.DashboardEndpoints)
                .IsClass);
    }
}
