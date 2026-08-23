using Xunit;

namespace Arty.Api.Tests.Dashboard;

public class DashboardServiceTests
{
    [Fact]
    public void DashboardInfrastructure_ShouldExist()
    {
        Assert.True(
            typeof(
                Arty.Api.Data.Tenant.Dashboard.DashboardTenantService)
                .IsClass);
    }

    [Fact]
    public void DashboardContracts_ShouldExist()
    {
        Assert.True(
            typeof(
                Arty.Api.Data.Tenant.Dashboard.OrganizationDashboardDto)
                .IsClass);
    }
}
