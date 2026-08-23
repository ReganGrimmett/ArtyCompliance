using Arty.Api.Authorization;
using Arty.Application.Notifications;

namespace Arty.Api.Endpoints;

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(
        this WebApplication app)
    {
        app.MapGet(
            "/api/notifications",
            () =>
                Results.Ok(
                    Array.Empty<NotificationDto>()))
            .RequireAuthorization();
    }
}
