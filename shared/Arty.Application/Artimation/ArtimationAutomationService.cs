using Arty.Application.Artimation.Contracts;

namespace Arty.Application.Artimation;

// Retired placeholder facade. Canonical Organization-scoped APIs serve persisted data.
public sealed class ArtimationAutomationService : IArtimationAutomationService
{
    public Task<IReadOnlyList<ArtimationAutomationDefinitionReadModel>> GetDefinitionsAsync(Guid organizationId,CancellationToken cancellationToken) => throw Unavailable();
    public Task<ArtimationAutomationDefinitionReadModel> CreateAsync(CreateArtimationAutomationRequest request,CancellationToken cancellationToken) => throw Unavailable();
    private static NotSupportedException Unavailable() => new("Use canonical Organization-scoped Artimation workspace APIs.");
}
