using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class
    ComplianceOperationsScheduledReviewEndpoints
{
    public sealed record
        DispositionScheduledReviewItemRequest(
            Guid ExpectedReviewConcurrencyToken,
            Guid ExpectedItemConcurrencyToken,
            string Disposition,
            string? Reason,
            string? LinkedWorkKind = null,
            Guid? LinkedWorkId = null);

    public sealed record
        BulkApproveScheduledReviewItemRequest(
            Guid ScheduledReviewItemId,
            Guid ExpectedItemConcurrencyToken,
            string? Reason = null);

    public sealed record
        BulkApproveScheduledReviewItemsRequest(
            Guid ExpectedReviewConcurrencyToken,
            IReadOnlyList<
                BulkApproveScheduledReviewItemRequest>?
                Items);

    public sealed record
        AttestScheduledReviewRequest(
            Guid ExpectedReviewConcurrencyToken,
            string Statement);

    public static void
        MapComplianceOperationsScheduledReviewEndpoints(
            this WebApplication app)
    {
        MapReadEndpoints(app);

        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/compliance-operations/scheduled-reviews")
                .EnforceTargetOrganizationBoundary();

        group.MapPost(
                "/{scheduledReviewId:guid}/items/{scheduledReviewItemId:guid}/disposition",
                DispositionAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ScheduledReviews.Execute);

        group.MapGet(
                "/{scheduledReviewId:guid}/items/{scheduledReviewItemId:guid}/remediation-candidates",
                ListRemediationCandidatesAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ScheduledReviews.Execute);

        group.MapPost(
                "/{scheduledReviewId:guid}/items/bulk-approve",
                BulkApproveAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ScheduledReviews.BulkApprove);

        group.MapPost(
                "/{scheduledReviewId:guid}/attest",
                AttestAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ScheduledReviews.Attest);
    }

    private static void MapReadEndpoints(
        WebApplication app)
    {
        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/scheduled-reviews",
                ListScheduledReviewsReadAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/scheduled-reviews/{scheduledReviewId:guid}",
                GetScheduledReviewReadAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Workspace.View);
    }

    private static async Task<IResult>
        ListScheduledReviewsReadAsync(
            string targetKind,
            Guid targetId,
            string? search,
            string? statuses,
            string? scopeKeys,
            bool? assignedToMeOnly,
            bool? overdueOnly,
            int? page,
            int? pageSize,
            string? sort,
            string? direction,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsReviewsReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.ListScheduledReviewsAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    new ComplianceOperationsScheduledReviewsListQuery(
                        search,
                        statuses,
                        scopeKeys,
                        assignedToMeOnly ?? false,
                        overdueOnly ?? false,
                        page ?? 1,
                        pageSize ?? 25,
                        sort,
                        direction),
                    cancellationToken));
        }
        catch (
            ComplianceOperationsReviewsReadException
                exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException
                exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException
                exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
    }

    private static async Task<IResult>
        GetScheduledReviewReadAsync(
            string targetKind,
            Guid targetId,
            Guid scheduledReviewId,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsReviewsReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.GetScheduledReviewDetailAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    scheduledReviewId,
                    cancellationToken));
        }
        catch (
            ComplianceOperationsReviewsReadException
                exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException
                exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException
                exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
    }

    private static Task<IResult>
        ListRemediationCandidatesAsync(
            Guid organizationId,
            Guid scheduledReviewId,
            Guid scheduledReviewItemId,
            string? search,
            int? take,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ScheduledReviews.Execute,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsScheduledReviewRemediationCandidateReadService(
                            verifiedSecurity);

                return service.ListAsync(
                    db,
                    organizationId,
                    scheduledReviewId,
                    scheduledReviewItemId,
                    search,
                    take ?? 25,
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        DispositionAsync(
            Guid organizationId,
            Guid scheduledReviewId,
            Guid scheduledReviewItemId,
            DispositionScheduledReviewItemRequest request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ScheduledReviews.Execute,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsScheduledReviewLifecycleService(
                            verifiedSecurity);

                return service.DispositionAsync(
                    db,
                    new
                        DispositionComplianceScheduledReviewItemCommand(
                            organizationId,
                            scheduledReviewId,
                            scheduledReviewItemId,
                            request
                                .ExpectedReviewConcurrencyToken,
                            request
                                .ExpectedItemConcurrencyToken,
                            request.Disposition,
                            request.Reason,
                            request.LinkedWorkKind,
                            request.LinkedWorkId),
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        BulkApproveAsync(
            Guid organizationId,
            Guid scheduledReviewId,
            BulkApproveScheduledReviewItemsRequest request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        var items =
            (request.Items ??
                Array.Empty<
                    BulkApproveScheduledReviewItemRequest>())
            .Select(
                item =>
                    new
                        BulkApproveComplianceScheduledReviewItemCommand(
                            item.ScheduledReviewItemId,
                            item.ExpectedItemConcurrencyToken,
                            item.Reason))
            .ToArray();

        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ScheduledReviews.BulkApprove,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsScheduledReviewLifecycleService(
                            verifiedSecurity);

                return service.BulkApproveAsync(
                    db,
                    new
                        BulkApproveComplianceScheduledReviewItemsCommand(
                            organizationId,
                            scheduledReviewId,
                            request
                                .ExpectedReviewConcurrencyToken,
                            items),
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        AttestAsync(
            Guid organizationId,
            Guid scheduledReviewId,
            AttestScheduledReviewRequest request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ScheduledReviews.Attest,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsScheduledReviewLifecycleService(
                            verifiedSecurity);

                return service.AttestAsync(
                    db,
                    new
                        AttestComplianceScheduledReviewCommand(
                            organizationId,
                            scheduledReviewId,
                            request
                                .ExpectedReviewConcurrencyToken,
                            request.Statement),
                    token);
            },
            cancellationToken);
    }

    private static async Task<IResult>
        ExecuteAuthorizedAsync<TResult>(
            Guid organizationId,
            string permission,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            Func<
                TenantDbContext,
                ICurrentSecurityContext,
                CancellationToken,
                Task<TResult>>
                operation,
            CancellationToken cancellationToken)
    {
        try
        {
            /*
             * Control-plane authorization precedes all tenant data
             * access. RequireAsync revalidates current membership,
             * provider/client relationship, delegation/grant limits,
             * actor membership, current role permissions, and the
             * canonical organization data authority.
             */
            var access =
                await accessService.RequireAsync(
                    new ComplianceOperationsTarget(
                        ComplianceOperationsTarget
                            .Organization,
                        organizationId),
                    permission,
                    cancellationToken);

            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            /*
             * The lifecycle service receives only the live,
             * intersected authority returned by RequireAsync.
             * Subject-specific *.Certify enforcement then occurs
             * against the Scheduled Review's immutable scope.
             */
            var verifiedSecurity =
                new VerifiedCurrentSecurityContext(
                    access.SecurityContext);

            return Results.Ok(
                await operation(
                    db,
                    verifiedSecurity,
                    cancellationToken));
        }
        catch (
            ComplianceOperationsAccessException
                exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<
                        string,
                        object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException
                exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<
                        string,
                        object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsScheduledReviewLifecycleException
                exception)
        {
            return Results.Json(
                new
                {
                    error =
                        exception.Message,

                    code =
                        exception.Code
                },
                statusCode:
                    exception.StatusCode);
        }
    }

    private sealed class
        VerifiedCurrentSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public VerifiedCurrentSecurityContext(
            ActiveSecurityContext current)
        {
            _current =
                current ??
                throw new ArgumentNullException(
                    nameof(current));
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }
}