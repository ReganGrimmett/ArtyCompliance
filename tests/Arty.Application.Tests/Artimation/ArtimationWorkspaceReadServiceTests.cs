using Arty.Application.Artimation;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationWorkspaceReadServiceTests
{
    [Fact]
    public async Task Retired_runner_inventory_fails_closed()=>await Assert.ThrowsAsync<NotSupportedException>(()=>new ArtimationWorkspaceReadService().GetRunnersAsync(CancellationToken.None));
    [Fact]
    public async Task Retired_execution_inventory_fails_closed()=>await Assert.ThrowsAsync<NotSupportedException>(()=>new ArtimationWorkspaceReadService().GetExecutionsAsync(Guid.NewGuid(),CancellationToken.None));
    [Fact]
    public async Task Retired_capture_counts_fail_closed()=>await Assert.ThrowsAsync<NotSupportedException>(()=>new ArtimationWorkspaceReadService().GetCaptureActivityAsync(Guid.NewGuid(),CancellationToken.None));
}
