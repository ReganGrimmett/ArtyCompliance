using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Services;
using Arty.Api.Services.Assessments;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentConfigurationEndpoints
{
    public static void
        MapAssessmentConfigurationEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/configuration")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                GetConfigurationAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);

        group.MapPut(
                "",
                UpdateConfigurationAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);

        group.MapGet(
                "/directory/c3paos",
                GetC3PaoDirectoryAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);

        group.MapGet(
                "/directory/assessors",
                GetAssessorDirectoryAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);

        group.MapGet(
                "/directory/resources",
                GetResourceDirectoryAsync)
            .RequirePermission(
                ArtyPermissions.Work.Assign);

        group.MapPut(
                "/assessors",
                ReplaceAssessorsAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);
    }

    private static Task<IResult>
        GetConfigurationAsync(
            Guid organizationId,
            Guid assessmentId,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                await using var tenantDb =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var tenantService =
                    new AssessmentConfigurationTenantService();

                var snapshot =
                    await tenantService.GetAsync(
                        tenantDb,
                        assessmentId,
                        cancellationToken);

                if (snapshot is null)
                {
                    return Results.NotFound();
                }

                var directory =
                    new AssessmentParticipantDirectoryService(
                        controlDb,
                        securityContext);

                return Results.Ok(
                    await ToResultAsync(
                        organizationId,
                        snapshot,
                        directory,
                        cancellationToken));
            });

    private static Task<IResult>
        UpdateConfigurationAsync(
            Guid organizationId,
            Guid assessmentId,
            UpdateAssessmentConfigurationRequest request,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                var current =
                    await RequireCurrentAsync(
                        securityContext,
                        organizationId,
                        assessmentId,
                        cancellationToken);

                await using var tenantDb =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var tenantService =
                    new AssessmentConfigurationTenantService();

                var existing =
                    await tenantService.GetAsync(
                        tenantDb,
                        assessmentId,
                        cancellationToken);

                if (existing is null)
                {
                    return Results.NotFound();
                }

                var directory =
                    new AssessmentParticipantDirectoryService(
                        controlDb,
                        securityContext);

                if (
                    request.C3PaoOrganizationId
                        .HasValue &&
                    !await directory
                        .IsC3PaoCandidateAsync(
                            organizationId,
                            assessmentId,
                            request
                                .C3PaoOrganizationId
                                .Value,
                            cancellationToken))
                {
                    return Results.BadRequest(
                        new
                        {
                            code =
                                "assessment.configuration.c3pao_invalid",
                            error =
                                "The selected C3PAO is not an active Provider relationship for the target Organization."
                        });
                }

                if (
                    existing.Assessors.Count >
                        0 &&
                    !await directory
                        .AreAssessorCandidatesAsync(
                            organizationId,
                            assessmentId,
                            request.C3PaoOrganizationId,
                            existing.Assessors
                                .Select(
                                    x => x.UserId),
                            cancellationToken))
                {
                    return Results.Conflict(
                        new
                        {
                            code =
                                "assessment.configuration.assessor_scope_conflict",
                            error =
                                "The selected C3PAO would make one or more current assessor assignments ineligible. Update assessors first."
                        });
                }

                await tenantService
                    .UpdateConfigurationAsync(
                        tenantDb,
                        assessmentId,
                        request,
                        current,
                        cancellationToken);

                var updated =
                    await tenantService.GetAsync(
                        tenantDb,
                        assessmentId,
                        cancellationToken)
                    ?? throw new InvalidOperationException(
                        "Updated assessment configuration could not be reloaded.");

                return Results.Ok(
                    await ToResultAsync(
                        organizationId,
                        updated,
                        directory,
                        cancellationToken));
            });

    private static Task<IResult>
        GetC3PaoDirectoryAsync(
            Guid organizationId,
            Guid assessmentId,
            string? search,
            ArtyDbContext controlDb,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                var directory =
                    new AssessmentParticipantDirectoryService(
                        controlDb,
                        securityContext);

                return Results.Ok(
                    await directory
                        .ListC3PaoCandidatesAsync(
                            organizationId,
                            assessmentId,
                            search,
                            cancellationToken));
            });

    private static Task<IResult>
        GetAssessorDirectoryAsync(
            Guid organizationId,
            Guid assessmentId,
            string? search,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                await using var tenantDb =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var tenantService =
                    new AssessmentConfigurationTenantService();

                var snapshot =
                    await tenantService.GetAsync(
                        tenantDb,
                        assessmentId,
                        cancellationToken);

                if (snapshot is null)
                {
                    return Results.NotFound();
                }

                var directory =
                    new AssessmentParticipantDirectoryService(
                        controlDb,
                        securityContext);

                return Results.Ok(
                    await directory
                        .ListAssessorCandidatesAsync(
                            organizationId,
                            assessmentId,
                            snapshot
                                .C3PaoOrganizationId,
                            search,
                            cancellationToken));
            });

    private static Task<IResult>
        GetResourceDirectoryAsync(
            Guid organizationId,
            Guid assessmentId,
            string? search,
            ArtyDbContext controlDb,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                var directory =
                    new AssessmentParticipantDirectoryService(
                        controlDb,
                        securityContext);

                return Results.Ok(
                    await directory
                        .ListResourceCandidatesAsync(
                            organizationId,
                            assessmentId,
                            search,
                            cancellationToken));
            });

    private static Task<IResult>
        ReplaceAssessorsAsync(
            Guid organizationId,
            Guid assessmentId,
            ReplaceAssessmentAssessorsRequest request,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                var current =
                    await RequireCurrentAsync(
                        securityContext,
                        organizationId,
                        assessmentId,
                        cancellationToken);

                await using var tenantDb =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var tenantService =
                    new AssessmentConfigurationTenantService();

                var snapshot =
                    await tenantService.GetAsync(
                        tenantDb,
                        assessmentId,
                        cancellationToken);

                if (snapshot is null)
                {
                    return Results.NotFound();
                }

                var directory =
                    new AssessmentParticipantDirectoryService(
                        controlDb,
                        securityContext);

                if (
                    !await directory
                        .AreAssessorCandidatesAsync(
                            organizationId,
                            assessmentId,
                            snapshot
                                .C3PaoOrganizationId,
                            request.Assessors
                                .Select(
                                    x => x.UserId),
                            cancellationToken))
                {
                    return Results.BadRequest(
                        new
                        {
                            code =
                                "assessment.configuration.assessor_invalid",
                            error =
                                "One or more selected assessors are not eligible in the current Provider/C3PAO or external-assessor directory."
                        });
                }

                await tenantService
                    .ReplaceAssessorsAsync(
                        tenantDb,
                        assessmentId,
                        request,
                        current,
                        cancellationToken);

                var updated =
                    await tenantService.GetAsync(
                        tenantDb,
                        assessmentId,
                        cancellationToken)
                    ?? throw new InvalidOperationException(
                        "Updated assessor assignments could not be reloaded.");

                return Results.Ok(
                    await ToResultAsync(
                        organizationId,
                        updated,
                        directory,
                        cancellationToken));
            });

    private static async Task<
        AssessmentConfigurationResult>
        ToResultAsync(
            Guid organizationId,
            AssessmentConfigurationTenantSnapshot
                snapshot,
            AssessmentParticipantDirectoryService
                directory,
            CancellationToken cancellationToken)
    {
        var userIds =
            snapshot.Assessors
                .Select(
                    x => x.UserId)
                .Concat(
                    snapshot.Resources
                        .Select(
                            x => x.UserId))
                .Distinct()
                .ToArray();

        var users =
            await directory.ResolveUsersAsync(
                userIds,
                cancellationToken);

        var organizationName =
            await directory
                .ResolveOrganizationNameAsync(
                    organizationId,
                    cancellationToken) ??
            "Organization";

        string? c3PaoName =
            null;

        if (
            snapshot.C3PaoOrganizationId
                .HasValue)
        {
            c3PaoName =
                await directory
                    .ResolveOrganizationNameAsync(
                        snapshot
                            .C3PaoOrganizationId
                            .Value,
                        cancellationToken) ??
                "Assigned C3PAO";
        }

        var assessors =
            snapshot.Assessors
                .Select(
                    assessor =>
                    {
                        users.TryGetValue(
                            assessor.UserId,
                            out var user);

                        return new AssessmentAssessorResult(
                            assessor.AssignmentId,
                            assessor.UserId,
                            user?.DisplayName ??
                                "Unknown user",
                            user?.Email,
                            assessor.IsLead,
                            assessor.AssignedAtUtc,
                            assessor.ConcurrencyToken);
                    })
                .ToArray();

        var resources =
            snapshot.Resources
                .Select(
                    resource =>
                    {
                        users.TryGetValue(
                            resource.UserId,
                            out var user);

                        return new AssessmentResourceAssignmentResult(
                            resource.AssignmentId,
                            resource
                                .ResourceRoleDefinitionId,
                            resource.RoleKey,
                            resource.RoleName,
                            resource.UserId,
                            user?.DisplayName ??
                                "Unknown user",
                            user?.Email,
                            resource.IsPrimary,
                            resource.EffectiveFromUtc,
                            resource.EffectiveToUtc,
                            resource.AssignmentReason,
                            resource.AssignedAtUtc,
                            resource.ConcurrencyToken);
                    })
                .ToArray();

        return new AssessmentConfigurationResult(
            snapshot.AssessmentId,
            organizationId,
            organizationName,
            snapshot.AssessmentName,
            snapshot.Description,
            snapshot.Framework,
            snapshot.Level,
            snapshot.Revision,
            snapshot.AssessmentType,
            snapshot.Status,
            snapshot.AssessmentDate,
            snapshot.TenantReviewDueDate,
            snapshot.ReadinessReviewDueDate,
            snapshot.ArtifactDueDate,
            snapshot.C3PaoOrganizationId,
            c3PaoName,
            assessors,
            resources,
            snapshot.VersionNumber,
            snapshot.ConcurrencyToken);
    }

    private static async Task<
        ActiveSecurityContext>
        RequireCurrentAsync(
            ICurrentSecurityContext
                securityContext,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (
            current is null ||
            current.TargetOrganizationId !=
                organizationId ||
            (
                current.AssessmentId
                    .HasValue &&
                current.AssessmentId.Value !=
                    assessmentId
            ))
        {
            throw new AssessmentParticipantDirectoryException(
                StatusCodes.Status403Forbidden,
                "assessment.configuration.context_mismatch",
                "The active security context does not match this Assessment.");
        }

        return current;
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (
            AssessmentConfigurationTenantException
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
                    exception.StatusCode);
        }
        catch (
            AssessmentParticipantDirectoryException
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
                    exception.StatusCode);
        }
    }
}