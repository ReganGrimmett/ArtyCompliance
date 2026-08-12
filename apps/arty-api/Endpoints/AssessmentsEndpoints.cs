using Arty.Api.Authorization;
using Arty.Application.Security;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class AssessmentsEndpoints
{
    public static void MapAssessmentsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(
            "/api/organizations/{organizationId:guid}/assessments");

        group.MapGet("", async (
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        {
            await using var tenantDb =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var assessments = await tenantDb.Assessments
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAtUtc)
                .ToListAsync(cancellationToken);

            return Results.Ok(assessments);
        }).RequirePermission(ArtyPermissions.Assessment.View);

        group.MapGet("/{assessmentId:guid}", async (
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        {
            await using var tenantDb =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var assessment = await tenantDb.Assessments
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

            return assessment is null
                ? Results.NotFound()
                : Results.Ok(assessment);
        }).RequirePermission(ArtyPermissions.Assessment.View);

        group.MapPost("", async (
            Guid organizationId,
            CreateAssessmentRequest request,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new
                {
                    error = "Assessment name is required."
                });
            }

            if (string.IsNullOrWhiteSpace(request.Framework))
            {
                return Results.BadRequest(new
                {
                    error = "Framework is required."
                });
            }

            if (string.IsNullOrWhiteSpace(request.Level))
            {
                return Results.BadRequest(new
                {
                    error = "Assessment level is required."
                });
            }

            if (string.IsNullOrWhiteSpace(request.Revision))
            {
                return Results.BadRequest(new
                {
                    error = "Assessment revision is required."
                });
            }

            if (string.IsNullOrWhiteSpace(request.AssessmentType))
            {
                return Results.BadRequest(new
                {
                    error = "Assessment type is required."
                });
            }

            await using var tenantDb =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var assessment = new Assessment
            {
                Name = request.Name.Trim(),
                Framework = request.Framework.Trim(),
                Level = request.Level.Trim(),
                Revision = request.Revision.Trim(),
                AssessmentType = request.AssessmentType.Trim(),

                Status = string.IsNullOrWhiteSpace(request.Status)
                    ? "In Progress"
                    : request.Status.Trim(),

                AssessmentDate = request.AssessmentDate
            };

            tenantDb.Assessments.Add(assessment);

            await tenantDb.SaveChangesAsync(cancellationToken);

            return Results.Created(
                $"/api/organizations/{organizationId}/assessments/{assessment.Id}",
                assessment);
        }).RequirePermission(ArtyPermissions.Assessment.Create);
    }
}

public record CreateAssessmentRequest(
    string Name,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string? Status,
    DateTime? AssessmentDate);
