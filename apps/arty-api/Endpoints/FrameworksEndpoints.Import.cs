using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Services;
using Arty.Application.Frameworks;
using Arty.Application.Security;
using Arty.Contracts.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static partial class FrameworksEndpoints
{
    private static void MapFrameworkImportEndpoints(
        RouteGroupBuilder group)
    {
        group.MapPost(
                "/import",
                ImportFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);
    }

    private static async Task<IResult>
        ImportFrameworkAsync(
            Guid organizationId,
            ImportFrameworkRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        var metadataError =
            ValidateFrameworkMetadata(
                request.Code,
                request.Name);

        if (metadataError is not null)
        {
            return BadRequest(
                metadataError);
        }

        if (string.IsNullOrWhiteSpace(
                request.VersionLabel) ||
            request.VersionLabel.Trim().Length > 100 ||
            string.IsNullOrWhiteSpace(
                request.Revision) ||
            request.Revision.Trim().Length > 100)
        {
            return BadRequest(
                "Version label and revision are required and cannot exceed 100 characters.");
        }

        var nodes =
            request.Nodes ??
            Array.Empty<
                FrameworkNodeInput>();

        if (nodes.Count == 0)
        {
            return BadRequest(
                "An imported framework must contain at least one hierarchy node.");
        }

        if (nodes.Count > 10000)
        {
            return BadRequest(
                "An imported framework cannot contain more than 10,000 hierarchy nodes.");
        }

        var scoring =
            request.ScoringProfile ??
            new FrameworkScoringProfileInput(
                "No scoring",
                "None",
                null,
                0m,
                false,
                null,
                null,
                Array.Empty<
                    FrameworkScoringRuleInput>());

        var versionLabel =
            request.VersionLabel.Trim();

        var revision =
            request.Revision.Trim();

        var validation =
            ValidateDefinitionRequest(
                new ReplaceFrameworkVersionRequest(
                    Guid.Empty,
                    versionLabel,
                    revision,
                    Normalize(
                        request.Level),
                    Normalize(
                        request.Profile),
                    Normalize(
                        request.TerminologyJson),
                    nodes,
                    scoring));

        if (!validation.IsValid)
        {
            return Results.BadRequest(
                validation);
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var normalizedCode =
            request.Code.Trim();

        var duplicate =
            await tenantDb.Frameworks
                .AnyAsync(
                    framework =>
                        framework.Code ==
                        normalizedCode,
                    cancellationToken);

        if (duplicate)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "A framework with this code already exists."
                });
        }

        var now =
            DateTime.UtcNow;

        var ownerOrganizationId =
            current.ActorOrganizationId ??
            current.TargetOrganizationId;

        var framework =
            new FrameworkDefinition
            {
                Code =
                    normalizedCode,

                Name =
                    request.Name.Trim(),

                Description =
                    Normalize(
                        request.Description),

                Layer =
                    FrameworkLayers
                        .OrganizationConfiguration,

                OriginOrganizationId =
                    ownerOrganizationId,

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var version =
            new FrameworkVersion
            {
                FrameworkId =
                    framework.Id,

                VersionLabel =
                    versionLabel,

                Revision =
                    revision,

                Level =
                    Normalize(
                        request.Level),

                Profile =
                    Normalize(
                        request.Profile),

                Status =
                    FrameworkVersionStatuses.Draft,

                TerminologyJson =
                    Normalize(
                        request.TerminologyJson),

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        BuildVersionContent(
            version,
            nodes,
            scoring);

        framework.Versions.Add(
            version);

        tenantDb.Frameworks.Add(
            framework);

        AddAudit(
            tenantDb,
            framework.Id,
            version.Id,
            "framework.imported",
            current,
            new
            {
                framework.Code,
                framework.Name,
                framework.Layer,
                VersionLabel =
                    version.VersionLabel,
                version.Revision,
                NodeCount =
                    nodes.Count,
                ScoringMethod =
                    scoring.Method
            },
            now);

        /*
         * Framework definition, draft version, hierarchy,
         * scoring configuration, and audit event are persisted
         * by one SaveChanges operation. Relational EF providers
         * execute this graph write transactionally.
         */
        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Created(
            $"/api/organizations/{organizationId}/frameworks/{framework.Id}",
            ToDetail(
                framework));
    }
}