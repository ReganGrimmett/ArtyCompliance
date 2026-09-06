using System.Text.Json;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ArtifactsEndpoints
{
    public static void MapArtifactsEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
            "",
            async (
                Guid organizationId,
                Guid assessmentId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var tenantDb =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var assessmentExists =
                    await tenantDb.Assessments
                        .AsNoTracking()
                        .AnyAsync(
                            assessment =>
                                assessment.Id ==
                                    assessmentId,
                            cancellationToken);

                if (!assessmentExists)
                {
                    return Results.NotFound(
                        new
                        {
                            error =
                                "Assessment was not found."
                        });
                }

                var artifacts =
                    await tenantDb.Artifacts
                        .AsNoTracking()
                        .ForAssessment(
                            tenantDb,
                            assessmentId)
                        .Where(
                            artifact =>
                                !artifact.IsDeleted &&
                                !artifact.IsArchived)
                        .OrderBy(
                            artifact =>
                                artifact.Name)
                        .ThenBy(
                            artifact =>
                                artifact.Id)
                        .ToListAsync(
                            cancellationToken);

                return Results.Ok(
                    artifacts);
            })
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapGet(
            "/{artifactId:guid}",
            async (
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

                var artifact =
                    await tenantDb.Artifacts
                        .AsNoTracking()
                        .ForAssessment(
                            tenantDb,
                            assessmentId)
                        .FirstOrDefaultAsync(
                            item =>
                                item.Id ==
                                    artifactId &&
                                !item.IsDeleted &&
                                !item.IsArchived,
                            cancellationToken);

                return artifact is null
                    ? Results.NotFound(
                        new
                        {
                            error =
                                "Artifact was not found."
                        })
                    : Results.Ok(
                        artifact);
            })
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPost(
            "",
            async (
                Guid organizationId,
                Guid assessmentId,
                CreateArtifactRequest request,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                CancellationToken cancellationToken) =>
            {
                if (
                    string.IsNullOrWhiteSpace(
                        request.Name)
                )
                {
                    return Results.BadRequest(
                        new
                        {
                            error =
                                "Artifact name is required."
                        });
                }

                var current =
                    await securityContext.GetCurrentAsync(
                        cancellationToken);

                if (current is null)
                {
                    return Results.Unauthorized();
                }

                if (
                    current.TargetOrganizationId !=
                        organizationId ||
                    (
                        current.AssessmentId.HasValue &&
                        current.AssessmentId.Value !=
                            assessmentId
                    )
                )
                {
                    return Results.NotFound();
                }

                if (
                    !DefinitionSchemaActorContextFactory
                        .TryCreate(
                            current,
                            organizationId,
                            out var actor) ||
                    !actor.UserId.HasValue ||
                    actor.UserId.Value ==
                        Guid.Empty ||
                    !actor.ActorOrganizationId
                        .HasValue ||
                    actor.ActorOrganizationId
                        .Value ==
                        Guid.Empty
                )
                {
                    return Results.NotFound();
                }

                await using var tenantDb =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var assessmentExists =
                    await tenantDb.Assessments
                        .AsNoTracking()
                        .AnyAsync(
                            assessment =>
                                assessment.Id ==
                                    assessmentId &&
                                !assessment.IsFinalized,
                            cancellationToken);

                if (!assessmentExists)
                {
                    return Results.NotFound(
                        new
                        {
                            error =
                                "Mutable Assessment was not found."
                        });
                }

                var now =
                    DateTime.UtcNow;

                /*
                 * Legacy AssessmentId remains populated here
                 * only until the B2 upload/quarantine pipeline
                 * is switched to canonical association scope.
                 */
                var artifact =
                    new Artifact
                    {
                        AssessmentId =
                            assessmentId,

                        OwnerOrganizationId =
                            organizationId,

                        OwnershipKind =
                            "Organization",

                        AccessClassification =
                            "Standard",

                        ArtifactType =
                            "Evidence",

                        SourceType =
                            "Upload",

                        CollectionMethod =
                            "Upload",

                        Name =
                            request.Name.Trim(),

                        Description =
                            string.IsNullOrWhiteSpace(
                                request.Description)
                                ? null
                                : request.Description
                                    .Trim(),

                        Status =
                            string.IsNullOrWhiteSpace(
                                request.Status)
                                ? "Pending"
                                : request.Status
                                    .Trim(),

                        IsArchived =
                            false,

                        IsDeleted =
                            false,

                        CreatedAtUtc =
                            now,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    };

                tenantDb.Artifacts.Add(
                    artifact);

                var association =
                    new AssessmentArtifactAssociation
                    {
                        AssessmentId =
                            assessmentId,

                        ArtifactId =
                            artifact.Id,

                        ArtifactVersionId =
                            null,

                        ArtifactOwnerOrganizationId =
                            organizationId,

                        ArtifactSourceDataInstanceId =
                            artifact.SourceDataInstanceId,

                        OwnershipKindSnapshot =
                            artifact.OwnershipKind,

                        ArtifactNameSnapshot =
                            artifact.Name,

                        RelationshipType =
                            "AssessmentEvidence",

                        IsActive =
                            true,

                        LinkReason =
                            "Created from Assessment Artifacts.",

                        LinkedByUserId =
                            actor.UserId.Value,

                        ActorOrganizationId =
                            actor.ActorOrganizationId,

                        AccessPath =
                            actor.AccessPath,

                        Designation =
                            actor.Designation,

                        AccessGrantId =
                            actor.AccessGrantId,

                        LinkedAtUtc =
                            now,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    };

                tenantDb
                    .AssessmentArtifactAssociations
                    .Add(
                        association);

                tenantDb.Set<
                        ArtifactEvidenceGovernanceAuditEvent>()
                    .Add(
                        new ArtifactEvidenceGovernanceAuditEvent
                        {
                            EventType =
                                "artifact.assessment.created",

                            AssessmentId =
                                assessmentId,

                            ArtifactId =
                                artifact.Id,

                            ArtifactVersionId =
                                null,

                            UserId =
                                actor.UserId.Value,

                            ActorOrganizationId =
                                actor
                                    .ActorOrganizationId
                                    .Value,

                            TargetOrganizationId =
                                organizationId,

                            AccessPath =
                                actor.AccessPath!,

                            Designation =
                                actor.Designation,

                            AccessGrantId =
                                actor.AccessGrantId,

                            DetailsJson =
                                JsonSerializer.Serialize(
                                    new
                                    {
                                        AssociationId =
                                            association.Id,

                                        OwnerOrganizationId =
                                            organizationId,

                                        OwnershipKind =
                                            artifact.OwnershipKind
                                    }),

                            OccurredAtUtc =
                                now
                        });

                await tenantDb.SaveChangesAsync(
                    cancellationToken);

                return Results.Created(
                    $"/api/organizations/{organizationId}/assessments/{assessmentId}/artifacts/{artifact.Id}",
                    artifact);
            })
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);
    }
}

public record CreateArtifactRequest(
    string Name,
    string? Description,
    string? Status);
