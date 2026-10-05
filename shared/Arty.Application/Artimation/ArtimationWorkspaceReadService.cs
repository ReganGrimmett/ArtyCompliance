using Arty.Application.Artimation.Contracts;

namespace Arty.Application.Artimation;

// Retired placeholder facade. Canonical Organization-scoped APIs serve persisted data.
public sealed class ArtimationWorkspaceReadService : IArtimationWorkspaceReadService
{
    public Task<IReadOnlyList<ArtimationRunnerReadModel>> GetRunnersAsync(CancellationToken cancellationToken) => throw Unavailable();
    public Task<IReadOnlyList<ArtimationExecutionReadModel>> GetExecutionsAsync(Guid assessmentId,CancellationToken cancellationToken) => throw Unavailable();
    public Task<ArtimationCaptureActivityReadModel> GetCaptureActivityAsync(Guid executionId,CancellationToken cancellationToken) => throw Unavailable();
    private static NotSupportedException Unavailable() => new("Use canonical Organization-scoped Artimation workspace APIs.");
}
