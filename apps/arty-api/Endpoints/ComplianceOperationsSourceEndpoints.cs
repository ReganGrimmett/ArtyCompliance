using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Api.Services.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Endpoints;

public static class ComplianceOperationsSourceEndpoints
{
    public static void
        MapComplianceOperationsSourceEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/compliance-operations/sources")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "/health",
                GetHealthAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .ViewHealth);

        group.MapPost(
                "/{sourceKey}/sync",
                ManualSyncAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Sync);
    }

    private static async Task<IResult>
        GetHealthAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            ComplianceOperationsSourceHealthTenantService service,
            CancellationToken cancellationToken)
    {
        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var result =
                await service.EvaluateAsync(
                    db,
                    organizationId,
                    DateTime.UtcNow,
                    cancellationToken);

            return Results.Ok(
                result);
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
        {
            return RuntimeFailure(
                exception);
        }
        catch (
            ComplianceOperationsSettingsValidationException
                exception)
        {
            return Results.Json(
                new
                {
                    code =
                        "compliance.source_health.configuration_invalid",

                    error =
                        exception.Message
                },
                statusCode:
                    StatusCodes.Status500InternalServerError);
        }
    }

    private static async Task<IResult>
        ManualSyncAsync(
            Guid organizationId,
            string sourceKey,
            ComplianceOperationsManualSourceSyncRequest request,
            TenantDbContextResolver resolver,
            ArtyDbContext controlPlane,
            ICurrentSecurityContext securityContext,
            ComplianceOperationsSourceSyncDispatcherTenantService
                dispatcher,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            return Results.NotFound();
        }

        if (
            current.AccessPath ==
                AccessPath.ExternalGrant ||
            current.AssessmentId.HasValue)
        {
            return Results.Forbid();
        }

        if (
            !current.HasPermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Sync))
        {
            return Results.Forbid();
        }

        if (
            !ComplianceOperationsSourceSyncExecutionContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var execution) ||
            execution is null)
        {
            return Results.Forbid();
        }

        if (request.IdempotencyKey == Guid.Empty)
        {
            return Results.BadRequest(
                new
                {
                    code =
                        "compliance.sources.sync.idempotency_required",

                    error =
                        "A non-empty Manual Sync idempotency key is required."
                });
        }

        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var result =
                await dispatcher.DispatchAsync(
                    db,
                    new ComplianceOperationsSourceSyncDispatchCommand(
                        organizationId,
                        sourceKey,
                        Arty.Application.ComplianceOperations
                            .ComplianceOperationsSyncModes
                            .Manual,
                        $"manual:{request.IdempotencyKey:N}",
                        execution.RequestedByUserId,
                        execution.ActorOrganizationId,
                        execution.AccessPath,
                        execution.Designation,
                        execution.AccessGrantId),
                    cancellationToken);

            /*
             * STEP240OBR33CR3B_MANUAL_SYNC_CHANGE_REVIEW_HANDOFF
             *
             * Source ingestion persists normalized changes before this
             * point. Do not return a successful Manual Sync receipt until
             * the source-driven changes produced by these exact sync runs
             * have been handed to the governed Change Review pipeline.
             *
             * Clearing tracked sync entities avoids stale tracker state
             * while retaining the same authorized tenant database.
             */
            db.ChangeTracker.Clear();

            var materialization =
                new ComplianceOperationsChangeReviewMaterializationService(
                    controlPlane);

            _ =
                await materialization
                    .ProcessPendingForSyncRunsAsync(
                        db,
                        organizationId,
                        result.Runs
                            .Select(
                                value =>
                                    value.SyncRunId)
                            .ToArray(),
                        cancellationToken);

            /*
             * Opportunistically drain one bounded batch of older pending
             * changes as recovery for successful source syncs completed
             * before this handoff existed. The background worker remains
             * authoritative for any remaining backlog.
             */
            db.ChangeTracker.Clear();

            _ =
                await materialization
                    .ProcessPendingAsync(
                        db,
                        organizationId,
                        maximumChanges:
                            1000,
                        cancellationToken);

            return Results.Ok(
                result);
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
        {
            return RuntimeFailure(
                exception);
        }
        catch (
            ComplianceOperationsInventoryIngestionException
                exception)
        {
            return Results.Json(
                new
                {
                    code =
                        exception.Code,

                    error =
                        exception.Message
                },
                statusCode:
                    StatusCodes.Status422UnprocessableEntity);
        }
    }

    private static IResult RuntimeFailure(
        ComplianceMicrosoftRuntimeException exception) =>
        Results.Json(
            new
            {
                code =
                    exception.Code,

                error =
                    exception.Message
            },
            statusCode:
                exception.StatusCode);
}

public sealed record
    ComplianceOperationsManualSourceSyncRequest(
        Guid IdempotencyKey);