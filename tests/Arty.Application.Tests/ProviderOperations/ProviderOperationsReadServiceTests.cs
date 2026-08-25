using Arty.Application.ProviderOperations;
using Xunit;


namespace Arty.Application.Tests.ProviderOperations;


public sealed class ProviderOperationsReadServiceTests
{

    [Fact]
    public async Task Generates_provider_portfolio()
    {

        var service =
            new ProviderOperationsReadService();


        var providerId =
            Guid.NewGuid();


        var result =
            await service.GetPortfolioAsync(
                providerId,
                CancellationToken.None);


        Assert.Equal(
            providerId,
            result.ProviderOrganizationId);

    }



    [Fact]
    public async Task Generates_resource_operations()
    {

        var service =
            new ProviderOperationsReadService();


        var result =
            await service.GetResourcesAsync(
                Guid.NewGuid(),
                CancellationToken.None);


        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);

    }



    [Fact]
    public async Task Generates_customer_operations()
    {

        var service =
            new ProviderOperationsReadService();


        var result =
            await service.GetCustomersAsync(
                Guid.NewGuid(),
                CancellationToken.None);


        Assert.NotNull(result);

    }

}
