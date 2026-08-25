using Arty.Application.Artimation.Contracts;


namespace Arty.Application.Artimation;


public sealed class ArtimationWorkspaceReadService :
    IArtimationWorkspaceReadService
{


    public Task<IReadOnlyList<ArtimationRunnerReadModel>> GetRunnersAsync(
        CancellationToken cancellationToken)
    {

        IReadOnlyList<ArtimationRunnerReadModel> result =
            Array.Empty<ArtimationRunnerReadModel>();


        return Task.FromResult(result);

    }



    public Task<IReadOnlyList<ArtimationExecutionReadModel>> GetExecutionsAsync(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {

        IReadOnlyList<ArtimationExecutionReadModel> result =
            Array.Empty<ArtimationExecutionReadModel>();


        return Task.FromResult(result);

    }



    public Task<ArtimationCaptureActivityReadModel> GetCaptureActivityAsync(
        Guid executionId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ArtimationCaptureActivityReadModel
            {

                ExecutionId =
                    executionId,

                CapturedArtifacts =
                    0,

                CapturedScreenshots =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
