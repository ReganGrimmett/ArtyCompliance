using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Endpoints;

public static class
    ComplianceOperationsChangeReviewEndpoints
{
    public static void
        MapComplianceOperationsChangeReviewEndpoints(
            this WebApplication app)
    {
        MapReadEndpoints(app);

        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/compliance-operations/change-reviews")
                .EnforceTargetOrganizationBoundary();

        group.MapPost(
                "/bulk-approve",
                BulkApproveAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.BulkApprove);

        group.MapGet(
                "/{changeReviewId:guid}/remediation-candidates",
                ListRemediationCandidatesAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.Decline);

        group.MapPut(
                "/{changeReviewId:guid}/remediation",
                AssociateRemediationAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.Decline);

        group.MapPut(
                "/{changeReviewId:guid}/support-case",
                ManageSupportCaseAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.ManageSupportCase);
        group.MapPost(
                "/{changeReviewId:guid}/viewed",
                ViewedAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.View);

        group.MapPost(
                "/{changeReviewId:guid}/approve",
                ApproveAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.Approve);

        group.MapPost(
                "/{changeReviewId:guid}/decline",
                DeclineAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.Decline);

        /*
         * Resolve remains the closeout continuation of a declined
         * remediation decision and therefore retains the canonical
         * ChangeReviews.Decline permission.
         */
        group.MapPost(
                "/{changeReviewId:guid}/resolve",
                ResolveAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ChangeReviews.Decline);
    }

    private static void MapReadEndpoints(
        WebApplication app)
    {
        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/change-reviews",
                ListChangeReviewsReadAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/change-reviews/{changeReviewId:guid}",
                GetChangeReviewReadAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Workspace.View);
    }

    private static async Task<IResult>
        ListChangeReviewsReadAsync(
            string targetKind,
            Guid targetId,
            string? search,
            string? statuses,
            string? categories,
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
                await service.ListChangeReviewsAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    new ComplianceOperationsChangeReviewsListQuery(
                        search,
                        statuses,
                        categories,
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
        GetChangeReviewReadAsync(
            string targetKind,
            Guid targetId,
            Guid changeReviewId,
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
                await service.GetChangeReviewDetailAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    changeReviewId,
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
            Guid changeReviewId,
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
                .ChangeReviews.Decline,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsChangeReviewRemediationCandidateReadService(
                            verifiedSecurity);

                return service.ListAsync(
                    db,
                    organizationId,
                    changeReviewId,
                    search,
                    take ?? 25,
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        BulkApproveAsync(
            Guid organizationId,
            BulkApproveComplianceChangeReviewsRequest request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        var items =
            (request.Items ??
                Array.Empty<
                    BulkApproveComplianceChangeReviewItemRequest>())
            .Select(
                item =>
                    new
                        BulkApproveComplianceChangeReviewItemCommand(
                            item.ChangeReviewId,
                            item.ExpectedConcurrencyToken,
                            item.Reason))
            .ToArray();

        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ChangeReviews.BulkApprove,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsChangeReviewLifecycleService(
                            verifiedSecurity);

                return service.BulkApproveAsync(
                    db,
                    new BulkApproveComplianceChangeReviewsCommand(
                        organizationId,
                        items),
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        AssociateRemediationAsync(
            Guid organizationId,
            Guid changeReviewId,
            AssociateComplianceChangeReviewRemediationRequest
                request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ChangeReviews.Decline,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsChangeReviewLifecycleService(
                            verifiedSecurity);

                return service.AssociateRemediationAsync(
                    db,
                    new
                        AssociateComplianceChangeReviewRemediationCommand(
                            organizationId,
                            changeReviewId,
                            request.ExpectedConcurrencyToken,
                            request.LinkedWorkKind,
                            request.LinkedWorkId),
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        ManageSupportCaseAsync(
            Guid organizationId,
            Guid changeReviewId,
            ManageComplianceChangeReviewSupportCaseRequest
                request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ChangeReviews.ManageSupportCase,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsChangeReviewLifecycleService(
                            verifiedSecurity);

                return service.ManageSupportCaseAsync(
                    db,
                    new
                        ManageComplianceChangeReviewSupportCaseCommand(
                            organizationId,
                            changeReviewId,
                            request.ExpectedConcurrencyToken,
                            request.SupportCaseReference,
                            request.SupportCaseUrl),
                    token);
            },
            cancellationToken);
    }
    private static Task<IResult>
        ViewedAsync(
            Guid organizationId,
            Guid changeReviewId,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ChangeReviews.View,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsChangeReviewLifecycleService(
                            verifiedSecurity);

                return service.RecordViewedAsync(
                    db,
                    organizationId,
                    changeReviewId,
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        ApproveAsync(
            Guid organizationId,
            Guid changeReviewId,
            ApproveComplianceChangeReviewRequest request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ChangeReviews.Approve,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsChangeReviewLifecycleService(
                            verifiedSecurity);

                return service.ApproveAsync(
                    db,
                    new ApproveComplianceChangeReviewCommand(
                        organizationId,
                        changeReviewId,
                        request.ExpectedConcurrencyToken,
                        request.Reason),
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        DeclineAsync(
            Guid organizationId,
            Guid changeReviewId,
            DeclineComplianceChangeReviewRequest request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ChangeReviews.Decline,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsChangeReviewLifecycleService(
                            verifiedSecurity);

                return service.DeclineAsync(
                    db,
                    new DeclineComplianceChangeReviewCommand(
                        organizationId,
                        changeReviewId,
                        request.ExpectedConcurrencyToken,
                        request.Reason,
                        request.LinkedWorkKind,
                        request.LinkedWorkId),
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        ResolveAsync(
            Guid organizationId,
            Guid changeReviewId,
            ResolveComplianceChangeReviewRequest request,
            ComplianceOperationsAccessService
                accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ChangeReviews.Decline,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsChangeReviewLifecycleService(
                            verifiedSecurity);

                return service.ResolveAsync(
                    db,
                    new ResolveComplianceChangeReviewCommand(
                        organizationId,
                        changeReviewId,
                        request.ExpectedConcurrencyToken,
                        request.Reason),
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
                Task<
                    TResult>>
                operation,
            CancellationToken cancellationToken)
    {
        try
        {
            /*
             * Canonical control-plane authorization MUST happen
             * before tenant data access. RequireAsync revalidates:
             * - direct membership;
             * - delegated grants;
             * - provider/client relationship;
             * - actor membership;
             * - current role permissions;
             * - canonical data authority.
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
             * The lifecycle service receives the canonical effective
             * permission set returned by the live authority service,
             * never the potentially stale request-context permission
             * collection.
             *
             * Its existing subject-level CanAccessSubject check then
             * operates on the live intersected permission set.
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
            ComplianceOperationsChangeReviewLifecycleException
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

public sealed record
    BulkApproveComplianceChangeReviewsRequest(
        IReadOnlyList<
            BulkApproveComplianceChangeReviewItemRequest>?
            Items);

public sealed record
    BulkApproveComplianceChangeReviewItemRequest(
        Guid ChangeReviewId,
        Guid ExpectedConcurrencyToken,
        string? Reason);

public sealed record
    AssociateComplianceChangeReviewRemediationRequest(
        Guid ExpectedConcurrencyToken,
        string LinkedWorkKind,
        Guid LinkedWorkId);

public sealed record
    ManageComplianceChangeReviewSupportCaseRequest(
        Guid ExpectedConcurrencyToken,
        string? SupportCaseReference,
        string? SupportCaseUrl);
public sealed record
    ApproveComplianceChangeReviewRequest(
        Guid ExpectedConcurrencyToken,
        string? Reason);

public sealed record
    DeclineComplianceChangeReviewRequest(
        Guid ExpectedConcurrencyToken,
        string Reason,
        string LinkedWorkKind,
        Guid LinkedWorkId);

public sealed record
    ResolveComplianceChangeReviewRequest(
        Guid ExpectedConcurrencyToken,
        string? Reason);