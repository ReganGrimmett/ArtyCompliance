using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class Step180Endpoints
{
    public static void MapStep180Endpoints(
        this WebApplication app)
    {
        var organization =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}");

        organization.MapGet(
                "/search",
                SearchOrganizationAsync)
            .RequirePermission(
                ArtyPermissions.Search.View);

        organization.MapGet(
                "/reports/assessments",
                ListAssessmentPortfolioAsync)
            .RequirePermission(
                ArtyPermissions.Report.View);

        MapOrganizationNotifications(
            organization);

        MapOrganizationProductivity(
            organization);

        var assessment =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}");

        assessment.MapGet(
                "/search",
                SearchAssessmentAsync)
            .RequirePermission(
                ArtyPermissions.Search.View);

        assessment.MapGet(
                "/reports/operations",
                GetAssessmentOperationsAsync)
            .RequirePermission(
                ArtyPermissions.Report.View);

        assessment.MapGet(
                "/reports/operations/export",
                ExportAssessmentOperationsAsync)
            .RequirePermission(
                ArtyPermissions.Report.Export);

        MapAssessmentNotifications(
            assessment);

        MapAssessmentProductivity(
            assessment);
    }

    private static void MapOrganizationNotifications(
        RouteGroupBuilder group)
    {
        group.MapGet(
                "/notifications",
                ListOrganizationNotificationsAsync)
            .RequirePermission(
                ArtyPermissions.Notification.View);

        group.MapPost(
                "/notifications/reconcile",
                ReconcileOrganizationNotificationsAsync)
            .RequirePermission(
                ArtyPermissions.Notification.Manage);

        group.MapPost(
                "/notifications/{notificationId:guid}/read",
                ReadOrganizationNotificationAsync)
            .RequirePermission(
                ArtyPermissions.Notification.Manage);

        group.MapPost(
                "/notifications/{notificationId:guid}/unread",
                UnreadOrganizationNotificationAsync)
            .RequirePermission(
                ArtyPermissions.Notification.Manage);

        group.MapPost(
                "/notifications/{notificationId:guid}/dismiss",
                DismissOrganizationNotificationAsync)
            .RequirePermission(
                ArtyPermissions.Notification.Manage);
    }

    private static void MapAssessmentNotifications(
        RouteGroupBuilder group)
    {
        group.MapGet(
                "/notifications",
                ListAssessmentNotificationsAsync)
            .RequirePermission(
                ArtyPermissions.Notification.View);

        group.MapPost(
                "/notifications/reconcile",
                ReconcileAssessmentNotificationsAsync)
            .RequirePermission(
                ArtyPermissions.Notification.Manage);

        group.MapPost(
                "/notifications/{notificationId:guid}/read",
                ReadAssessmentNotificationAsync)
            .RequirePermission(
                ArtyPermissions.Notification.Manage);

        group.MapPost(
                "/notifications/{notificationId:guid}/unread",
                UnreadAssessmentNotificationAsync)
            .RequirePermission(
                ArtyPermissions.Notification.Manage);

        group.MapPost(
                "/notifications/{notificationId:guid}/dismiss",
                DismissAssessmentNotificationAsync)
            .RequirePermission(
                ArtyPermissions.Notification.Manage);
    }

    private static void MapOrganizationProductivity(
        RouteGroupBuilder group)
    {
        group.MapGet(
                "/productivity/saved-views",
                ListOrganizationSavedViewsAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.View);

        group.MapPost(
                "/productivity/saved-views",
                CreateOrganizationSavedViewAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapPut(
                "/productivity/saved-views/{savedViewId:guid}",
                UpdateOrganizationSavedViewAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapDelete(
                "/productivity/saved-views/{savedViewId:guid}",
                DeleteOrganizationSavedViewAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapGet(
                "/productivity/pins",
                ListOrganizationPinsAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.View);

        group.MapPost(
                "/productivity/pins",
                PinOrganizationItemAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapDelete(
                "/productivity/pins/{pinnedItemId:guid}",
                UnpinOrganizationItemAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapGet(
                "/productivity/recents",
                ListOrganizationRecentsAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.View);

        group.MapPost(
                "/productivity/recents/touch",
                TouchOrganizationRecentAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);
    }

    private static void MapAssessmentProductivity(
        RouteGroupBuilder group)
    {
        group.MapGet(
                "/productivity/saved-views",
                ListAssessmentSavedViewsAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.View);

        group.MapPost(
                "/productivity/saved-views",
                CreateAssessmentSavedViewAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapPut(
                "/productivity/saved-views/{savedViewId:guid}",
                UpdateAssessmentSavedViewAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapDelete(
                "/productivity/saved-views/{savedViewId:guid}",
                DeleteAssessmentSavedViewAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapGet(
                "/productivity/pins",
                ListAssessmentPinsAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.View);

        group.MapPost(
                "/productivity/pins",
                PinAssessmentItemAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapDelete(
                "/productivity/pins/{pinnedItemId:guid}",
                UnpinAssessmentItemAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);

        group.MapGet(
                "/productivity/recents",
                ListAssessmentRecentsAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.View);

        group.MapPost(
                "/productivity/recents/touch",
                TouchAssessmentRecentAsync)
            .RequirePermission(
                ArtyPermissions.Productivity.Manage);
    }

    private static async Task<IResult>
        SearchOrganizationAsync(
            Guid organizationId,
            string? q,
            int? take,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.SearchAsync(
                        db,
                        organizationId,
                        null,
                        q,
                        take ?? 25,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        SearchAssessmentAsync(
            Guid organizationId,
            Guid assessmentId,
            string? q,
            int? take,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.SearchAsync(
                        db,
                        organizationId,
                        assessmentId,
                        q,
                        take ?? 25,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        ListAssessmentPortfolioAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service
                        .ListAssessmentPortfolioAsync(
                            db,
                            organizationId,
                            cancellationToken));
            });
    }

    private static async Task<IResult>
        GetAssessmentOperationsAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service
                        .GetAssessmentOperationalReportAsync(
                            db,
                            organizationId,
                            assessmentId,
                            cancellationToken));
            });
    }

    private static async Task<IResult>
        ExportAssessmentOperationsAsync(
            Guid organizationId,
            Guid assessmentId,
            HttpContext httpContext,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var export =
                await service
                    .ExportAssessmentOperationalReportAsync(
                        db,
                        organizationId,
                        assessmentId,
                        cancellationToken);

            httpContext.Response.Headers[
                "X-Arty-Report-Export-Id"] =
                export.ExportId.ToString();

            httpContext.Response.Headers[
                "X-Arty-Content-SHA256"] =
                export.Sha256;

            return Results.File(
                export.Content,
                export.MediaType,
                export.FileName);
        }
        catch (Step180TenantException exception)
        {
            return Problem(exception);
        }
    }

    private static Task<IResult>
        ListOrganizationNotificationsAsync(
            Guid organizationId,
            bool? includeDismissed,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ListNotificationsAsync(
                organizationId,
                null,
                includeDismissed ?? false,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        ListAssessmentNotificationsAsync(
            Guid organizationId,
            Guid assessmentId,
            bool? includeDismissed,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ListNotificationsAsync(
                organizationId,
                assessmentId,
                includeDismissed ?? false,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        ListNotificationsAsync(
            Guid organizationId,
            Guid? assessmentId,
            bool includeDismissed,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.ListNotificationsAsync(
                        db,
                        organizationId,
                        assessmentId,
                        includeDismissed,
                        cancellationToken));
            });
    }

    private static Task<IResult>
        ReconcileOrganizationNotificationsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ReconcileNotificationsAsync(
                organizationId,
                null,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        ReconcileAssessmentNotificationsAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ReconcileNotificationsAsync(
                organizationId,
                assessmentId,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        ReconcileNotificationsAsync(
            Guid organizationId,
            Guid? assessmentId,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service
                        .ReconcileNotificationsAsync(
                            db,
                            organizationId,
                            assessmentId,
                            cancellationToken));
            });
    }

    private static Task<IResult>
        ReadOrganizationNotificationAsync(
            Guid organizationId,
            Guid notificationId,
            UpdateStep180NotificationStateRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ChangeNotificationAsync(
                organizationId,
                null,
                notificationId,
                request,
                "read",
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        ReadAssessmentNotificationAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid notificationId,
            UpdateStep180NotificationStateRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ChangeNotificationAsync(
                organizationId,
                assessmentId,
                notificationId,
                request,
                "read",
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        UnreadOrganizationNotificationAsync(
            Guid organizationId,
            Guid notificationId,
            UpdateStep180NotificationStateRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ChangeNotificationAsync(
                organizationId,
                null,
                notificationId,
                request,
                "unread",
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        UnreadAssessmentNotificationAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid notificationId,
            UpdateStep180NotificationStateRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ChangeNotificationAsync(
                organizationId,
                assessmentId,
                notificationId,
                request,
                "unread",
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        DismissOrganizationNotificationAsync(
            Guid organizationId,
            Guid notificationId,
            UpdateStep180NotificationStateRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ChangeNotificationAsync(
                organizationId,
                null,
                notificationId,
                request,
                "dismiss",
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        DismissAssessmentNotificationAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid notificationId,
            UpdateStep180NotificationStateRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ChangeNotificationAsync(
                organizationId,
                assessmentId,
                notificationId,
                request,
                "dismiss",
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        ChangeNotificationAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid notificationId,
            UpdateStep180NotificationStateRequest request,
            string action,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var result =
                    action switch
                    {
                        "read" =>
                            await service
                                .MarkNotificationReadAsync(
                                    db,
                                    organizationId,
                                    assessmentId,
                                    notificationId,
                                    request
                                        .ExpectedConcurrencyToken,
                                    cancellationToken),

                        "unread" =>
                            await service
                                .MarkNotificationUnreadAsync(
                                    db,
                                    organizationId,
                                    assessmentId,
                                    notificationId,
                                    request
                                        .ExpectedConcurrencyToken,
                                    cancellationToken),

                        "dismiss" =>
                            await service
                                .DismissNotificationAsync(
                                    db,
                                    organizationId,
                                    assessmentId,
                                    notificationId,
                                    request
                                        .ExpectedConcurrencyToken,
                                    cancellationToken),

                        _ =>
                            throw new InvalidOperationException(
                                "Unsupported notification action.")
                    };

                return Results.Ok(result);
            });
    }

    private static Task<IResult>
        ListOrganizationSavedViewsAsync(
            Guid organizationId,
            string? moduleKey,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ListSavedViewsAsync(
                organizationId,
                null,
                moduleKey,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        ListAssessmentSavedViewsAsync(
            Guid organizationId,
            Guid assessmentId,
            string? moduleKey,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ListSavedViewsAsync(
                organizationId,
                assessmentId,
                moduleKey,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        ListSavedViewsAsync(
            Guid organizationId,
            Guid? assessmentId,
            string? moduleKey,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.ListSavedViewsAsync(
                        db,
                        organizationId,
                        assessmentId,
                        moduleKey,
                        cancellationToken));
            });
    }

    private static Task<IResult>
        CreateOrganizationSavedViewAsync(
            Guid organizationId,
            CreateStep180SavedViewRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            CreateSavedViewAsync(
                organizationId,
                null,
                request,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        CreateAssessmentSavedViewAsync(
            Guid organizationId,
            Guid assessmentId,
            CreateStep180SavedViewRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            CreateSavedViewAsync(
                organizationId,
                assessmentId,
                request,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        CreateSavedViewAsync(
            Guid organizationId,
            Guid? assessmentId,
            CreateStep180SavedViewRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.CreateSavedViewAsync(
                        db,
                        organizationId,
                        assessmentId,
                        request,
                        cancellationToken));
            });
    }

    private static Task<IResult>
        UpdateOrganizationSavedViewAsync(
            Guid organizationId,
            Guid savedViewId,
            UpdateStep180SavedViewRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            UpdateSavedViewAsync(
                organizationId,
                null,
                savedViewId,
                request,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        UpdateAssessmentSavedViewAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid savedViewId,
            UpdateStep180SavedViewRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            UpdateSavedViewAsync(
                organizationId,
                assessmentId,
                savedViewId,
                request,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        UpdateSavedViewAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid savedViewId,
            UpdateStep180SavedViewRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.UpdateSavedViewAsync(
                        db,
                        organizationId,
                        assessmentId,
                        savedViewId,
                        request,
                        cancellationToken));
            });
    }

    private static Task<IResult>
        DeleteOrganizationSavedViewAsync(
            Guid organizationId,
            Guid savedViewId,
            Guid expectedConcurrencyToken,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            DeleteSavedViewAsync(
                organizationId,
                null,
                savedViewId,
                expectedConcurrencyToken,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        DeleteAssessmentSavedViewAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid savedViewId,
            Guid expectedConcurrencyToken,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            DeleteSavedViewAsync(
                organizationId,
                assessmentId,
                savedViewId,
                expectedConcurrencyToken,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        DeleteSavedViewAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid savedViewId,
            Guid expectedConcurrencyToken,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                await service.DeleteSavedViewAsync(
                    db,
                    organizationId,
                    assessmentId,
                    savedViewId,
                    expectedConcurrencyToken,
                    cancellationToken);

                return Results.NoContent();
            });
    }

    private static Task<IResult>
        ListOrganizationPinsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ListPinsAsync(
                organizationId,
                null,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        ListAssessmentPinsAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ListPinsAsync(
                organizationId,
                assessmentId,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        ListPinsAsync(
            Guid organizationId,
            Guid? assessmentId,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.ListPinnedItemsAsync(
                        db,
                        organizationId,
                        assessmentId,
                        cancellationToken));
            });
    }

    private static Task<IResult>
        PinOrganizationItemAsync(
            Guid organizationId,
            CreateStep180PinnedItemRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            PinItemAsync(
                organizationId,
                null,
                request,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        PinAssessmentItemAsync(
            Guid organizationId,
            Guid assessmentId,
            CreateStep180PinnedItemRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            PinItemAsync(
                organizationId,
                assessmentId,
                request,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        PinItemAsync(
            Guid organizationId,
            Guid? assessmentId,
            CreateStep180PinnedItemRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.PinItemAsync(
                        db,
                        organizationId,
                        assessmentId,
                        request,
                        cancellationToken));
            });
    }

    private static Task<IResult>
        UnpinOrganizationItemAsync(
            Guid organizationId,
            Guid pinnedItemId,
            Guid expectedConcurrencyToken,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            UnpinItemAsync(
                organizationId,
                null,
                pinnedItemId,
                expectedConcurrencyToken,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        UnpinAssessmentItemAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid pinnedItemId,
            Guid expectedConcurrencyToken,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            UnpinItemAsync(
                organizationId,
                assessmentId,
                pinnedItemId,
                expectedConcurrencyToken,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        UnpinItemAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid pinnedItemId,
            Guid expectedConcurrencyToken,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                await service.UnpinItemAsync(
                    db,
                    organizationId,
                    assessmentId,
                    pinnedItemId,
                    expectedConcurrencyToken,
                    cancellationToken);

                return Results.NoContent();
            });
    }

    private static Task<IResult>
        ListOrganizationRecentsAsync(
            Guid organizationId,
            int? take,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ListRecentsAsync(
                organizationId,
                null,
                take ?? 25,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        ListAssessmentRecentsAsync(
            Guid organizationId,
            Guid assessmentId,
            int? take,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            ListRecentsAsync(
                organizationId,
                assessmentId,
                take ?? 25,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        ListRecentsAsync(
            Guid organizationId,
            Guid? assessmentId,
            int take,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.ListRecentItemsAsync(
                        db,
                        organizationId,
                        assessmentId,
                        take,
                        cancellationToken));
            });
    }

    private static Task<IResult>
        TouchOrganizationRecentAsync(
            Guid organizationId,
            TouchStep180RecentItemRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            TouchRecentAsync(
                organizationId,
                null,
                request,
                resolver,
                service,
                cancellationToken);

    private static Task<IResult>
        TouchAssessmentRecentAsync(
            Guid organizationId,
            Guid assessmentId,
            TouchStep180RecentItemRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken) =>
            TouchRecentAsync(
                organizationId,
                assessmentId,
                request,
                resolver,
                service,
                cancellationToken);

    private static async Task<IResult>
        TouchRecentAsync(
            Guid organizationId,
            Guid? assessmentId,
            TouchStep180RecentItemRequest request,
            TenantDbContextResolver resolver,
            Step180TenantService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.TouchRecentItemAsync(
                        db,
                        organizationId,
                        assessmentId,
                        request,
                        cancellationToken));
            });
    }

    private static async Task<IResult> ExecuteAsync(
        Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (Step180TenantException exception)
        {
            return Problem(exception);
        }
    }

    private static IResult Problem(
        Step180TenantException exception) =>
        Results.Problem(
            statusCode:
                exception.StatusCode,
            title:
                exception.Code,
            detail:
                exception.Message);
}