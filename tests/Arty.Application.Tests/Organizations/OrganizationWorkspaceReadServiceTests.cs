using Arty.Application.Organizations;
using Arty.Application.Organizations.Contracts;
using Xunit;

namespace Arty.Application.Tests.Organizations;


public sealed class OrganizationWorkspaceReadServiceTests
{

    [Fact]
    public async Task Returns_target_organization_workspace()
    {

        var service =
            new OrganizationWorkspaceReadService();


        var targetOrganizationId =
            Guid.NewGuid();


        var result =
            await service.GetAsync(
                new GetOrganizationWorkspaceRequest
                {
                    ActorOrganizationId =
                        Guid.NewGuid(),

                    TargetOrganizationId =
                        targetOrganizationId,

                    IsProviderAccess =
                        true
                },
                CancellationToken.None);



        Assert.Equal(
            targetOrganizationId,
            result.OrganizationId);

    }



    [Fact]
    public async Task Generates_workspace_timestamp()
    {

        var service =
            new OrganizationWorkspaceReadService();


        var result =
            await service.GetAsync(
                new GetOrganizationWorkspaceRequest
                {
                    ActorOrganizationId =
                        Guid.NewGuid(),

                    TargetOrganizationId =
                        Guid.NewGuid(),

                    IsProviderAccess =
                        false
                },
                CancellationToken.None);



        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);

    }

}
