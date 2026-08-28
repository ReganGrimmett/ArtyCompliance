using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Services;
using Arty.Api.Services.Assessments;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentPointOfContactEndpoints
{
    public static void
        MapAssessmentPointOfContactEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/points-of-contact")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                GetAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);

        group.MapGet(
                "/directory/users",
                ListOrganizationUsersAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);

        group.MapGet(
                "/directory/contacts",
                ListStoredContactsAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);

        group.MapPost(
                "/directory/contacts",
                CreateStoredContactAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);

        group.MapPut(
                "",
                ReplaceAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);
    }

    private static Task<IResult> GetAsync(
        Guid organizationId,
        Guid assessmentId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                _ =
                    await RequireCurrentAsync(
                        securityContext,
                        organizationId,
                        assessmentId,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentPointOfContactTenantService();

                var snapshot =
                    await service.GetAsync(
                        db,
                        organizationId,
                        assessmentId,
                        cancellationToken);

                return snapshot is null
                    ? Results.NotFound()
                    : Results.Ok(
                        ToResult(
                            snapshot));
            });

    private static Task<IResult>
        ListOrganizationUsersAsync(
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
                _ =
                    await RequireCurrentAsync(
                        securityContext,
                        organizationId,
                        assessmentId,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var tenantService =
                    new AssessmentPointOfContactTenantService();

                if (
                    !await tenantService
                        .AssessmentExistsAsync(
                            db,
                            assessmentId,
                            cancellationToken))
                {
                    return Results.NotFound();
                }

                var directory =
                    new AssessmentPointOfContactDirectoryService(
                        controlDb,
                        securityContext);

                return Results.Ok(
                    await directory
                        .ListOrganizationUsersAsync(
                            organizationId,
                            assessmentId,
                            search,
                            cancellationToken));
            });

    private static Task<IResult>
        ListStoredContactsAsync(
            Guid organizationId,
            Guid assessmentId,
            string? search,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        ExecuteAsync(
            async () =>
            {
                _ =
                    await RequireCurrentAsync(
                        securityContext,
                        organizationId,
                        assessmentId,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentPointOfContactTenantService();

                if (
                    !await service
                        .AssessmentExistsAsync(
                            db,
                            assessmentId,
                            cancellationToken))
                {
                    return Results.NotFound();
                }

                return Results.Ok(
                    await service
                        .ListStoredContactsAsync(
                            db,
                            organizationId,
                            search,
                            cancellationToken));
            });

    private static Task<IResult>
        CreateStoredContactAsync(
            Guid organizationId,
            Guid assessmentId,
            CreateOrganizationContactRequest request,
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

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentPointOfContactTenantService();

                if (
                    !await service
                        .AssessmentExistsAsync(
                            db,
                            assessmentId,
                            cancellationToken))
                {
                    return Results.NotFound();
                }

                var created =
                    await service
                        .CreateStoredContactAsync(
                            db,
                            organizationId,
                            request,
                            current,
                            cancellationToken);

                return Results.Ok(
                    created);
            });

    private static Task<IResult>
        ReplaceAsync(
            Guid organizationId,
            Guid assessmentId,
            ReplaceAssessmentPointsOfContactRequest request,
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

                var selections =
                    request.PointsOfContact ??
                    Array.Empty<
                        AssessmentPointOfContactSelection>();

                var userIds =
                    selections
                        .Where(
                            x =>
                                x.ArtyUserId
                                    .HasValue &&
                                x.ArtyUserId.Value !=
                                    Guid.Empty)
                        .Select(
                            x =>
                                x.ArtyUserId!
                                    .Value)
                        .Distinct()
                        .ToArray();

                var directory =
                    new AssessmentPointOfContactDirectoryService(
                        controlDb,
                        securityContext);

                var resolvedUsers =
                    await directory
                        .ResolveOrganizationUsersAsync(
                            organizationId,
                            assessmentId,
                            userIds,
                            cancellationToken);

                if (
                    resolvedUsers.Count !=
                        userIds.Length)
                {
                    return Results.BadRequest(
                        new
                        {
                            code =
                                "assessment.poc.user_invalid",

                            error =
                                "One or more selected Arty users are not active members of the Target Organization."
                        });
                }

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentPointOfContactTenantService();

                await service.ReplaceAsync(
                    db,
                    organizationId,
                    assessmentId,
                    request,
                    resolvedUsers,
                    current,
                    cancellationToken);

                var updated =
                    await service.GetAsync(
                        db,
                        organizationId,
                        assessmentId,
                        cancellationToken)
                    ?? throw new InvalidOperationException(
                        "Updated Points of Contact could not be reloaded.");

                return Results.Ok(
                    ToResult(
                        updated));
            });

    private static
        AssessmentPointOfContactWorkspaceResult
        ToResult(
            AssessmentPointOfContactTenantSnapshot
                snapshot) =>
        new(
            snapshot.AssessmentId,
            snapshot.PointsOfContact
                .Select(
                    contact =>
                        new AssessmentPointOfContactResult(
                            contact.AssignmentId,
                            contact.ArtyUserId.HasValue
                                ? "ArtyUser"
                                : "StoredContact",
                            contact.ArtyUserId,
                            contact.OrganizationContactId,
                            contact.DisplayName,
                            contact.Email,
                            contact.Phone,
                            contact.Title,
                            contact.IsPrimary,
                            contact.AssignedAtUtc,
                            contact.ConcurrencyToken))
                .ToArray(),
            snapshot.VersionNumber,
            snapshot.ConcurrencyToken);

    private static async Task<ActiveSecurityContext>
        RequireCurrentAsync(
            ICurrentSecurityContext securityContext,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (
            current is null ||
            current.TargetOrganizationId !=
                organizationId)
        {
            throw new UnauthorizedAccessException(
                "Access to the requested Target Organization is forbidden.");
        }

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw new UnauthorizedAccessException(
                "The active security context is scoped to a different Assessment.");
        }

        return current;
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (
            AssessmentPointOfContactTenantException
                exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            AssessmentPointOfContactDirectoryException
                exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            UnauthorizedAccessException
                exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status403Forbidden);
        }
    }
}