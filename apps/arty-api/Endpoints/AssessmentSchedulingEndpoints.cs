using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentSchedulingEndpoints
{
    public static void MapAssessmentSchedulingEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/scheduling");

        group.MapGet(
                "/settings",
                GetSettingsAsync)
            .RequirePermission(
                ArtyPermissions.Calendar.View);

        group.MapPut(
                "/settings",
                UpdateSettingsAsync)
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);

        group.MapGet(
                "/assessments/{assessmentId:guid}",
                GetScheduleAsync)
            .RequirePermission(
                ArtyPermissions.Calendar.View);

        group.MapPost(
                "/assessments/{assessmentId:guid}/preview",
                PreviewAsync)
            .RequirePermission(
                ArtyPermissions.Calendar.View);

        group.MapPut(
                "/assessments/{assessmentId:guid}",
                SetScheduleAsync)
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);

        group.MapPost(
                "/assessments/{assessmentId:guid}/cancel",
                CancelScheduleAsync)
            .RequirePermission(
                ArtyPermissions.Calendar.Manage);
    }

    private static async Task<IResult>
        GetSettingsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            AssessmentSchedulingTenantService service,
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
                    await service.GetSettingsAsync(
                        db,
                        organizationId,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        UpdateSettingsAsync(
            Guid organizationId,
            UpdateCalendarSchedulingSettingsRequest request,
            TenantDbContextResolver resolver,
            AssessmentSchedulingTenantService service,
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
                    await service.UpdateSettingsAsync(
                        db,
                        organizationId,
                        request,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        GetScheduleAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            AssessmentSchedulingTenantService service,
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
                    await service.GetScheduleAsync(
                        db,
                        organizationId,
                        assessmentId,
                        cancellationToken);

                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });
    }

    private static async Task<IResult>
        PreviewAsync(
            Guid organizationId,
            Guid assessmentId,
            PreviewAssessmentScheduleRequest request,
            TenantDbContextResolver resolver,
            AssessmentSchedulingTenantService service,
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
                    await service.PreviewAsync(
                        db,
                        organizationId,
                        assessmentId,
                        request,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        SetScheduleAsync(
            Guid organizationId,
            Guid assessmentId,
            SetAssessmentScheduleRequest request,
            TenantDbContextResolver resolver,
            AssessmentSchedulingTenantService service,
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
                    await service.SetScheduleAsync(
                        db,
                        organizationId,
                        assessmentId,
                        request,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        CancelScheduleAsync(
            Guid organizationId,
            Guid assessmentId,
            CancelAssessmentScheduleRequest request,
            TenantDbContextResolver resolver,
            AssessmentSchedulingTenantService service,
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
                    await service.CancelScheduleAsync(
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
        catch (
            CalendarSchedulingTenantException exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}