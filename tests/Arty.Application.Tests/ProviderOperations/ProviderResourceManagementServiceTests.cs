using Arty.Application.ProviderOperations;
using Arty.Application.ProviderOperations.Contracts;
using Xunit;


namespace Arty.Application.Tests.ProviderOperations;


public sealed class ProviderResourceManagementServiceTests
{

    [Fact]
    public async Task Creates_provider_assignment()
    {

        var service =
            new ProviderResourceManagementService();


        var result =
            await service.AssignAsync(
                new CreateProviderAssignmentRequest
                {

                    ProviderOrganizationId =
                        Guid.NewGuid(),

                    ResourceId =
                        Guid.NewGuid(),

                    AssessmentId =
                        Guid.NewGuid(),

                    AssignmentRole =
                        "Assessor"

                },
                CancellationToken.None);



        Assert.Equal(
            "Assigned",
            result.Status);

    }



    [Fact]
    public async Task Generates_provider_workload()
    {

        var service =
            new ProviderResourceManagementService();


        var result =
            await service.GetWorkloadAsync(
                Guid.NewGuid(),
                CancellationToken.None);


        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);

    }

}
