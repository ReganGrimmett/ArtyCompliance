using Arty.Application.Artimation.Contracts;


namespace Arty.Application.Artimation;


public interface IArtimationWorkspaceReadService
{

    Task<IReadOnlyList<ArtimationRunnerReadModel>> GetRunnersAsync(
        CancellationToken cancellationToken);



    Task<IReadOnlyList<ArtimationExecutionReadModel>> GetExecutionsAsync(
        Guid assessmentId,
        CancellationToken cancellationToken);



    Task<ArtimationCaptureActivityReadModel> GetCaptureActivityAsync(
        Guid executionId,
        CancellationToken cancellationToken);

}
