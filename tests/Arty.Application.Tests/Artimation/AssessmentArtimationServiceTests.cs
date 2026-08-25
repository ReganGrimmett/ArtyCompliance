using Arty.Application.Artimation;
using Xunit;

namespace Arty.Application.Tests.Artimation;


public sealed class AssessmentArtimationServiceTests
{

    [Fact]
    public async Task Returns_summary_for_requested_assessment()
    {
        var service =
            new AssessmentArtimationService();

        var assessmentId =
            Guid.NewGuid();

        var result =
            await service.GetSummaryAsync(
                assessmentId,
                CancellationToken.None);

        Assert.Equal(
            assessmentId,
            result.AssessmentId);

        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);
    }

}
