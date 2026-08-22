using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Assurance;
using Arty.Api.Services;
using Arty.Api.Services.Security;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentAssuranceEndpoints
{
    public static void MapAssessmentAssuranceEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/assurance");

        var listReviews =
            group.MapGet(
                "/reviews",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.ListReviewsAsync(
                                db,
                                organizationId,
                                assessmentId,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            listReviews,
            ArtyPermissions.Assurance.View);

        var createReview =
            group.MapPost(
                "/reviews",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    CreateAssessmentAssuranceReviewRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.CreateReviewAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            createReview,
            ArtyPermissions.Assurance.Manage);

        var getReview =
            group.MapGet(
                "/reviews/{reviewId:guid}",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid reviewId,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.GetReviewAsync(
                                db,
                                organizationId,
                                assessmentId,
                                reviewId,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            getReview,
            ArtyPermissions.Assurance.View);

        var transitionReview =
            group.MapPost(
                "/reviews/{reviewId:guid}/transition",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid reviewId,
                    TransitionAssessmentAssuranceReviewRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.TransitionReviewAsync(
                                db,
                                organizationId,
                                assessmentId,
                                reviewId,
                                request,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            transitionReview,
            ArtyPermissions.Assurance.Review);

        var listObservations =
            group.MapGet(
                "/reviews/{reviewId:guid}/observations",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid reviewId,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.ListObservationsAsync(
                                db,
                                organizationId,
                                assessmentId,
                                reviewId,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            listObservations,
            ArtyPermissions.Assurance.View);

        var createObservation =
            group.MapPost(
                "/reviews/{reviewId:guid}/observations",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid reviewId,
                    CreateAssessmentAssuranceObservationRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.CreateObservationAsync(
                                db,
                                organizationId,
                                assessmentId,
                                reviewId,
                                request,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            createObservation,
            ArtyPermissions.Assurance.Review);

        var transitionObservation =
            group.MapPost(
                "/reviews/{reviewId:guid}/observations/{observationId:guid}/transition",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid reviewId,
                    Guid observationId,
                    TransitionAssessmentAssuranceObservationRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.TransitionObservationAsync(
                                db,
                                organizationId,
                                assessmentId,
                                reviewId,
                                observationId,
                                request,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            transitionObservation,
            ArtyPermissions.Assurance.Review);

        var listComments =
            group.MapGet(
                "/reviews/{reviewId:guid}/comments",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid reviewId,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.ListCommentsAsync(
                                db,
                                organizationId,
                                assessmentId,
                                reviewId,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            listComments,
            ArtyPermissions.Assurance.View);

        var addComment =
            group.MapPost(
                "/reviews/{reviewId:guid}/comments",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid reviewId,
                    CreateAssessmentAssuranceCommentRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.AddCommentAsync(
                                db,
                                organizationId,
                                assessmentId,
                                reviewId,
                                request,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            addComment,
            ArtyPermissions.Assurance.Comment);

        var history =
            group.MapGet(
                "/reviews/{reviewId:guid}/history",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid reviewId,
                    TenantDbContextResolver resolver,
                    AssessmentAssuranceTenantService service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        () =>
                            service.ListHistoryAsync(
                                db,
                                organizationId,
                                assessmentId,
                                reviewId,
                                cancellationToken));
                });

        RequireAssessmentAnd(
            history,
            ArtyPermissions.Assurance.View);

        var listGrants =
            group.MapGet(
                "/grants",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    AssessmentExternalGrantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteGrantAsync(
                        () =>
                            service.ListAsync(
                                organizationId,
                                assessmentId,
                                cancellationToken)));

        RequireAssessmentAnd(
            listGrants,
            ArtyPermissions.Assurance.ManageGrants);

        var createGrant =
            group.MapPost(
                "/grants",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    CreateAssessmentExternalGrantRequest request,
                    AssessmentExternalGrantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteGrantAsync(
                        () =>
                            service.CreateAsync(
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken)));

        RequireAssessmentAnd(
            createGrant,
            ArtyPermissions.Assurance.ManageGrants);

        var revokeGrant =
            group.MapPost(
                "/grants/{grantId:guid}/revoke",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid grantId,
                    AssessmentExternalGrantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteGrantAsync(
                        () =>
                            service.RevokeAsync(
                                organizationId,
                                assessmentId,
                                grantId,
                                cancellationToken)));

        RequireAssessmentAnd(
            revokeGrant,
            ArtyPermissions.Assurance.ManageGrants);
    }

    private static void RequireAssessmentAnd(
        RouteHandlerBuilder builder,
        string assurancePermission)
    {
        builder
            .RequirePermission(
                ArtyPermissions.Assessment.View)
            .RequirePermission(
                assurancePermission);
    }

    private static async Task<IResult>
        ExecuteAsync<T>(
            Func<Task<T>> action)
    {
        try
        {
            return Results.Ok(
                await action());
        }
        catch (
            AssessmentAssuranceTenantException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    "Assessment Assurance request failed.",
                detail:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
    }

    private static async Task<IResult>
        ExecuteGrantAsync<T>(
            Func<Task<T>> action)
    {
        try
        {
            return Results.Ok(
                await action());
        }
        catch (
            AssessmentExternalGrantException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    "Assessment external-grant request failed.",
                detail:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
    }
}