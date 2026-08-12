using Arty.Api.Authorization;
using Arty.Application.Security;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ArtifactsEndpoints
{
    public static void MapArtifactsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts");

        group.MapGet("", async (
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        {
            await using var tenantDb =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var assessmentExists = await tenantDb.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

            if (!assessmentExists)
            {
                return Results.NotFound(new
                {
                    error = "Assessment was not found."
                });
            }

            var artifacts = await tenantDb.Artifacts
                .AsNoTracking()
                .Where(x =>
                    x.AssessmentId == assessmentId &&
                    !x.IsDeleted)
                .OrderBy(x => x.Name)
                .ToListAsync(cancellationToken);

            return Results.Ok(artifacts);
        }).RequirePermission(ArtyPermissions.Artifact.View);

        group.MapGet("/{artifactId:guid}", async (
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        {
            await using var tenantDb =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var artifact = await tenantDb.Artifacts
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == artifactId &&
                        x.AssessmentId == assessmentId &&
                        !x.IsDeleted,
                    cancellationToken);

            return artifact is null
                ? Results.NotFound(new
                {
                    error = "Artifact was not found."
                })
                : Results.Ok(artifact);
        }).RequirePermission(ArtyPermissions.Artifact.View);

        group.MapPost("", async (
            Guid organizationId,
            Guid assessmentId,
            CreateArtifactRequest request,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new
                {
                    error = "Artifact name is required."
                });
            }

            await using var tenantDb =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var assessmentExists = await tenantDb.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

            if (!assessmentExists)
            {
                return Results.NotFound(new
                {
                    error = "Assessment was not found."
                });
            }

            var artifact = new Artifact
            {
                AssessmentId = assessmentId,
                Name = request.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description)
                    ? null
                    : request.Description.Trim(),
                Status = string.IsNullOrWhiteSpace(request.Status)
                    ? "Pending"
                    : request.Status.Trim(),
                IsDeleted = false,
                CreatedAtUtc = DateTime.UtcNow
            };

            tenantDb.Artifacts.Add(artifact);

            await tenantDb.SaveChangesAsync(cancellationToken);

            return Results.Created(
                $"/api/organizations/{organizationId}/assessments/{assessmentId}/artifacts/{artifact.Id}",
                artifact);
        }).RequirePermission(ArtyPermissions.Artifact.Upload);
    }
}

public record CreateArtifactRequest(
    string Name,
    string? Description,
    string? Status);
    
