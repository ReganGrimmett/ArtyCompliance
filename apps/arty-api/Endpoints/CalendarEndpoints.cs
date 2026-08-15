using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class CalendarEndpoints
{
    public static void MapCalendarEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/calendar");

        group.MapGet(
            "",
            async (
                Guid organizationId,
                DateTime rangeStartUtc,
                DateTime rangeEndUtc,
                Guid? assessmentId,
                bool includeArchived,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ListAsync(
                                tenantDb,
                                organizationId,
                                rangeStartUtc,
                                rangeEndUtc,
                                assessmentId,
                                includeArchived,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.View);

        group.MapPost(
            "",
            async (
                Guid organizationId,
                CreateCalendarItemRequest request,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var result =
                            await service.CreateAsync(
                                tenantDb,
                                organizationId,
                                request,
                                cancellationToken);

                        return Results.Created(
                            $"/api/organizations/{organizationId}/calendar/{result.ItemId}",
                            result);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.Create);

        group.MapGet(
            "/{itemId:guid}",
            async (
                Guid organizationId,
                Guid itemId,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var item =
                            await service.GetAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                cancellationToken);

                        return item is null
                            ? Results.NotFound()
                            : Results.Ok(item);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.View);

        group.MapPut(
            "/{itemId:guid}",
            async (
                Guid organizationId,
                Guid itemId,
                UpdateCalendarItemRequest request,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.UpdateAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);

        group.MapPost(
            "/{itemId:guid}/workflow",
            async (
                Guid organizationId,
                Guid itemId,
                TransitionCalendarItemRequest request,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.TransitionAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);

        group.MapPost(
            "/{itemId:guid}/archive",
            async (
                Guid organizationId,
                Guid itemId,
                ArchiveCalendarItemRequest request,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ArchiveAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                request,
                                restore: false,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);

        group.MapPost(
            "/{itemId:guid}/restore",
            async (
                Guid organizationId,
                Guid itemId,
                ArchiveCalendarItemRequest request,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ArchiveAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                request,
                                restore: true,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);

        group.MapGet(
            "/{itemId:guid}/reminders",
            async (
                Guid organizationId,
                Guid itemId,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ListRemindersAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.View);

        group.MapPost(
            "/{itemId:guid}/reminders",
            async (
                Guid organizationId,
                Guid itemId,
                CreateCalendarReminderRequest request,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.AddReminderAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);

        group.MapDelete(
            "/reminders/{reminderId:guid}",
            async (
                Guid organizationId,
                Guid reminderId,
                Guid expectedItemConcurrencyToken,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        await service.RemoveReminderAsync(
                            tenantDb,
                            organizationId,
                            reminderId,
                            new DeleteCalendarReminderRequest(
                                expectedItemConcurrencyToken),
                            cancellationToken);

                        return Results.NoContent();
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);

        group.MapGet(
            "/{itemId:guid}/history",
            async (
                Guid organizationId,
                Guid itemId,
                TenantDbContextResolver resolver,
                CalendarTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.GetHistoryAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Calendar.View);
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (CalendarTenantException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}