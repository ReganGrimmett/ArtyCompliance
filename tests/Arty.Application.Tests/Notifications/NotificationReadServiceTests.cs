using Arty.Application.Notifications;
using Arty.Application.Notifications.Contracts;
using Xunit;


namespace Arty.Application.Tests.Notifications;


public sealed class NotificationReadServiceTests
{

    [Fact]
    public async Task Creates_notification()
    {

        var service =
            new NotificationReadService();


        var result =
            await service.CreateAsync(
                new CreateNotificationRequest
                {

                    OrganizationId =
                        Guid.NewGuid(),

                    Category =
                        "Assessment",

                    Severity =
                        "Warning",

                    Title =
                        "Assessment update",

                    Message =
                        "Status changed"

                },
                CancellationToken.None);



        Assert.Equal(
            "Assessment",
            result.Category);


        Assert.False(
            result.IsRead);

    }



    [Fact]
    public async Task Returns_notifications_for_organization()
    {

        var service =
            new NotificationReadService();


        var result =
            await service.GetNotificationsAsync(
                Guid.NewGuid(),
                CancellationToken.None);


        Assert.NotNull(result);

    }

}
