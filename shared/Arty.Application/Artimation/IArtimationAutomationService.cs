using Arty.Application.Artimation.Contracts;


namespace Arty.Application.Artimation;


public interface IArtimationAutomationService
{

    Task<IReadOnlyList<ArtimationAutomationDefinitionReadModel>> GetDefinitionsAsync(
        Guid organizationId,
        CancellationToken cancellationToken);



    Task<ArtimationAutomationDefinitionReadModel> CreateAsync(
        CreateArtimationAutomationRequest request,
        CancellationToken cancellationToken);

}
