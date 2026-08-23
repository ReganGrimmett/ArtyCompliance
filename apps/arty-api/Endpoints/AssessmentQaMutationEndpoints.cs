using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentQaMutationEndpoints
{
    public static void MapAssessmentQaMutationEndpoints(
        this WebApplication app)
    {
        app.MapPost(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/qa/start",
            async (
                Guid organizationId,
                Guid assessmentId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentQaTenantService(db);

                var result =
                    await service.StartReviewAsync(
                        assessmentId,
                        Guid.Empty,
                        cancellationToken);

                return Results.Ok(result);
            })
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);


        app.MapPost(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/qa/{reviewId:guid}/comments",
            async (
                Guid organizationId,
                Guid reviewId,
                AssessmentQaCommentRequest request,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentQaTenantService(db);

                await service.AddCommentAsync(
                    reviewId,
                    Guid.Empty,
                    request.Message,
                    cancellationToken);

                return Results.Ok();
            })
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);


        app.MapPost(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/qa/{reviewId:guid}/flags",
            async (
                Guid organizationId,
                Guid reviewId,
                AssessmentQaFlagRequest request,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentQaTenantService(db);

                await service.AddFlagAsync(
                    reviewId,
                    Guid.Empty,
                    request.Category,
                    request.Description,
                    cancellationToken);

                return Results.Ok();
            })
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);
    }
}

public sealed record AssessmentQaCommentRequest(
    string Message);

public sealed record AssessmentQaFlagRequest(
    string Category,
    string Description);
