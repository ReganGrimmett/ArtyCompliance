using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Auditing;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationHumanReviewEndpoints
{
    // STEP241D5EF_GOVERNED_HUMAN_REVIEW_API
    public sealed record HumanReviewDecisionRequest(
        Guid ExpectedReviewConcurrencyToken,
        Guid ExpectedJobConcurrencyToken,
        string IdempotencyKey,
        string Reason);

    public static void MapArtimationHumanReviewEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/artimation/human-reviews")
            .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                ListAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.HumanReview.View);

        group.MapGet(
                "/{requestId:guid}",
                GetAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.HumanReview.View);

        group.MapPost(
                "/{requestId:guid}/continue",
                async (
                    Guid organizationId,
                    Guid requestId,
                    HumanReviewDecisionRequest request,
                    TenantDbContextResolver resolver,
                    ArtimationHumanReviewRuntimeTenantService service,
                    ISecurityAuditWriter auditWriter,
                    CancellationToken cancellationToken) =>
                    await DecideAsync(
                        organizationId,
                        requestId,
                        request,
                        ArtimationHumanReviewDecisionKinds.Continue,
                        ArtyPermissions.Artimation.HumanReview.Continue,
                        SecurityAuditEventTypes.ArtimationHumanReviewContinued,
                        resolver,
                        service,
                        auditWriter,
                        cancellationToken))
            .RequirePermission(
                ArtyPermissions.Artimation.HumanReview.Continue);

        group.MapPost(
                "/{requestId:guid}/reject",
                async (
                    Guid organizationId,
                    Guid requestId,
                    HumanReviewDecisionRequest request,
                    TenantDbContextResolver resolver,
                    ArtimationHumanReviewRuntimeTenantService service,
                    ISecurityAuditWriter auditWriter,
                    CancellationToken cancellationToken) =>
                    await DecideAsync(
                        organizationId,
                        requestId,
                        request,
                        ArtimationHumanReviewDecisionKinds.Reject,
                        ArtyPermissions.Artimation.HumanReview.Reject,
                        SecurityAuditEventTypes.ArtimationHumanReviewRejected,
                        resolver,
                        service,
                        auditWriter,
                        cancellationToken))
            .RequirePermission(
                ArtyPermissions.Artimation.HumanReview.Reject);

        group.MapPost(
                "/{requestId:guid}/cancel",
                async (
                    Guid organizationId,
                    Guid requestId,
                    HumanReviewDecisionRequest request,
                    TenantDbContextResolver resolver,
                    ArtimationHumanReviewRuntimeTenantService service,
                    ISecurityAuditWriter auditWriter,
                    CancellationToken cancellationToken) =>
                    await DecideAsync(
                        organizationId,
                        requestId,
                        request,
                        ArtimationHumanReviewDecisionKinds.Cancel,
                        ArtyPermissions.Artimation.Runs.Cancel,
                        SecurityAuditEventTypes.ArtimationHumanReviewCancelled,
                        resolver,
                        service,
                        auditWriter,
                        cancellationToken))
            .RequirePermission(
                ArtyPermissions.Artimation.Runs.Cancel);
    }

    private static async Task<IResult> ListAsync(
        Guid organizationId,
        int? take,
        TenantDbContextResolver resolver,
        ArtimationHumanReviewRuntimeTenantService service,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.ListAsync(
                        db,
                        organizationId,
                        take ?? 100,
                        cancellationToken));
            });

    private static async Task<IResult> GetAsync(
        Guid organizationId,
        Guid requestId,
        TenantDbContextResolver resolver,
        ArtimationHumanReviewRuntimeTenantService service,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.GetAsync(
                        db,
                        organizationId,
                        requestId,
                        cancellationToken));
            });

    private static async Task<IResult> DecideAsync(
        Guid organizationId,
        Guid requestId,
        HumanReviewDecisionRequest request,
        string decision,
        string permission,
        string auditEventType,
        TenantDbContextResolver resolver,
        ArtimationHumanReviewRuntimeTenantService service,
        ISecurityAuditWriter auditWriter,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var result =
                    await service.DecideAsync(
                        db,
                        organizationId,
                        requestId,
                        new ArtimationHumanReviewDecisionCommand(
                            request.ExpectedReviewConcurrencyToken,
                            request.ExpectedJobConcurrencyToken,
                            request.IdempotencyKey,
                            decision,
                            request.Reason),
                        cancellationToken);

                // Exact idempotent replays are reads of an already committed
                // disposition and must not generate duplicate mutation audit.
                if (!result.Replayed)
                {
                    var actor =
                        result.Decision.Actor;

                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            auditEventType,
                            SecurityAuditOutcomes.Succeeded,
                            UserId:
                                actor.UserId?.ToString(),
                            TargetOrganizationId:
                                result.Request.TargetOrganizationId,
                            ActorOrganizationId:
                                actor.ActorOrganizationId,
                            AccessPath:
                                actor.AccessPath,
                            Designation:
                                actor.Designation,
                            AccessGrantId:
                                actor.AccessGrantId,
                            Permission:
                                permission,
                            Reason:
                                $"RequestId={result.Request.Id};JobId={result.Job.Id};Decision={result.Decision.Decision}"),
                        cancellationToken);
                }

                return Results.Ok(result);
            });

    private static async Task<IResult> ExecuteAsync(
        Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (ArtimationJobTenantException exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (ArtimationValidationException exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status400BadRequest);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status403Forbidden);
        }
    }
}