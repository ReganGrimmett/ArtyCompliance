using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Authorization;
using Arty.Application.Security;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ArtifactVersionsEndpoints
{
    public static void MapArtifactVersionsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions")
            .EnforceTargetOrganizationBoundary();

        group.MapGet("", async (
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

            var artifactExists = await tenantDb.Artifacts
                .AsNoTracking()
                .ForAssessment(
                    tenantDb,
                    assessmentId)
                .AnyAsync(
                    x =>
                        x.Id == artifactId &&
                        !x.IsDeleted &&
                        !x.IsArchived,
                    cancellationToken);

            if (!artifactExists)
            {
                return Results.NotFound(new
                {
                    error = "Artifact was not found."
                });
            }

            var versions = await tenantDb.ArtifactVersions
                .AsNoTracking()
                .Where(x => x.ArtifactId == artifactId)
                .OrderByDescending(x => x.VersionNumber)
                .Select(x => new
                {
                    x.Id,
                    x.ArtifactId,
                    x.VersionNumber,
                    x.FileName,
                    x.ContentType,
                    x.FileSizeBytes,
                    x.Sha256Hash,
                    x.Notes,
                    x.CreatedBy,
                    x.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);

            return Results.Ok(versions);
        }).RequirePermission(ArtyPermissions.Artifact.View);
    }
}
