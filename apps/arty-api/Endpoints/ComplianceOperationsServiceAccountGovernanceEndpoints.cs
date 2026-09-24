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
    ComplianceOperationsServiceAccountGovernanceEndpoints
{
    public static void
        MapComplianceOperationsServiceAccountGovernanceEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/compliance-operations/service-accounts")
                .EnforceTargetOrganizationBoundary();

        group.MapPut(
                "/{serviceAccountProfileId:guid}/govern",
                GovernAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ServiceAccounts.Govern);
        group.MapPost(
                "/{serviceAccountProfileId:guid}/confirm",
                ConfirmAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ServiceAccounts.Confirm);

        group.MapPost(
                "/{serviceAccountProfileId:guid}/review-schedule-preview",
                PreviewReviewScheduleAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations.ServiceAccounts.Govern);

        group.MapPost(
                "/{serviceAccountProfileId:guid}/not-service-account",
                MarkNotServiceAccountAsync)
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .ServiceAccounts.Exclude);
    }

    private static Task<IResult>
        GovernAsync(
            Guid organizationId,
            Guid serviceAccountProfileId,
            GovernComplianceServiceAccountRequest request,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ServiceAccounts.Govern,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsServiceAccountGovernanceService(
                            verifiedSecurity);

                return service.GovernAsync(
                    db,
                    MapGovernanceCommand(organizationId, serviceAccountProfileId, request),
                    token);
            },
            cancellationToken);
    }
    private static GovernComplianceServiceAccountCommand MapGovernanceCommand(
        Guid organizationId, Guid profileId, GovernComplianceServiceAccountRequest request) =>
        new(
            organizationId, profileId, request.ExpectedConcurrencyToken,
            request.Purpose, request.BusinessOwnerUserId, request.TechnicalOwnerUserId,
            request.AssociatedApplicationService, request.InteractiveSignInAllowed,
            request.ExpectedPrivilegeLevel, request.ExpectedSystems,
            request.ExpirationOrReviewDateUtc, request.ReviewCadence, request.NextReviewAtUtc,
            request.Notes, request.ExceptionJustification, request.Reason)
        {
            ReviewSchedule = request.ReviewSchedule
        };

    private static Task<IResult> PreviewReviewScheduleAsync(
        Guid organizationId, Guid serviceAccountProfileId,
        PreviewComplianceServiceAccountReviewScheduleRequest request,
        ComplianceOperationsAccessService accessService, TenantDbContextResolver resolver,
        CancellationToken cancellationToken) =>
        ExecuteAuthorizedAsync(
            organizationId, ArtyPermissions.ComplianceOperations.ServiceAccounts.Govern,
            accessService, resolver,
            (db, security, token) =>
                new ComplianceOperationsServiceAccountGovernanceService(security)
                    .PreviewReviewScheduleAsync(db, organizationId, serviceAccountProfileId,
                        request.ExpectedConcurrencyToken, request.ReviewSchedule, token),
            cancellationToken);

    private static Task<IResult>
        ConfirmAsync(
            Guid organizationId,
            Guid serviceAccountProfileId,
            ConfirmComplianceServiceAccountRequest request,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        if (request.Governance is not null)
        {
            return ExecuteAuthorizedAsync(
                organizationId, ArtyPermissions.ComplianceOperations.ServiceAccounts.Confirm,
                accessService, resolver,
                (db, security, token) =>
                    new ComplianceOperationsServiceAccountGovernanceService(security)
                        .ConfirmWithGovernanceAsync(
                            db,
                            new ConfirmComplianceServiceAccountCommand(
                                organizationId, serviceAccountProfileId,
                                request.ExpectedConcurrencyToken, request.Subtype, request.Reason),
                            MapGovernanceCommand(organizationId, serviceAccountProfileId, request.Governance),
                            token),
                cancellationToken,
                additionalPermission: ArtyPermissions.ComplianceOperations.ServiceAccounts.Govern);
        }

        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ServiceAccounts.Confirm,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsServiceAccountGovernanceService(
                            verifiedSecurity);

                return service.ConfirmAsync(
                    db,
                    new ConfirmComplianceServiceAccountCommand(
                        organizationId,
                        serviceAccountProfileId,
                        request.ExpectedConcurrencyToken,
                        request.Subtype,
                        request.Reason),
                    token);
            },
            cancellationToken);
    }

    private static Task<IResult>
        MarkNotServiceAccountAsync(
            Guid organizationId,
            Guid serviceAccountProfileId,
            MarkComplianceServiceAccountNotServiceAccountRequest
                request,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        return ExecuteAuthorizedAsync(
            organizationId,
            ArtyPermissions.ComplianceOperations
                .ServiceAccounts.Exclude,
            accessService,
            resolver,
            (
                db,
                verifiedSecurity,
                token) =>
            {
                var service =
                    new
                        ComplianceOperationsServiceAccountGovernanceService(
                            verifiedSecurity);

                return service.MarkNotServiceAccountAsync(
                    db,
                    new
                        MarkComplianceServiceAccountNotServiceAccountCommand(
                            organizationId,
                            serviceAccountProfileId,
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
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            Func<
                TenantDbContext,
                ICurrentSecurityContext,
                CancellationToken,
                Task<TResult>>
                operation,
            CancellationToken cancellationToken,
            string? additionalPermission = null)
    {
        try
        {
            /*
             * Control-plane authorization always precedes tenant DB
             * access. RequireAsync revalidates membership,
             * delegation/grant authority, provider-client
             * relationship, and the live effective permission set.
             */
            var access =
                await accessService.RequireAsync(
                    new ComplianceOperationsTarget(
                        ComplianceOperationsTarget
                            .Organization,
                        organizationId),
                    permission,
                    cancellationToken);

            if (additionalPermission is not null)
            {
                // Both authorities must be verified before any tenant database is opened.
                access = await accessService.RequireAsync(
                    new ComplianceOperationsTarget(
                        ComplianceOperationsTarget.Organization, organizationId),
                    additionalPermission, cancellationToken);
                // The service rechecks the complete permission union against this
                // final verified context, preventing a permission-change race.
            }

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
            ComplianceOperationsServiceAccountGovernanceException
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
    GovernComplianceServiceAccountRequest(
        Guid ExpectedConcurrencyToken,
        string? Purpose,
        Guid? BusinessOwnerUserId,
        Guid? TechnicalOwnerUserId,
        string? AssociatedApplicationService,
        bool? InteractiveSignInAllowed,
        string? ExpectedPrivilegeLevel,
        IReadOnlyList<string>? ExpectedSystems,
        DateTime? ExpirationOrReviewDateUtc,
        string? ReviewCadence,
        DateTime? NextReviewAtUtc,
        string? Notes,
        string? ExceptionJustification,
        string? Reason)
{
    public ComplianceServiceAccountReviewScheduleInput? ReviewSchedule { get; init; }
}
public sealed record
    ConfirmComplianceServiceAccountRequest(
        Guid ExpectedConcurrencyToken,
        string Subtype,
        string? Reason)
{
    public GovernComplianceServiceAccountRequest? Governance { get; init; }
}

public sealed record PreviewComplianceServiceAccountReviewScheduleRequest(
    Guid ExpectedConcurrencyToken,
    ComplianceServiceAccountReviewScheduleInput ReviewSchedule);

public sealed record
    MarkComplianceServiceAccountNotServiceAccountRequest(
        Guid ExpectedConcurrencyToken,
        string Reason);