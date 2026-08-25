using Arty.Application.ProviderOperations;
using Xunit;


namespace Arty.Application.Tests.ProviderOperations;


public sealed class ProviderAgreementOperationsReadServiceTests
{

    [Fact]
    public async Task Generates_agreement_operations()
    {

        var service =
            new ProviderAgreementOperationsReadService();


        var result =
            await service.GetAgreementsAsync(
                Guid.NewGuid(),
                CancellationToken.None);



        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);

    }

}
