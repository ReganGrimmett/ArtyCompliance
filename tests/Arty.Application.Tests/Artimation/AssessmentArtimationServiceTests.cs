using Arty.Application.Artimation;

namespace Arty.Application.Tests.Artimation;

public sealed class AssessmentArtimationServiceTests
{
    [Fact]
    public async Task Retired_summary_cannot_return_placeholder_counts()=>await Assert.ThrowsAsync<NotSupportedException>(()=>new AssessmentArtimationService().GetSummaryAsync(Guid.NewGuid(),CancellationToken.None));
}
