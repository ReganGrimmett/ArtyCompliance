using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Services;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Endpoints;

/*
 * STEP240QC1C_INTUNE_GOVERNED_ENROLLMENT_ENDPOINTS
 *
 * Governed Intune enrollment endpoints preserve explicit actor/target
 * authorization for authenticated operations. The external completion
 * callback authenticates the short-lived signed package before opening
 * the target tenant database.
 */

public static class
    ComplianceIntuneConnectionEnrollmentEndpoints
{
    public static IEndpointRouteBuilder
        MapComplianceIntuneConnectionEnrollmentEndpoints(
            this IEndpointRouteBuilder app)
    {
        var authorized =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/compliance-operations/connections/intune/enrollments")
                .EnforceTargetOrganizationBoundary();

        authorized.MapPost(
                "",
                IssueAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure);

        authorized.MapPost(
                "/package",
                GeneratePackageAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure);

        authorized.MapGet(
                "/current",
                GetCurrentAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure);

        authorized.MapGet(
                "/microsoft-sources",
                ListMicrosoftSourcesAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure);
        authorized.MapGet(
                "/{enrollmentId:guid}",
                GetAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure);

        authorized.MapPost(
                "/{enrollmentId:guid}/revoke",
                RevokeAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure);
        authorized.MapPost(
                "/{enrollmentId:guid}/activate",
                ActivateAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure);
        /*
         * This endpoint is intentionally outside the target-bound
         * user-session route group. The only authority accepted here
         * is the short-lived, high-entropy, one-time enrollment token
         * issued for this exact Arty instance and Target Organization.
         */
        app.MapPost(
                "/api/organizations/{organizationId:guid}/compliance-operations/connections/intune/enrollments/{enrollmentId:guid}/complete",
                CompleteAsync)
            .AllowAnonymous();

        return app;
    }

    private static async Task<IResult> IssueAsync(
        Guid organizationId,
        IssueComplianceIntuneConnectionEnrollmentRequest
            request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        ComplianceIntuneConnectionEnrollmentTenantService
            service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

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
            current.AssessmentId.HasValue ||
            !current.HasPermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure))
        {
            return Results.Forbid();
        }

        if (
            !current.ActorOrganizationId.HasValue ||
            current.ActorOrganizationId.Value ==
                Guid.Empty)
        {
            return Results.Forbid();
        }

        var actorOrganizationId =
            current.ActorOrganizationId.Value;

        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var result =
                await service.IssueAsync(
                    db,
                    new
                        IssueComplianceIntuneConnectionEnrollmentCommand(
                            organizationId,
                            request.MicrosoftSourceId,
                            current.UserId,
                            actorOrganizationId,
                            current.AccessPath.ToString(),
                            current.Designation?.ToString(),
                            current.AccessGrantId),
                    cancellationToken);

            return Results.Ok(
                result);
        }
        catch (
            ComplianceIntuneConnectionEnrollmentException
                exception)
        {
            return Failure(
                exception);
        }
    }

    private static async Task<IResult> GeneratePackageAsync(
        Guid organizationId,
        IssueComplianceIntuneConnectionEnrollmentRequest
            request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        ComplianceIntuneConnectionEnrollmentTenantService
            enrollmentService,
        ComplianceIntuneOnboardingPackageService
            packageService,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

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
            current.AssessmentId.HasValue ||
            !current.HasPermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure) ||
            current.UserId == Guid.Empty ||
            !current.ActorOrganizationId.HasValue ||
            current.ActorOrganizationId.Value ==
                Guid.Empty)
        {
            return Results.Forbid();
        }

        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var issue =
                await enrollmentService.IssueAsync(
                    db,
                    new
                        IssueComplianceIntuneConnectionEnrollmentCommand(
                            organizationId,
                            request.MicrosoftSourceId,
                            current.UserId,
                            current.ActorOrganizationId.Value,
                            current.AccessPath.ToString(),
                            current.Designation?.ToString(),
                            current.AccessGrantId),
                    cancellationToken);

            var package =
                packageService.Build(
                    issue);

            http.Response.Headers[
                "X-Arty-Enrollment-Id"] =
                    package.EnrollmentId
                        .ToString("D");

            http.Response.Headers[
                "X-Arty-Enrollment-Expires-At"] =
                    package.ExpiresAtUtc
                        .ToUniversalTime()
                        .ToString("O");

            http.Response.Headers[
                "X-Arty-Package-Sha256"] =
                    package.Sha256;

            return Results.File(
                package.Content,
                contentType:
                    "application/zip",
                fileDownloadName:
                    package.FileName);
        }
        catch (
            ComplianceIntuneConnectionEnrollmentException
                exception)
        {
            return Failure(
                exception);
        }
        catch (
            InvalidOperationException exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.intune.package.unavailable"
                    });
        }
    }
    private static async Task<IResult> GetCurrentAsync(
        Guid organizationId,
        TenantDbContextResolver resolver,
        ComplianceIntuneConnectionEnrollmentTenantService
            service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var state =
                await service.GetCurrentAsync(
                    db,
                    organizationId,
                    cancellationToken);

            return state is null
                ? Results.NoContent()
                : Results.Ok(
                    state);
        }
        catch (
            ComplianceIntuneConnectionEnrollmentException
                exception)
        {
            return Failure(
                exception);
        }
    }

    private static async Task<IResult> ListMicrosoftSourcesAsync(
        Guid organizationId,
        TenantDbContextResolver resolver,
        ComplianceIntuneConnectionEnrollmentTenantService
            service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            return Results.Ok(
                await service.ListMicrosoftSourcesAsync(
                    db,
                    organizationId,
                    cancellationToken));
        }
        catch (
            ComplianceIntuneConnectionEnrollmentException
                exception)
        {
            return Failure(
                exception);
        }
    }
    private static async Task<IResult> GetAsync(
        Guid organizationId,
        Guid enrollmentId,
        TenantDbContextResolver resolver,
        ComplianceIntuneConnectionEnrollmentTenantService
            service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            return Results.Ok(
                await service.GetAsync(
                    db,
                    organizationId,
                    enrollmentId,
                    cancellationToken));
        }
        catch (
            ComplianceIntuneConnectionEnrollmentException
                exception)
        {
            return Failure(
                exception);
        }
    }

    private static async Task<IResult> RevokeAsync(
        Guid organizationId,
        Guid enrollmentId,
        RevokeComplianceIntuneConnectionEnrollmentRequest
            request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        ComplianceIntuneConnectionEnrollmentTenantService
            service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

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
            current.AssessmentId.HasValue ||
            !current.HasPermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure))
        {
            return Results.Forbid();
        }

        if (
            !current.ActorOrganizationId.HasValue ||
            current.ActorOrganizationId.Value ==
                Guid.Empty)
        {
            return Results.Forbid();
        }

        var actorOrganizationId =
            current.ActorOrganizationId.Value;

        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            return Results.Ok(
                await service.RevokeAsync(
                    db,
                    new
                        RevokeComplianceIntuneConnectionEnrollmentCommand(
                            organizationId,
                            enrollmentId,
                            request.ExpectedConcurrencyToken,
                            current.UserId,
                            actorOrganizationId,
                            current.AccessPath.ToString(),
                            current.Designation?.ToString(),
                            current.AccessGrantId),
                    cancellationToken));
        }
        catch (
            ComplianceIntuneConnectionEnrollmentException
                exception)
        {
            return Failure(
                exception);
        }
    }

    private static async Task<IResult> ActivateAsync(
        Guid organizationId,
        Guid enrollmentId,
        ActivateComplianceIntuneConnectionEnrollmentRequest
            request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        ComplianceIntuneConnectionActivationTenantService
            service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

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
            current.AssessmentId.HasValue ||
            !current.HasPermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Configure) ||
            current.UserId == Guid.Empty ||
            !current.ActorOrganizationId.HasValue ||
            current.ActorOrganizationId.Value ==
                Guid.Empty)
        {
            return Results.Forbid();
        }

        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            return Results.Ok(
                await service.ActivateAsync(
                    db,
                    new
                        ActivateComplianceIntuneConnectionEnrollmentCommand(
                            organizationId,
                            enrollmentId,
                            request.ExpectedConcurrencyToken,
                            current.UserId,
                            current.ActorOrganizationId.Value,
                            current.AccessPath.ToString(),
                            current.Designation?.ToString(),
                            current.AccessGrantId),
                    cancellationToken));
        }
        catch (
            ComplianceIntuneConnectionEnrollmentException
                exception)
        {
            return Failure(
                exception);
        }
    }
    private static async Task<IResult> CompleteAsync(
        Guid organizationId,
        Guid enrollmentId,
        CompleteComplianceIntuneConnectionEnrollmentRequest
            request,
        TenantDbContextResolver resolver,
        IComplianceIntuneConnectionEnrollmentSecurity
            enrollmentSecurity,
        ComplianceIntuneConnectionEnrollmentTenantService
            service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        /*
         * STEP240P_DEFENDER_ENROLLMENT_ANONYMOUS_CALLBACK_AUTHORITY
         *
         * Do not open the tenant database until the package itself
         * has been authenticated with the Arty-instance signing key.
         * This follows the established Microsoft Graph callback
         * boundary: authenticated external capability first,
         * trusted non-bootstrapping tenant resolution second.
         */
        bool packageValid;

        try
        {
            packageValid =
                await enrollmentSecurity
                    .ValidatePackageSignatureAsync(
                        request.ArtyInstanceId,
                        organizationId,
                        enrollmentId,
                        request.PackageFingerprint,
                        request.ExpiresAtUtc,
                        request.PackageSignature,
                        cancellationToken);
        }
        catch (
            InvalidOperationException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status503ServiceUnavailable,
                title:
                    "Microsoft Intune onboarding package validation is not configured.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.intune.enrollment.signing_unavailable"
                    });
        }

        if (
            !packageValid ||
            request.ExpiresAtUtc.ToUniversalTime() <=
                DateTime.UtcNow)
        {
            /*
             * Do not distinguish malformed, expired, or forged
             * package capabilities at this public boundary.
             */
            return Results.NotFound();
        }

        try
        {
            await using var db =
                await resolver
                    .CreateForTrustedMaintenanceAsync(
                        organizationId,
                        cancellationToken);

            return Results.Ok(
                await service.CompleteAsync(
                    db,
                    new
                        CompleteComplianceIntuneConnectionEnrollmentCommand(
                            organizationId,
                            enrollmentId,
                            request.EnrollmentToken,
                            request.ArtyInstanceId,
                            request.DirectoryTenantId,
                            request.ClientId,
                            request.EnterpriseApplicationId,
                            request.ServicePrincipalId,
                            request.CloudEnvironment,
                            request.PackageFingerprint,
                            request.ExpiresAtUtc,
                            request.GrantedPermissions),
                    cancellationToken));
        }
        catch (
            ComplianceIntuneConnectionEnrollmentException
                exception)
        {
            return Failure(
                exception);
        }
    }

    private static IResult Failure(
        ComplianceIntuneConnectionEnrollmentException
            exception) =>
        Results.Problem(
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

public sealed record
    IssueComplianceIntuneConnectionEnrollmentRequest(
        Guid? MicrosoftSourceId);

public sealed record
    ActivateComplianceIntuneConnectionEnrollmentRequest(
        Guid ExpectedConcurrencyToken);
public sealed record
    CompleteComplianceIntuneConnectionEnrollmentRequest(
        string EnrollmentToken,
        Guid ArtyInstanceId,
        Guid DirectoryTenantId,
        Guid ClientId,
        Guid EnterpriseApplicationId,
        Guid ServicePrincipalId,
        string CloudEnvironment,
        string PackageFingerprint,
        DateTime ExpiresAtUtc,
        string PackageSignature,
        IReadOnlyCollection<string>? GrantedPermissions);

public sealed record
    RevokeComplianceIntuneConnectionEnrollmentRequest(
        Guid ExpectedConcurrencyToken);