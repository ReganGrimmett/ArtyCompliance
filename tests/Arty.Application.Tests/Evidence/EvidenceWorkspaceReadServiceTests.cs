using Arty.Application.Evidence;
using Arty.Application.Evidence.Authorization;
using Arty.Application.Evidence.Contracts;
using Xunit;


namespace Arty.Application.Tests.Evidence;


public sealed class EvidenceWorkspaceReadServiceTests
{

    private static EvidenceWorkspaceReadService CreateService()
    {

        return new EvidenceWorkspaceReadService(
            new EvidenceAccessGuard());

    }



    [Fact]
    public async Task Returns_workspace_for_target_organization()
    {

        var service =
            CreateService();


        var targetOrganizationId =
            Guid.NewGuid();


        var result =
            await service.GetAsync(
                new GetEvidenceWorkspaceRequest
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
    public async Task Rejects_missing_actor_context()
    {

        var service =
            CreateService();


        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
            await service.GetAsync(
                new GetEvidenceWorkspaceRequest
                {

                    ActorOrganizationId =
                        Guid.Empty,


                    TargetOrganizationId =
                        Guid.NewGuid(),


                    IsProviderAccess =
                        false

                },
                CancellationToken.None));

    }



    [Fact]
    public async Task Provider_access_does_not_change_target_scope()
    {

        var service =
            CreateService();


        var targetOrganizationId =
            Guid.NewGuid();


        var result =
            await service.GetAsync(
                new GetEvidenceWorkspaceRequest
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

}
