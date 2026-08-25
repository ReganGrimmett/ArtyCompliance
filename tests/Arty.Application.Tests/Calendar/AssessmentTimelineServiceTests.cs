using Arty.Application.Calendar;
using Xunit;


namespace Arty.Application.Tests.Calendar;


public sealed class AssessmentTimelineServiceTests
{

    [Fact]
    public async Task Returns_assessment_timeline()
    {

        var service =
            new AssessmentTimelineService();


        var result =
            await service.GetTimelineAsync(
                Guid.NewGuid(),
                CancellationToken.None);



        Assert.NotEmpty(result);

    }

}
