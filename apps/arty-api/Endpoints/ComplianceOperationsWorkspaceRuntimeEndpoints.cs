using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Endpoints;

public sealed record ComplianceWorkspaceAttentionResponse(
    string TargetKind, Guid TargetId, Guid UserId, CompliancePendingChangeAttention Attention);

public sealed record ComplianceWorkspaceSourceHealthResponse(
    string TargetKind, Guid TargetId, DateTime EvaluatedAtUtc, bool CanSync,
    IReadOnlyList<ComplianceOperationsSourceHealthResult> Items);

public sealed record ComplianceWorkspaceSourceSyncResponse(
    string TargetKind, Guid TargetId, ComplianceOperationsSourceSyncDispatchResult Result);

public static class ComplianceWorkspaceExecutionIdentity
{
    public static bool Matches(ActiveSecurityContext issued, ActiveSecurityContext current)
    {
        ArgumentNullException.ThrowIfNull(issued);
        ArgumentNullException.ThrowIfNull(current);
        return issued.UserId == current.UserId &&
            issued.TargetOrganizationId == current.TargetOrganizationId &&
            issued.ActorOrganizationId == current.ActorOrganizationId &&
            issued.AccessPath == current.AccessPath &&
            issued.AccessGrantId == current.AccessGrantId &&
            issued.Designation == current.Designation &&
            issued.AssessmentId == current.AssessmentId;
    }
}

/// <summary>
/// Explicit target-kind routes reuse canonical settings, reviews, authority,
/// source-health evaluation and the existing inventory synchronization dispatcher.
/// The existing organization routes remain available for established callers.
/// </summary>
public static class ComplianceOperationsWorkspaceRuntimeEndpoints
{
    public static IEndpointRouteBuilder MapComplianceOperationsWorkspaceRuntimeEndpoints(
        this IEndpointRouteBuilder app)
    {
        const string root = "/api/compliance-operations/targets/{targetKind}/{targetId:guid}";

        app.MapGet(root + "/attention", GetAttentionAsync)
            .RequirePermission(P.ChangeReviews.View);

        app.MapGet(root + "/sources/health", GetSourceHealthAsync)
            .RequirePermission(P.Sources.ViewHealth);

        app.MapPost(root + "/sources/{sourceKey}/sync", SyncSourceAsync)
            .RequirePermission(P.Sources.Sync);

        return app;
    }

    private static Task<IResult> GetAttentionAsync(
        string targetKind, Guid targetId,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver, HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl = "no-store";
        return ExecuteAsync(async () =>
        {
            var target = new ComplianceOperationsTarget(targetKind, targetId);
            var access = await accessService.RequireAsync(
                target, P.ChangeReviews.View, cancellationToken);
            await using var db = await resolver.CreateAsync(target.Id, cancellationToken);
            var attention = await new ComplianceOperationsWorkspaceAttentionReadService()
                .ProjectAsync(db, target.Id, access.SecurityContext.Permissions,
                    DateTime.UtcNow, cancellationToken);

            return Results.Ok(new ComplianceWorkspaceAttentionResponse(
                target.Kind, target.Id, access.SecurityContext.UserId, attention));
        });
    }

    private static Task<IResult> GetSourceHealthAsync(
        string targetKind, Guid targetId,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver,
        ComplianceOperationsSourceHealthTenantService service,
        HttpContext http, CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl = "no-store";
        return ExecuteAsync(async () =>
        {
            var target = new ComplianceOperationsTarget(targetKind, targetId);
            var access = await accessService.RequireAsync(
                target, P.Sources.ViewHealth, cancellationToken);
            await using var db = await resolver.CreateAsync(target.Id, cancellationToken);
            var now = DateTime.UtcNow;
            var items = await service.EvaluateAsync(db, target.Id, now, cancellationToken);

            return Results.Ok(new ComplianceWorkspaceSourceHealthResponse(
                target.Kind, target.Id, now, access.Can(P.Sources.Sync),
                items.Where(item => item.IsVisible).ToArray()));
        });
    }

    private static Task<IResult> SyncSourceAsync(
        string targetKind, Guid targetId, string sourceKey,
        ComplianceOperationsManualSourceSyncRequest request,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver,
        ComplianceOperationsSourceSyncDispatcherTenantService dispatcher,
        HttpContext http, CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl = "no-store";
        return ExecuteAsync(async () =>
        {
            var target = new ComplianceOperationsTarget(targetKind, targetId);
            var issued = await accessService.RequireAsync(
                target, P.Sources.Sync, cancellationToken);

            if (request.IdempotencyKey == Guid.Empty)
                return Problem(400, "compliance.sources.sync.idempotency_required",
                    "A non-empty Manual Sync idempotency key is required.");

            var canonicalSource = ComplianceOperationsSourceSyncDispatcherTenantService
                .NormalizeSourceKey(sourceKey);
            await using var db = await resolver.CreateAsync(target.Id, cancellationToken);

            // Never retain a revoked membership, grant or permission across the async boundary.
            var current = await accessService.RequireAsync(
                target, P.Sources.Sync, cancellationToken);
            if (!ComplianceWorkspaceExecutionIdentity.Matches(
                    issued.SecurityContext, current.SecurityContext) ||
                !ComplianceOperationsSourceSyncExecutionContextFactory.TryCreate(
                    current.SecurityContext, target.Id, out var execution) ||
                execution is null)
                return Problem(409, "compliance.sources.sync.security_context_changed",
                    "The active security context changed. Reload before retrying.");

            // Keep the canonical key format. This is inventory sync, not Admin Users sync.
            var result = await dispatcher.DispatchAsync(
                db,
                new ComplianceOperationsSourceSyncDispatchCommand(
                    target.Id, canonicalSource, ComplianceOperationsSyncModes.Manual,
                    $"manual:{request.IdempotencyKey:N}", execution.RequestedByUserId,
                    execution.ActorOrganizationId, execution.AccessPath,
                    execution.Designation, execution.AccessGrantId),
                cancellationToken);

            return Results.Ok(new ComplianceWorkspaceSourceSyncResponse(
                target.Kind, target.Id, result));
        });
    }

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try { return await operation(); }
        catch (ComplianceOperationsAccessException exception)
        {
            return Problem(exception.StatusCode, exception.Code, exception.Message);
        }
        catch (OrganizationDataAuthorityUnavailableException exception)
        {
            return Problem(409, exception.Code, "The target data authority is not available.");
        }
        catch (ComplianceOperationsSettingsValidationException exception)
        {
            return Problem(422, exception.Code, exception.Message);
        }
        catch (ComplianceMicrosoftRuntimeException exception)
        {
            return Problem(exception.StatusCode, exception.Code, exception.Message);
        }
        catch (ComplianceOperationsInventoryIngestionException exception)
        {
            return Problem(422, exception.Code, exception.Message);
        }
    }

    private static IResult Problem(int status, string code, string message) =>
        Results.Problem(statusCode: status, title: message,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
