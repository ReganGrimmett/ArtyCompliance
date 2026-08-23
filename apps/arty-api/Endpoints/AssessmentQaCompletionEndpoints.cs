using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentQaCompletionEndpoints
{
    public static void MapAssessmentQaCompletionEndpoints(
        this WebApplication app)
    {
        app.MapPost(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/qa/{reviewId:guid}/complete",
            async (
                Guid organizationId,
                Guid reviewId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentQaTenantService(db);

                await service.CompleteReviewAsync(
                    reviewId,
                    Guid.Empty,
                    cancellationToken);

                return Results.Ok();
            })
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);


        app.MapPost(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/qa/{reviewId:guid}/return",
            async (
                Guid organizationId,
                Guid reviewId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentQaTenantService(db);

                await service.ReturnReviewAsync(
                    reviewId,
                    Guid.Empty,
                    cancellationToken);

                return Results.Ok();
            })
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);
    }
}
