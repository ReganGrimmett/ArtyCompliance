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
    ComplianceOperationsSoftwareGovernanceEndpoints
{
    public static void
        MapComplianceOperationsSoftwareGovernanceEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/compliance-operations/software")
                .EnforceTargetOrganizationBoundary();

        group.MapPost(
                "/products/{softwareProductId:guid}/authorize",
                AuthorizeProductAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Software.AuthorizeProduct);

        group.MapPost(
                "/products/{softwareProductId:guid}/exception",
                ExceptProductAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Software.AuthorizeProduct);

        group.MapPost(
                "/products/{softwareProductId:guid}/unauthorized",
                MarkProductUnauthorizedAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Software.MarkUnauthorized);

        group.MapPost(
                "/versions/{softwareVersionId:guid}/authorize",
                AuthorizeVersionAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Software.AuthorizeVersion);

        group.MapPost(
                "/versions/{softwareVersionId:guid}/exception",
                ExceptVersionAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Software.AuthorizeVersion);

        group.MapPost(
                "/versions/{softwareVersionId:guid}/unauthorized",
                MarkVersionUnauthorizedAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Software.MarkUnauthorized);
    }

    private static Task<IResult> AuthorizeProductAsync(
        Guid organizationId,
        Guid softwareProductId,
        ComplianceSoftwareGovernanceRequest request,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken) =>
        ExecuteProductAsync(
            organizationId,
            softwareProductId,
            ComplianceOperationsSoftwareGovernanceStatuses
                .Authorized,
            ArtyPermissions.ComplianceOperations
                .Software.AuthorizeProduct,
            request,
            accessService,
            resolver,
            cancellationToken);

    private static Task<IResult> ExceptProductAsync(
        Guid organizationId,
        Guid softwareProductId,
        ComplianceSoftwareGovernanceRequest request,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken) =>
        ExecuteProductAsync(
            organizationId,
            softwareProductId,
            ComplianceOperationsSoftwareGovernanceStatuses
                .Exception,
            ArtyPermissions.ComplianceOperations
                .Software.AuthorizeProduct,
            request,
            accessService,
            resolver,
            cancellationToken);

    private static Task<IResult>
        MarkProductUnauthorizedAsync(
            Guid organizationId,
            Guid softwareProductId,
            ComplianceSoftwareGovernanceRequest request,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        ExecuteProductAsync(
            organizationId,
            softwareProductId,
            ComplianceOperationsSoftwareGovernanceStatuses
                .Unauthorized,
            ArtyPermissions.ComplianceOperations
                .Software.MarkUnauthorized,
            request,
            accessService,
            resolver,
            cancellationToken);

    private static Task<IResult> AuthorizeVersionAsync(
        Guid organizationId,
        Guid softwareVersionId,
        ComplianceSoftwareGovernanceRequest request,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken) =>
        ExecuteVersionAsync(
            organizationId,
            softwareVersionId,
            ComplianceOperationsSoftwareGovernanceStatuses
                .Authorized,
            ArtyPermissions.ComplianceOperations
                .Software.AuthorizeVersion,
            request,
            accessService,
            resolver,
            cancellationToken);

    private static Task<IResult> ExceptVersionAsync(
        Guid organizationId,
        Guid softwareVersionId,
        ComplianceSoftwareGovernanceRequest request,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken) =>
        ExecuteVersionAsync(
            organizationId,
            softwareVersionId,
            ComplianceOperationsSoftwareGovernanceStatuses
                .Exception,
            ArtyPermissions.ComplianceOperations
                .Software.AuthorizeVersion,
            request,
            accessService,
            resolver,
            cancellationToken);

    private static Task<IResult>
        MarkVersionUnauthorizedAsync(
            Guid organizationId,
            Guid softwareVersionId,
            ComplianceSoftwareGovernanceRequest request,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        ExecuteVersionAsync(
            organizationId,
            softwareVersionId,
            ComplianceOperationsSoftwareGovernanceStatuses
                .Unauthorized,
            ArtyPermissions.ComplianceOperations
                .Software.MarkUnauthorized,
            request,
            accessService,
            resolver,
            cancellationToken);

    private static Task<IResult> ExecuteProductAsync(
        Guid organizationId,
        Guid softwareProductId,
        string governanceStatus,
        string permission,
        ComplianceSoftwareGovernanceRequest request,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            permission,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new ComplianceOperationsSoftwareGovernanceService(
                        verifiedSecurity);

                return service.SetProductGovernanceAsync(
                    db,
                    new SetComplianceSoftwareProductGovernanceCommand(
                        organizationId,
                        softwareProductId,
                        request.ExpectedConcurrencyToken,
                        governanceStatus,
                        request.Reason),
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult> ExecuteVersionAsync(
        Guid organizationId,
        Guid softwareVersionId,
        string governanceStatus,
        string permission,
        ComplianceSoftwareGovernanceRequest request,
        ComplianceOperationsAccessService accessService,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            permission,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new ComplianceOperationsSoftwareGovernanceService(
                        verifiedSecurity);

                return service.SetVersionGovernanceAsync(
                    db,
                    new SetComplianceSoftwareVersionGovernanceCommand(
                        organizationId,
                        softwareVersionId,
                        request.ExpectedConcurrencyToken,
                        governanceStatus,
                        request.Reason),
                    token);
            },
            cancellationToken);
    }

    private static async Task<IResult>
        ExecuteAuthorizedAsync<TResult>(
            Guid organizationId,
            string permission,
            ComplianceOperationsAccessService accessService,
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
            ComplianceOperationsSoftwareGovernanceException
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

    private sealed class VerifiedCurrentSecurityContext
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

public sealed record ComplianceSoftwareGovernanceRequest(
    Guid ExpectedConcurrencyToken,
    string? Reason);