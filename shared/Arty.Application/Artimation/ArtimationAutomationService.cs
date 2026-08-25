using Arty.Application.Artimation.Contracts;


namespace Arty.Application.Artimation;


public sealed class ArtimationAutomationService :
    IArtimationAutomationService
{


    public Task<IReadOnlyList<ArtimationAutomationDefinitionReadModel>> GetDefinitionsAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        IReadOnlyList<ArtimationAutomationDefinitionReadModel> result =
            Array.Empty<ArtimationAutomationDefinitionReadModel>();


        return Task.FromResult(result);

    }



    public Task<ArtimationAutomationDefinitionReadModel> CreateAsync(
        CreateArtimationAutomationRequest request,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ArtimationAutomationDefinitionReadModel
            {

                AutomationId =
                    Guid.NewGuid(),

                OrganizationId =
                    request.OrganizationId,

                Name =
                    request.Name,

                TriggerType =
                    request.TriggerType,

                RunnerType =
                    request.RunnerType,

                Enabled =
                    request.Enabled

            });

    }

}
