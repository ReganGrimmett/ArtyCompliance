using Arty.Application.Calendar;
using Xunit;


namespace Arty.Application.Tests.Calendar;


public sealed class ReminderServiceTests
{

    [Fact]
    public async Task Returns_reminder_preferences()
    {

        var service =
            new ReminderService();


        var result =
            await service.GetPreferencesAsync(
                Guid.NewGuid(),
                CancellationToken.None);



        Assert.True(
            result.AssessmentRemindersEnabled);

    }



    [Fact]
    public async Task Returns_upcoming_reminders()
    {

        var service =
            new ReminderService();


        var result =
            await service.GetUpcomingRemindersAsync(
                Guid.NewGuid(),
                CancellationToken.None);



        Assert.NotNull(result);

    }

}
