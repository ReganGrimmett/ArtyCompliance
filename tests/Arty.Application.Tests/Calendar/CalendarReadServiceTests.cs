using Arty.Application.Calendar;
using Arty.Application.Calendar.Contracts;
using Xunit;


namespace Arty.Application.Tests.Calendar;


public sealed class CalendarReadServiceTests
{

    [Fact]
    public async Task Creates_calendar_event()
    {

        var service =
            new CalendarReadService();


        var result =
            await service.CreateEventAsync(
                new CreateCalendarEventRequest
                {

                    OrganizationId =
                        Guid.NewGuid(),

                    EventType =
                        "Assessment",

                    Title =
                        "Assessment kickoff",

                    StartUtc =
                        DateTime.UtcNow,

                    EndUtc =
                        DateTime.UtcNow.AddHours(1)

                },
                CancellationToken.None);



        Assert.Equal(
            "Scheduled",
            result.Status);

    }



    [Fact]
    public async Task Returns_calendar_events()
    {

        var service =
            new CalendarReadService();


        var result =
            await service.GetEventsAsync(
                Guid.NewGuid(),
                CancellationToken.None);


        Assert.NotNull(result);

    }

}
