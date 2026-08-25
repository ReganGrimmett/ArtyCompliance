using Arty.Application.Artimation;
using Xunit;

namespace Arty.Application.Tests.Artimation;


public sealed class ArtimationWorkspaceReadServiceTests
{

    [Fact]
    public async Task Returns_runner_collection()
    {
        var service =
            new ArtimationWorkspaceReadService();

        var result =
            await service.GetRunnersAsync(
                CancellationToken.None);

        Assert.NotNull(result);
    }


    [Fact]
    public async Task Returns_execution_collection_for_assessment()
    {
        var service =
            new ArtimationWorkspaceReadService();

        var result =
            await service.GetExecutionsAsync(
                Guid.NewGuid(),
                CancellationToken.None);

        Assert.NotNull(result);
    }


    [Fact]
    public async Task Returns_capture_activity_for_execution()
    {
        var service =
            new ArtimationWorkspaceReadService();

        var executionId =
            Guid.NewGuid();

        var result =
            await service.GetCaptureActivityAsync(
                executionId,
                CancellationToken.None);

        Assert.Equal(
            executionId,
            result.ExecutionId);

        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);
    }

}
