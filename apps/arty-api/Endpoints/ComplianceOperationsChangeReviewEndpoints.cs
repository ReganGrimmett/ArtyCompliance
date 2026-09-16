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
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/compliance-operations/change-reviews")
                .EnforceTargetOrganizationBoundary();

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
        ExecuteAuthorizedAsync(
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
                    ComplianceChangeReviewLifecycleResult>>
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