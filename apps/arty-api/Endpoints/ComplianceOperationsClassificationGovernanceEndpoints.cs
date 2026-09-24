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
    ComplianceOperationsClassificationGovernanceEndpoints
{
    public static void
        MapComplianceOperationsClassificationGovernanceEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/compliance-operations")
                .EnforceTargetOrganizationBoundary();

        group.MapPut(
                "/users/{userId:guid}/classification",
                SetUserClassificationAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Users.Classify);

        group.MapPut(
                "/devices/{deviceId:guid}/classification",
                SetDeviceClassificationAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Devices.Classify);
    }

    private static Task<IResult>
        SetUserClassificationAsync(
            Guid organizationId,
            Guid userId,
            SetComplianceClassificationRequest request,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .Users.Classify,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsClassificationGovernanceService(
                            verifiedSecurity);

                return service
                    .SetUserClassificationAsync(
                        db,
                        organizationId,
                        userId,
                        new SetComplianceUserClassificationCommand(
                            request.ExpectedConcurrencyToken,
                            request.ClassificationKey,
                            request.Reason),
                        token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        SetDeviceClassificationAsync(
            Guid organizationId,
            Guid deviceId,
            SetComplianceClassificationRequest request,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .Devices.Classify,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsClassificationGovernanceService(
                            verifiedSecurity);

                return service
                    .SetDeviceClassificationAsync(
                        db,
                        organizationId,
                        deviceId,
                        new SetComplianceDeviceClassificationCommand(
                            request.ExpectedConcurrencyToken,
                            request.ClassificationKey,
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
            /*
             * Live control-plane authorization must complete before
             * the target tenant database is opened.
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
            ComplianceOperationsClassificationGovernanceException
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

public sealed record SetComplianceClassificationRequest(
    Guid ExpectedConcurrencyToken,
    string ClassificationKey,
    string? Reason);