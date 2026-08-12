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
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions");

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
                .AnyAsync(
                    x =>
                        x.Id == artifactId &&
                        x.AssessmentId == assessmentId &&
                        !x.IsDeleted,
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
                    x.StorageObjectKey,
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

        group.MapPost("", async (
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            CreateArtifactVersionRequest request,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.FileName))
            {
                return Results.BadRequest(new
                {
                    error = "File name is required."
                });
            }

            if (string.IsNullOrWhiteSpace(request.StorageObjectKey))
            {
                return Results.BadRequest(new
                {
                    error = "Storage object key is required."
                });
            }

            if (string.IsNullOrWhiteSpace(request.Sha256Hash))
            {
                return Results.BadRequest(new
                {
                    error = "SHA-256 hash is required."
                });
            }

            if (request.FileSizeBytes < 0)
            {
                return Results.BadRequest(new
                {
                    error = "File size cannot be negative."
                });
            }

            await using var tenantDb =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var artifact = await tenantDb.Artifacts
                .FirstOrDefaultAsync(
                    x =>
                        x.Id == artifactId &&
                        x.AssessmentId == assessmentId &&
                        !x.IsDeleted,
                    cancellationToken);

            if (artifact is null)
            {
                return Results.NotFound(new
                {
                    error = "Artifact was not found."
                });
            }

            var latestVersionNumber = await tenantDb.ArtifactVersions
                .Where(x => x.ArtifactId == artifactId)
                .Select(x => (int?)x.VersionNumber)
                .MaxAsync(cancellationToken)
                ?? 0;

            var version = new ArtifactVersion
            {
                ArtifactId = artifactId,
                VersionNumber = latestVersionNumber + 1,
                FileName = request.FileName.Trim(),
                StorageObjectKey = request.StorageObjectKey.Trim(),
                ContentType = string.IsNullOrWhiteSpace(request.ContentType)
                    ? "application/octet-stream"
                    : request.ContentType.Trim(),
                FileSizeBytes = request.FileSizeBytes,
                Sha256Hash = request.Sha256Hash.Trim(),
                Notes = string.IsNullOrWhiteSpace(request.Notes)
                    ? null
                    : request.Notes.Trim(),
                CreatedBy = string.IsNullOrWhiteSpace(request.CreatedBy)
                    ? null
                    : request.CreatedBy.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            };

            tenantDb.ArtifactVersions.Add(version);

            artifact.CurrentVersionId = version.Id;
            artifact.UpdatedAtUtc = DateTime.UtcNow;

            await tenantDb.SaveChangesAsync(cancellationToken);

            return Results.Created(
                $"/api/organizations/{organizationId}/assessments/{assessmentId}/artifacts/{artifactId}/versions/{version.Id}",
                new
                {
                    version.Id,
                    version.ArtifactId,
                    version.VersionNumber,
                    version.FileName,
                    version.StorageObjectKey,
                    version.ContentType,
                    version.FileSizeBytes,
                    version.Sha256Hash,
                    version.Notes,
                    version.CreatedBy,
                    version.CreatedAtUtc
                });
        }).RequirePermission(ArtyPermissions.Artifact.Upload);
    }
}

public record CreateArtifactVersionRequest(
    string FileName,
    string StorageObjectKey,
    string? ContentType,
    long FileSizeBytes,
    string Sha256Hash,
    string? Notes,
    string? CreatedBy);
