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
    private static readonly Regex FrameworkCodePattern =
        new(
            "^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private static readonly Regex NodeKeyPattern =
        new(
            "^[A-Za-z0-9][A-Za-z0-9._:-]{0,149}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static void MapFrameworksEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/frameworks")
            /*
             * STEP238HB_FRAMEWORK_TARGET_ORGANIZATION_BOUNDARY
             */
            .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                GetFrameworksAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
                "/{frameworkId:guid}",
                GetFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
                "/{frameworkId:guid}/audit",
                GetFrameworkAuditAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
                "/{frameworkId:guid}/versions/{versionId:guid}",
                GetFrameworkVersionAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        /*
         * STEP238HB_CANONICAL_DRILLDOWN_REGISTRATION
         */
        MapFrameworkDrilldownEndpoints(
            group);

        MapFrameworkImportEndpoints(
            group);
        group.MapPost(
                "",
                CreateFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPut(
                "/{frameworkId:guid}",
                UpdateFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPost(
                "/{frameworkId:guid}/archive",
                ArchiveFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);
        group.MapPost(
                "/{frameworkId:guid}/unarchive",
                UnarchiveFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        // STEP238JA_DELETION_ELIGIBILITY_ROUTE
        group.MapGet(
                "/{frameworkId:guid}/deletion-eligibility",
                GetFrameworkDeletionEligibilityAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapDelete(
                "/{frameworkId:guid}",
                DeleteUnusedFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPost(
                "/{frameworkId:guid}/versions",
                CreateFrameworkVersionAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPut(
                "/{frameworkId:guid}/versions/{versionId:guid}",
                ReplaceFrameworkVersionAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPost(
                "/{frameworkId:guid}/versions/{versionId:guid}/validate",
                ValidateFrameworkVersionAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPost(
                "/{frameworkId:guid}/versions/{versionId:guid}/score-preview",
                PreviewScoreAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPost(
                "/{frameworkId:guid}/versions/{versionId:guid}/publish",
                PublishFrameworkVersionAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Publish);

        group.MapPost(
                "/{frameworkId:guid}/versions/{versionId:guid}/archive",
                ArchiveFrameworkVersionAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Publish);
    }

    private static async Task<IResult>
        GetFrameworksAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var frameworks =
            await tenantDb.Frameworks
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(
                    x =>
                        new FrameworkSummaryResponse(
                            x.Id,
                            x.Code,
                            x.Name,
                            x.Layer,
                            x.OriginOrganizationId,
                            x.CurrentPublishedVersionId,
                            x.IsArchived,
                            x.ConcurrencyToken,
                            x.CreatedAtUtc,
                            x.UpdatedAtUtc))
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(frameworks);
    }

    private static async Task<IResult>
        GetFrameworkAsync(
            Guid organizationId,
            Guid frameworkId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var framework =
            await tenantDb.Frameworks
                .AsNoTracking()
                .Include(x => x.Versions)
                .SingleOrDefaultAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        return framework is null
            ? Results.NotFound()
            : Results.Ok(
                ToDetail(framework));
    }

    private static async Task<IResult>
        GetFrameworkAuditAsync(
            Guid organizationId,
            Guid frameworkId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var exists =
            await tenantDb.Frameworks
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        if (!exists)
        {
            return Results.NotFound();
        }

        var events =
            await tenantDb.FrameworkAuditEvents
                .AsNoTracking()
                .Where(
                    x =>
                        x.FrameworkId ==
                        frameworkId)
                .OrderByDescending(
                    x => x.OccurredAtUtc)
                .Select(
                    x =>
                        new FrameworkAuditEventResponse(
                            x.Id,
                            x.FrameworkId,
                            x.FrameworkVersionId,
                            x.EventType,
                            x.UserId,
                            x.TargetOrganizationId,
                            x.ActorOrganizationId,
                            x.AccessPath,
                            x.Designation,
                            x.AccessGrantId,
                            x.DetailsJson,
                            x.OccurredAtUtc))
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(events);
    }

    private static async Task<IResult>
        GetFrameworkVersionAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var version =
            await LoadVersionAsync(
                tenantDb,
                frameworkId,
                versionId,
                tracking: false,
                cancellationToken);

        return version is null
            ? Results.NotFound()
            : Results.Ok(
                ToVersionDetail(version));
    }

    private static async Task<IResult>
        CreateFrameworkAsync(
            Guid organizationId,
            CreateFrameworkRequest request,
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

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var error =
            ValidateFrameworkMetadata(
                request.Code,
                request.Name);

        if (error is not null)
        {
            return BadRequest(error);
        }

        var normalizedCode =
            request.Code.Trim();

        var exists =
            await tenantDb.Frameworks
                .AnyAsync(
                    x =>
                        x.Code ==
                        normalizedCode,
                    cancellationToken);

        if (exists)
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
                    current.ActorOrganizationId ??
                    current.TargetOrganizationId,

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        tenantDb.Frameworks.Add(
            framework);

        AddAudit(
            tenantDb,
            framework.Id,
            null,
            "framework.created",
            current,
            new
            {
                framework.Code,
                framework.Name,
                framework.Layer
            },
            now);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Created(
            $"/api/organizations/{organizationId}/frameworks/{framework.Id}",
            ToDetail(framework));
    }

    private static async Task<IResult>
        UpdateFrameworkAsync(
            Guid organizationId,
            Guid frameworkId,
            UpdateFrameworkRequest request,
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

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        if (string.IsNullOrWhiteSpace(
                request.Name) ||
            request.Name.Trim().Length > 250)
        {
            return BadRequest(
                "Framework name is required and cannot exceed 250 characters.");
        }

        var framework =
            await tenantDb.Frameworks
                .Include(x => x.Versions)
                .SingleOrDefaultAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        if (framework is null)
        {
            return Results.NotFound();
        }

        if (IsAuthoritative(framework))
        {
            return AuthoritativeFrameworkConflict();
        }

        if (framework.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return FrameworkConcurrencyConflict(
                framework);
        }

        var now =
            DateTime.UtcNow;

        framework.Name =
            request.Name.Trim();

        framework.Description =
            Normalize(
                request.Description);

        framework.UpdatedByUserId =
            current.UserId;

        framework.UpdatedAtUtc =
            now;

        framework.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            tenantDb,
            framework.Id,
            null,
            "framework.updated",
            current,
            new
            {
                framework.Name
            },
            now);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Ok(
            ToDetail(framework));
    }

    private static async Task<IResult>
        DeleteUnusedFrameworkAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid expectedConcurrencyToken,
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

        if (current.TargetOrganizationId !=
            organizationId)
        {
            return Results.NotFound();
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var framework =
            await tenantDb.Frameworks
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        if (framework is null)
        {
            return Results.NotFound();
        }

        var versions =
            await tenantDb.FrameworkVersions
                .AsNoTracking()
                .Where(
                    x =>
                        x.FrameworkId ==
                        frameworkId)
                .ToArrayAsync(
                    cancellationToken);

        var ownerOrganizationId =
            current.ActorOrganizationId ??
            current.TargetOrganizationId;

        var policyError =
            FrameworkDeletionPolicy.Validate(
                framework,
                versions,
                ownerOrganizationId,
                expectedConcurrencyToken);

        if (policyError is not null)
        {
            return Results.Conflict(
                new
                {
                    error = policyError
                });
        }

        var versionIds =
            versions
                .Select(x => x.Id)
                .ToArray();

        // STEP238JA_CANONICAL_REFERENCE_GUARD
        var references =
            await FrameworkDeletionReferenceInspector
                .InspectAsync(
                    tenantDb,
                    frameworkId,
                    versionIds,
                    cancellationToken);

        if (references.TotalReferenceCount != 0)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "This framework is referenced by " +
                        "assessment, evidence, document, " +
                        "or historical records and cannot " +
                        "be permanently deleted. Archive " +
                        "it instead."
                });
        }

        var versionRows =
            await tenantDb.FrameworkVersions
                .Where(
                    x =>
                        x.FrameworkId ==
                        frameworkId)
                .ToArrayAsync(
                    cancellationToken);

        var nodeRows =
            await tenantDb.FrameworkNodes
                .Where(
                    x =>
                        versionIds.Contains(
                            x.FrameworkVersionId))
                .ToArrayAsync(
                    cancellationToken);

        var profileRows =
            await tenantDb.FrameworkScoringProfiles
                .Where(
                    x =>
                        versionIds.Contains(
                            x.FrameworkVersionId))
                .ToArrayAsync(
                    cancellationToken);

        var profileIds =
            profileRows
                .Select(x => x.Id)
                .ToArray();

        var ruleRows =
            await tenantDb.FrameworkScoringRules
                .Where(
                    x =>
                        profileIds.Contains(
                            x.FrameworkScoringProfileId))
                .ToArrayAsync(
                    cancellationToken);

        var frameworkRow =
            await tenantDb.Frameworks
                .SingleAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        await using var transaction =
            await tenantDb.Database
                .BeginTransactionAsync(
                    cancellationToken);

        try
        {
            foreach (var node in nodeRows)
            {
                node.ParentNodeId = null;
            }

            if (nodeRows.Length > 0)
            {
                await tenantDb.SaveChangesAsync(
                    cancellationToken);
            }

            tenantDb.FrameworkScoringRules
                .RemoveRange(ruleRows);

            tenantDb.FrameworkNodes
                .RemoveRange(nodeRows);

            tenantDb.FrameworkScoringProfiles
                .RemoveRange(profileRows);

            tenantDb.FrameworkVersions
                .RemoveRange(versionRows);

            tenantDb.Frameworks
                .Remove(frameworkRow);

            AddAudit(
                tenantDb,
                framework.Id,
                null,
                "framework.deleted_unused",
                current,
                new
                {
                    framework.Code,
                    framework.Name,
                    VersionCount =
                        versions.Length
                },
                now);

            await tenantDb.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(
                cancellationToken);

            return Results.Conflict(
                new
                {
                    error =
                        "This framework has dependent " +
                        "records and cannot be permanently " +
                        "deleted. Archive it instead."
                });
        }

        return Results.NoContent();
    }
    private static async Task<IResult>
        ArchiveFrameworkAsync(
            Guid organizationId,
            Guid frameworkId,
            ArchiveFrameworkRequest request,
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

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var framework =
            await tenantDb.Frameworks
                .Include(x => x.Versions)
                .SingleOrDefaultAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        if (framework is null)
        {
            return Results.NotFound();
        }

        if (IsAuthoritative(framework))
        {
            return AuthoritativeFrameworkConflict();
        }

        var activeAuthoringOrganizationId =
            current.ActorOrganizationId ??
            current.TargetOrganizationId;

        if (
            !string.Equals(
                framework.Layer,
                FrameworkLayers.OrganizationConfiguration,
                StringComparison.Ordinal) ||
            framework.OriginOrganizationId !=
                activeAuthoringOrganizationId)
        {
            return Results.Forbid();
        }

        if (
            framework.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return FrameworkConcurrencyConflict(
                framework);
        }

        if (framework.IsArchived)
        {
            return Results.Ok(
                ToDetail(framework));
        }

        var now =
            DateTime.UtcNow;

        framework.IsArchived =
            true;

        framework.UpdatedByUserId =
            current.UserId;

        framework.UpdatedAtUtc =
            now;

        framework.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            tenantDb,
            framework.Id,
            null,
            "framework.archived",
            current,
            new
            {
                framework.Code,
                framework.Name,
                framework.OriginOrganizationId
            },
            now);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Ok(
            ToDetail(framework));
    }

    private static async Task<IResult>
        UnarchiveFrameworkAsync(
            Guid organizationId,
            Guid frameworkId,
            UnarchiveFrameworkRequest request,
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

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var framework =
            await tenantDb.Frameworks
                .Include(x => x.Versions)
                .SingleOrDefaultAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        if (framework is null)
        {
            return Results.NotFound();
        }

        if (IsAuthoritative(framework))
        {
            return AuthoritativeFrameworkConflict();
        }

        var activeAuthoringOrganizationId =
            current.ActorOrganizationId ??
            current.TargetOrganizationId;

        if (
            !string.Equals(
                framework.Layer,
                FrameworkLayers.OrganizationConfiguration,
                StringComparison.Ordinal) ||
            framework.OriginOrganizationId !=
                activeAuthoringOrganizationId)
        {
            return Results.Forbid();
        }

        if (
            framework.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return FrameworkConcurrencyConflict(
                framework);
        }

        if (!framework.IsArchived)
        {
            return Results.Ok(
                ToDetail(framework));
        }

        var now =
            DateTime.UtcNow;

        framework.IsArchived =
            false;

        framework.UpdatedByUserId =
            current.UserId;

        framework.UpdatedAtUtc =
            now;

        framework.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            tenantDb,
            framework.Id,
            null,
            "framework.unarchived",
            current,
            new
            {
                framework.Code,
                framework.Name,
                framework.OriginOrganizationId
            },
            now);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Ok(
            ToDetail(framework));
    }
    private static async Task<IResult>
        CreateFrameworkVersionAsync(
            Guid organizationId,
            Guid frameworkId,
            CreateFrameworkVersionRequest request,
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

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        if (string.IsNullOrWhiteSpace(
                request.VersionLabel) ||
            request.VersionLabel.Trim().Length > 100 ||
            string.IsNullOrWhiteSpace(
                request.Revision) ||
            request.Revision.Trim().Length > 100)
        {
            return BadRequest(
                "Version label and revision are required.");
        }

        var framework =
            await tenantDb.Frameworks
                .SingleOrDefaultAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        if (framework is null ||
            framework.IsArchived)
        {
            return Results.NotFound();
        }

        if (IsAuthoritative(framework))
        {
            return AuthoritativeFrameworkConflict();
        }

        var versionLabel =
            request.VersionLabel.Trim();

        var duplicate =
            await tenantDb.FrameworkVersions
                .AnyAsync(
                    x =>
                        x.FrameworkId ==
                            frameworkId &&
                        x.VersionLabel ==
                            versionLabel,
                    cancellationToken);

        if (duplicate)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "This framework version label already exists."
                });
        }

        FrameworkVersion? source =
            null;

        if (request.SourceVersionId.HasValue)
        {
            source =
                await LoadVersionAsync(
                    tenantDb,
                    frameworkId,
                    request.SourceVersionId.Value,
                    tracking: false,
                    cancellationToken);

            if (source is null)
            {
                return Results.NotFound(
                    new
                    {
                        error =
                            "The source framework version was not found."
                    });
            }
        }

        var now =
            DateTime.UtcNow;

        var version =
            new FrameworkVersion
            {
                FrameworkId =
                    frameworkId,

                VersionLabel =
                    versionLabel,

                Revision =
                    request.Revision.Trim(),

                Level =
                    Normalize(request.Level),

                Profile =
                    Normalize(request.Profile),

                Status =
                    FrameworkVersionStatuses.Draft,

                TerminologyJson =
                    source?.TerminologyJson,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now
            };

        if (source is null)
        {
            version.ScoringProfile =
                new FrameworkScoringProfile
                {
                    FrameworkVersionId =
                        version.Id,

                    Name =
                        "No scoring",

                    Method =
                        FrameworkScoringMethods.None,

                    InitialScore =
                        0m,

                    AllowNegativeScores =
                        false
                };
        }
        else
        {
            CloneVersionContent(
                source,
                version);
        }

        tenantDb.FrameworkVersions.Add(
            version);

        AddAudit(
            tenantDb,
            frameworkId,
            version.Id,
            "framework.version.created",
            current,
            new
            {
                version.VersionLabel,
                request.SourceVersionId
            },
            now);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Created(
            $"/api/organizations/{organizationId}/frameworks/{frameworkId}/versions/{version.Id}",
            ToVersionDetail(version));
    }

    private static async Task<IResult>
        ReplaceFrameworkVersionAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            ReplaceFrameworkVersionRequest request,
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

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var version =
            await LoadVersionAsync(
                tenantDb,
                frameworkId,
                versionId,
                tracking: true,
                cancellationToken);

        if (version is null)
        {
            return Results.NotFound();
        }

        if (await IsAuthoritativeFrameworkAsync(
                tenantDb,
                frameworkId,
                cancellationToken))
        {
            return AuthoritativeFrameworkConflict();
        }

        if (!FrameworkRules.IsDraft(
                version.Status))
        {
            return Results.Conflict(
                new
                {
                    error =
                        "Published and archived framework versions are immutable. Create a new draft version."
                });
        }

        if (version.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return VersionConcurrencyConflict(
                version);
        }

        var validation =
            ValidateDefinitionRequest(
                request);

        if (!validation.IsValid)
        {
            return Results.BadRequest(
                validation);
        }

        var duplicateLabel =
            await tenantDb.FrameworkVersions
                .AnyAsync(
                    x =>
                        x.FrameworkId ==
                            frameworkId &&
                        x.Id != versionId &&
                        x.VersionLabel ==
                            request.VersionLabel.Trim(),
                    cancellationToken);

        if (duplicateLabel)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "This framework version label already exists."
                });
        }

        version.VersionLabel =
            request.VersionLabel.Trim();

        version.Revision =
            request.Revision.Trim();

        version.Level =
            Normalize(request.Level);

        version.Profile =
            Normalize(request.Profile);

        version.TerminologyJson =
            Normalize(
                request.TerminologyJson);

        var now =
            DateTime.UtcNow;

        version.UpdatedAtUtc =
            now;

        version.UpdatedByUserId =
            current.UserId;

        version.ConcurrencyToken =
            Guid.NewGuid();

        if (version.ScoringProfile is not null)
        {
            tenantDb.FrameworkScoringRules
                .RemoveRange(
                    version.ScoringProfile.Rules);

            tenantDb.FrameworkScoringProfiles
                .Remove(
                    version.ScoringProfile);
        }

        tenantDb.FrameworkNodes
            .RemoveRange(
                version.Nodes);

        version.Nodes.Clear();

        BuildVersionContent(
            version,
            request.Nodes,
            request.ScoringProfile);

        AddAudit(
            tenantDb,
            frameworkId,
            versionId,
            "framework.version.updated",
            current,
            new
            {
                NodeCount =
                    version.Nodes.Count,

                ScoringMethod =
                    version.ScoringProfile?
                        .Method
            },
            now);

        try
        {
            await tenantDb.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The framework version was modified by another operation. Reload it before retrying."
                });
        }

        return Results.Ok(
            ToVersionDetail(version));
    }

    private static async Task<IResult>
        ValidateFrameworkVersionAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var version =
            await LoadVersionAsync(
                tenantDb,
                frameworkId,
                versionId,
                tracking: false,
                cancellationToken);

        if (version is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(
            ValidatePersistedVersion(
                version));
    }

    private static async Task<IResult>
        PreviewScoreAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            FrameworkScorePreviewRequest request,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var version =
            await LoadVersionAsync(
                tenantDb,
                frameworkId,
                versionId,
                tracking: false,
                cancellationToken);

        if (version is null)
        {
            return Results.NotFound();
        }

        var validation =
            ValidatePersistedVersion(
                version);

        if (!validation.IsValid)
        {
            return Results.Conflict(
                validation);
        }

        var nodeByKey =
            version.Nodes.ToDictionary(
                x => x.Key,
                StringComparer.OrdinalIgnoreCase);

        var determinations =
            new List<
                FrameworkDeterminationValue>();

        foreach (
            var input
            in request.Determinations)
        {
            if (!nodeByKey.TryGetValue(
                    input.NodeKey,
                    out var node))
            {
                return BadRequest(
                    $"Unknown framework node key '{input.NodeKey}'.");
            }

            if (!FrameworkRules
                    .IsKnownDetermination(
                        input.EvaluationState))
            {
                return BadRequest(
                    $"Invalid determination for node '{input.NodeKey}'.");
            }

            determinations.Add(
                new FrameworkDeterminationValue(
                    node.Id,
                    input.EvaluationState));
        }

        var result =
            CalculateScore(
                version,
                determinations);

        return Results.Ok(
            new FrameworkScorePreviewResponse(
                result.Score,
                result.MaximumScore,
                result.IsComplete,
                result.RequiredCount,
                result.ResolvedRequiredCount));
    }

    private static async Task<IResult>
        PublishFrameworkVersionAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            PublishFrameworkVersionRequest request,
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

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var version =
            await LoadVersionAsync(
                tenantDb,
                frameworkId,
                versionId,
                tracking: true,
                cancellationToken);

        if (version is null)
        {
            return Results.NotFound();
        }

        if (await IsAuthoritativeFrameworkAsync(
                tenantDb,
                frameworkId,
                cancellationToken))
        {
            return AuthoritativeFrameworkConflict();
        }

        if (!FrameworkRules.IsDraft(
                version.Status))
        {
            return Results.Conflict(
                new
                {
                    error =
                        "Only a draft framework version can be published."
                });
        }

        if (version.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return VersionConcurrencyConflict(
                version);
        }

        var validation =
            ValidatePersistedVersion(
                version);

        if (!validation.IsValid)
        {
            return Results.Conflict(
                validation);
        }

        var framework =
            await tenantDb.Frameworks
                .SingleAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        if (framework.IsArchived)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "An archived framework cannot publish new versions."
                });
        }

        var now =
            DateTime.UtcNow;

        version.Status =
            FrameworkVersionStatuses.Published;

        version.PublishedAtUtc =
            now;

        version.PublishedByUserId =
            current.UserId;

        version.UpdatedAtUtc =
            now;

        version.UpdatedByUserId =
            current.UserId;

        version.ConcurrencyToken =
            Guid.NewGuid();

        framework.CurrentPublishedVersionId =
            version.Id;

        framework.UpdatedByUserId =
            current.UserId;

        framework.UpdatedAtUtc =
            now;

        framework.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            tenantDb,
            frameworkId,
            versionId,
            "framework.version.published",
            current,
            new
            {
                version.VersionLabel,
                version.Revision
            },
            now);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Ok(
            ToVersionDetail(version));
    }

    private static async Task<IResult>
        ArchiveFrameworkVersionAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            ArchiveFrameworkVersionRequest request,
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

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var version =
            await tenantDb.FrameworkVersions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == versionId &&
                        x.FrameworkId ==
                            frameworkId,
                    cancellationToken);

        if (version is null)
        {
            return Results.NotFound();
        }

        if (await IsAuthoritativeFrameworkAsync(
                tenantDb,
                frameworkId,
                cancellationToken))
        {
            return AuthoritativeFrameworkConflict();
        }

        if (version.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return VersionConcurrencyConflict(
                version);
        }

        if (string.Equals(
                version.Status,
                FrameworkVersionStatuses.Archived,
                StringComparison.Ordinal))
        {
            return Results.Ok();
        }

        var framework =
            await tenantDb.Frameworks
                .SingleAsync(
                    x => x.Id == frameworkId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        version.Status =
            FrameworkVersionStatuses.Archived;

        version.UpdatedAtUtc =
            now;

        version.UpdatedByUserId =
            current.UserId;

        version.ConcurrencyToken =
            Guid.NewGuid();

        if (framework.CurrentPublishedVersionId ==
            version.Id)
        {
            framework.CurrentPublishedVersionId =
                await tenantDb.FrameworkVersions
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.FrameworkId ==
                                frameworkId &&
                            x.Id != version.Id &&
                            x.Status ==
                                FrameworkVersionStatuses
                                    .Published)
                    .OrderByDescending(
                        x => x.PublishedAtUtc)
                    .Select(
                        x => (Guid?)x.Id)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            framework.UpdatedAtUtc =
                now;

            framework.UpdatedByUserId =
                current.UserId;

            framework.ConcurrencyToken =
                Guid.NewGuid();
        }

        AddAudit(
            tenantDb,
            frameworkId,
            versionId,
            "framework.version.archived",
            current,
            null,
            now);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Ok();
    }

    private static FrameworkValidationResponse
        ValidateDefinitionRequest(
            ReplaceFrameworkVersionRequest request)
    {
        var errors =
            new List<string>();

        var warnings =
            new List<string>();

        if (string.IsNullOrWhiteSpace(
                request.VersionLabel))
        {
            errors.Add(
                "Version label is required.");
        }

        if (string.IsNullOrWhiteSpace(
                request.Revision))
        {
            errors.Add(
                "Revision is required.");
        }

        ValidateTerminologyJson(
            request.TerminologyJson,
            errors);

        ValidateNodeInputs(
            request.Nodes,
            errors,
            warnings);

        ValidateScoringInput(
            request.Nodes,
            request.ScoringProfile,
            errors,
            warnings);

        return new FrameworkValidationResponse(
            errors.Count == 0,
            errors,
            warnings);
    }

    private static FrameworkValidationResponse
        ValidatePersistedVersion(
            FrameworkVersion version)
    {
        var nodes =
            version.Nodes
                .Select(
                    x =>
                        new FrameworkNodeInput(
                            x.Key,
                            x.ParentNode?.Key,
                            x.CanonicalType,
                            x.DisplayType,
                            x.Code,
                            x.Title,
                            x.Description,
                            x.Guidance,
                            x.SortOrder,
                            x.IsAssessable,
                            x.IsScoreBearing,
                            x.InheritanceAllowed,
                            x.IsSupplemental,
                            x.LogicalNodeId,
                            x.AllowNotApplicable,
                            x.RollupFromChildren))
                .ToList();

        var profile =
            version.ScoringProfile;

        var scoring =
            profile is null
                ? new FrameworkScoringProfileInput(
                    "No scoring",
                    FrameworkScoringMethods.None,
                    null,
                    0m,
                    false,
                    null,
                    null,
                    Array.Empty<
                        FrameworkScoringRuleInput>())
                : new FrameworkScoringProfileInput(
                    profile.Name,
                    profile.Method,
                    profile.PresetKey,
                    profile.InitialScore,
                    profile.AllowNegativeScores,
                    profile.MinimumScore,
                    profile.MaximumScore,
                    profile.Rules
                        .Select(
                            x =>
                                new FrameworkScoringRuleInput(
                                    x.FrameworkNode.Key,
                                    x.MetDelta,
                                    x.NotMetDelta,
                                    x.NeedsEvidenceDelta,
                                    x.NotApplicableDelta,
                                    x.IsRequiredForCompletion))
                        .ToList());

        return ValidateDefinitionRequest(
            new ReplaceFrameworkVersionRequest(
                version.ConcurrencyToken,
                version.VersionLabel,
                version.Revision,
                version.Level,
                version.Profile,
                version.TerminologyJson,
                nodes,
                scoring));
    }

    private static void ValidateTerminologyJson(
        string? terminologyJson,
        ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(
                terminologyJson))
        {
            return;
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    terminologyJson);

            if (document.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                errors.Add(
                    "Terminology JSON must contain a JSON object.");
            }
        }
        catch (JsonException)
        {
            errors.Add(
                "Terminology JSON is invalid.");
        }
    }

    private static void ValidateNodeInputs(
        IReadOnlyList<FrameworkNodeInput> nodes,
        ICollection<string> errors,
        ICollection<string> warnings)
    {
        if (nodes.Count == 0)
        {
            errors.Add(
                "A framework version must contain at least one hierarchy node.");

            return;
        }

        var duplicateKeys =
            nodes
                .GroupBy(
                    x => x.Key.Trim(),
                    StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .ToArray();

        if (duplicateKeys.Length > 0)
        {
            errors.Add(
                $"Framework node keys must be unique: {string.Join(", ", duplicateKeys)}.");
        }

        var duplicateLogicalIds =
            nodes
                .Where(
                    x =>
                        x.LogicalNodeId.HasValue)
                .GroupBy(
                    x =>
                        x.LogicalNodeId!.Value)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .ToArray();

        if (duplicateLogicalIds.Length > 0)
        {
            errors.Add(
                "Framework logical node identifiers must be unique within a version.");
        }

        if (nodes.Any(
                x =>
                    x.LogicalNodeId ==
                    Guid.Empty))
        {
            errors.Add(
                "Framework logical node identifiers cannot be empty GUIDs.");
        }

        var byKey =
            new Dictionary<
                string,
                FrameworkNodeInput>(
                    StringComparer.OrdinalIgnoreCase);

        foreach (var node in nodes)
        {
            var key =
                node.Key?.Trim() ??
                string.Empty;

            if (!NodeKeyPattern.IsMatch(key))
            {
                errors.Add(
                    $"Framework node key '{node.Key}' is invalid.");

                continue;
            }

            if (!FrameworkRules
                    .IsKnownNodeType(
                        node.CanonicalType))
            {
                errors.Add(
                    $"Framework node '{key}' has an invalid canonical type.");
            }

            if (string.IsNullOrWhiteSpace(
                    node.DisplayType) ||
                string.IsNullOrWhiteSpace(
                    node.Code) ||
                string.IsNullOrWhiteSpace(
                    node.Title))
            {
                errors.Add(
                    $"Framework node '{key}' requires display type, code, and title.");
            }

            if (node.IsScoreBearing &&
                !node.IsAssessable)
            {
                errors.Add(
                    $"Framework node '{key}' cannot be score-bearing unless it is assessable.");
            }

            byKey[key] =
                node;
        }

        foreach (var node in nodes)
        {
            if (string.IsNullOrWhiteSpace(
                    node.ParentKey))
            {
                continue;
            }

            var parentKey =
                node.ParentKey.Trim();

            if (!byKey.ContainsKey(
                    parentKey))
            {
                errors.Add(
                    $"Framework node '{node.Key}' references unknown parent '{parentKey}'.");
            }

            if (string.Equals(
                    node.Key,
                    parentKey,
                    StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(
                    $"Framework node '{node.Key}' cannot be its own parent.");
            }
        }

        foreach (var node in nodes)
        {
            var visited =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            var current =
                node;

            while (!string.IsNullOrWhiteSpace(
                       current.ParentKey) &&
                   byKey.TryGetValue(
                       current.ParentKey.Trim(),
                       out var parent))
            {
                if (!visited.Add(
                        parent.Key))
                {
                    errors.Add(
                        $"Framework hierarchy contains a cycle involving '{node.Key}'.");

                    break;
                }

                current =
                    parent;
            }
        }

        if (!nodes.Any(x => x.IsAssessable))
        {
            warnings.Add(
                "The framework contains no assessable nodes.");
        }
    }

    private static void ValidateScoringInput(
        IReadOnlyList<FrameworkNodeInput> nodes,
        FrameworkScoringProfileInput profile,
        ICollection<string> errors,
        ICollection<string> warnings)
    {
        if (!FrameworkRules
                .IsKnownScoringMethod(
                    profile.Method))
        {
            errors.Add(
                "Framework scoring method is invalid.");

            return;
        }

        var nodeByKey =
            nodes.ToDictionary(
                x => x.Key,
                StringComparer.OrdinalIgnoreCase);

        if (profile.Rules
            .GroupBy(
                x => x.NodeKey,
                StringComparer.OrdinalIgnoreCase)
            .Any(x => x.Count() > 1))
        {
            errors.Add(
                "A scoring profile cannot contain duplicate rules for the same node.");
        }

        foreach (var rule in profile.Rules)
        {
            if (!nodeByKey.TryGetValue(
                    rule.NodeKey,
                    out var node))
            {
                errors.Add(
                    $"Scoring rule references unknown node '{rule.NodeKey}'.");

                continue;
            }

            if (!node.IsScoreBearing)
            {
                errors.Add(
                    $"Scoring rule node '{rule.NodeKey}' is not score-bearing.");
            }
        }

        if (string.Equals(
                profile.Method,
                FrameworkScoringMethods.Additive,
                StringComparison.Ordinal))
        {
            var missing =
                nodes
                    .Where(x => x.IsScoreBearing)
                    .Where(
                        node =>
                            !profile.Rules.Any(
                                rule =>
                                    string.Equals(
                                        rule.NodeKey,
                                        node.Key,
                                        StringComparison.OrdinalIgnoreCase)))
                    .Select(x => x.Key)
                    .ToArray();

            if (missing.Length > 0)
            {
                errors.Add(
                    $"Score-bearing nodes require scoring rules: {string.Join(", ", missing)}.");
            }
        }

        if (profile.MaximumScore.HasValue &&
            profile.MinimumScore.HasValue &&
            profile.MinimumScore.Value >
                profile.MaximumScore.Value)
        {
            errors.Add(
                "Scoring minimum cannot exceed scoring maximum.");
        }

        if (string.Equals(
                profile.PresetKey,
                FrameworkScoringPresets.CmmcLevel2_110,
                StringComparison.Ordinal))
        {
            if (!string.Equals(
                    profile.Method,
                    FrameworkScoringMethods.Additive,
                    StringComparison.Ordinal) ||
                profile.InitialScore != 110m ||
                profile.MaximumScore != 110m ||
                !profile.AllowNegativeScores ||
                profile.MinimumScore.HasValue)
            {
                errors.Add(
                    "The CMMC Level 2 110-point preset requires Additive scoring, initial and maximum score 110, negative scores enabled, and no minimum score.");
            }

            foreach (var rule in profile.Rules)
            {
                if (rule.MetDelta != 0m ||
                    rule.NotMetDelta > 0m)
                {
                    errors.Add(
                        $"CMMC scoring rule '{rule.NodeKey}' must use zero Met delta and a non-positive Not Met deduction.");
                }
            }
        }

        if (string.Equals(
                profile.Method,
                FrameworkScoringMethods.None,
                StringComparison.Ordinal) &&
            profile.Rules.Count > 0)
        {
            warnings.Add(
                "Scoring rules are ignored when scoring method is None.");
        }
    }

    private static string?
        ValidateFrameworkMetadata(
            string code,
            string name)
    {
        if (string.IsNullOrWhiteSpace(
                code) ||
            !FrameworkCodePattern.IsMatch(
                code.Trim()))
        {
            return
                "Framework code is required and may contain only letters, numbers, periods, underscores, and hyphens.";
        }

        if (string.IsNullOrWhiteSpace(
                name) ||
            name.Trim().Length > 250)
        {
            return
                "Framework name is required and cannot exceed 250 characters.";
        }

        return null;
    }

    private static void BuildVersionContent(
        FrameworkVersion version,
        IReadOnlyList<FrameworkNodeInput> nodeInputs,
        FrameworkScoringProfileInput scoringInput)
    {
        var nodesByKey =
            new Dictionary<string, FrameworkNode>(
                StringComparer.OrdinalIgnoreCase);

        foreach (
            var input
            in nodeInputs
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code))
        {
            var node =
                new FrameworkNode
                {
                    FrameworkVersionId =
                        version.Id,

                    LogicalNodeId =
                        input.LogicalNodeId ??
                        Guid.NewGuid(),

                    Key =
                        input.Key.Trim(),

                    CanonicalType =
                        input.CanonicalType,

                    DisplayType =
                        input.DisplayType.Trim(),

                    Code =
                        input.Code.Trim(),

                    Title =
                        input.Title.Trim(),

                    Description =
                        Normalize(
                            input.Description),

                    Guidance =
                        Normalize(
                            input.Guidance),

                    SortOrder =
                        input.SortOrder,

                    IsAssessable =
                        input.IsAssessable,

                    IsScoreBearing =
                        input.IsScoreBearing,

                    AllowNotApplicable =
                        input.AllowNotApplicable,

                    RollupFromChildren =
                        input.RollupFromChildren,

                    InheritanceAllowed =
                        input.InheritanceAllowed,

                    IsSupplemental =
                        input.IsSupplemental
                };

            version.Nodes.Add(
                node);

            nodesByKey[node.Key] =
                node;
        }

        foreach (var input in nodeInputs)
        {
            if (string.IsNullOrWhiteSpace(
                    input.ParentKey))
            {
                continue;
            }

            nodesByKey[input.Key.Trim()]
                .ParentNodeId =
                    nodesByKey[
                        input.ParentKey.Trim()]
                    .Id;
        }

        var profile =
            new FrameworkScoringProfile
            {
                FrameworkVersionId =
                    version.Id,

                Name =
                    scoringInput.Name.Trim(),

                Method =
                    scoringInput.Method,

                PresetKey =
                    Normalize(
                        scoringInput.PresetKey),

                InitialScore =
                    scoringInput.InitialScore,

                AllowNegativeScores =
                    scoringInput.AllowNegativeScores,

                MinimumScore =
                    scoringInput.MinimumScore,

                MaximumScore =
                    scoringInput.MaximumScore
            };

        foreach (var input in scoringInput.Rules)
        {
            var targetNode =
                nodesByKey[input.NodeKey];

            profile.Rules.Add(
                new FrameworkScoringRule
                {
                    FrameworkScoringProfileId =
                        profile.Id,

                    FrameworkNodeId =
                        targetNode.Id,

                    FrameworkNode =
                        targetNode,

                    MetDelta =
                        input.MetDelta,

                    NotMetDelta =
                        input.NotMetDelta,

                    NeedsEvidenceDelta =
                        input.NeedsEvidenceDelta,

                    NotApplicableDelta =
                        input.NotApplicableDelta,

                    IsRequiredForCompletion =
                        input.IsRequiredForCompletion
                });
        }

        version.ScoringProfile =
            profile;
    }

    private static void CloneVersionContent(
        FrameworkVersion source,
        FrameworkVersion target)
    {
        var targetBySourceId =
            new Dictionary<Guid, FrameworkNode>();

        foreach (
            var sourceNode
            in source.Nodes
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code))
        {
            var targetNode =
                new FrameworkNode
                {
                    FrameworkVersionId =
                        target.Id,

                    LogicalNodeId =
                        sourceNode.LogicalNodeId,

                    Key =
                        sourceNode.Key,

                    CanonicalType =
                        sourceNode.CanonicalType,

                    DisplayType =
                        sourceNode.DisplayType,

                    Code =
                        sourceNode.Code,

                    Title =
                        sourceNode.Title,

                    Description =
                        sourceNode.Description,

                    Guidance =
                        sourceNode.Guidance,

                    SortOrder =
                        sourceNode.SortOrder,

                    IsAssessable =
                        sourceNode.IsAssessable,

                    IsScoreBearing =
                        sourceNode.IsScoreBearing,

                    AllowNotApplicable =
                        sourceNode.AllowNotApplicable,

                    RollupFromChildren =
                        sourceNode.RollupFromChildren,

                    InheritanceAllowed =
                        sourceNode.InheritanceAllowed,

                    IsSupplemental =
                        sourceNode.IsSupplemental
                };

            target.Nodes.Add(
                targetNode);

            targetBySourceId[
                sourceNode.Id] =
                    targetNode;
        }

        foreach (var sourceNode in source.Nodes)
        {
            if (!sourceNode.ParentNodeId.HasValue)
            {
                continue;
            }

            targetBySourceId[sourceNode.Id]
                .ParentNodeId =
                    targetBySourceId[
                        sourceNode
                            .ParentNodeId
                            .Value]
                    .Id;
        }

        if (source.ScoringProfile is null)
        {
            target.ScoringProfile =
                new FrameworkScoringProfile
                {
                    FrameworkVersionId =
                        target.Id,

                    Name =
                        "No scoring",

                    Method =
                        FrameworkScoringMethods.None
                };

            return;
        }

        var profile =
            new FrameworkScoringProfile
            {
                FrameworkVersionId =
                    target.Id,

                Name =
                    source.ScoringProfile.Name,

                Method =
                    source.ScoringProfile.Method,

                PresetKey =
                    source.ScoringProfile.PresetKey,

                InitialScore =
                    source.ScoringProfile.InitialScore,

                AllowNegativeScores =
                    source.ScoringProfile
                        .AllowNegativeScores,

                MinimumScore =
                    source.ScoringProfile.MinimumScore,

                MaximumScore =
                    source.ScoringProfile.MaximumScore
            };

        foreach (
            var sourceRule
            in source.ScoringProfile.Rules)
        {
            var targetNode =
                targetBySourceId[
                    sourceRule.FrameworkNodeId];

            profile.Rules.Add(
                new FrameworkScoringRule
                {
                    FrameworkScoringProfileId =
                        profile.Id,

                    FrameworkNodeId =
                        targetNode.Id,

                    FrameworkNode =
                        targetNode,

                    MetDelta =
                        sourceRule.MetDelta,

                    NotMetDelta =
                        sourceRule.NotMetDelta,

                    NeedsEvidenceDelta =
                        sourceRule.NeedsEvidenceDelta,

                    NotApplicableDelta =
                        sourceRule.NotApplicableDelta,

                    IsRequiredForCompletion =
                        sourceRule
                            .IsRequiredForCompletion
                });
        }

        target.ScoringProfile =
            profile;
    }

    private static FrameworkScoreResult CalculateScore(
        FrameworkVersion version,
        IEnumerable<FrameworkDeterminationValue>
            determinations)
    {
        var profile =
            version.ScoringProfile;

        if (profile is null ||
            string.Equals(
                profile.Method,
                FrameworkScoringMethods.None,
                StringComparison.Ordinal))
        {
            return new FrameworkScoreResult(
                0m,
                0m,
                true,
                0,
                0,
                new Dictionary<Guid, decimal>());
        }

        return FrameworkScoringEngine.Calculate(
            profile.InitialScore,
            profile.AllowNegativeScores,
            profile.MinimumScore,
            profile.MaximumScore,
            profile.Rules.Select(
                x =>
                    new FrameworkScoreRule(
                        x.FrameworkNodeId,
                        x.MetDelta,
                        x.NotMetDelta,
                        x.NeedsEvidenceDelta,
                        x.NotApplicableDelta,
                        x.IsRequiredForCompletion)),
            determinations);
    }

    private static async Task<FrameworkVersion?>
        LoadVersionAsync(
            TenantDbContext tenantDb,
            Guid frameworkId,
            Guid versionId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        IQueryable<FrameworkVersion> query =
            tenantDb.FrameworkVersions
                .Include(x => x.Framework)
                .Include(x => x.Nodes)
                    .ThenInclude(x => x.ParentNode)
                .Include(x => x.ScoringProfile)
                    .ThenInclude(x => x!.Rules)
                        .ThenInclude(x => x.FrameworkNode);

        if (!tracking)
        {
            query =
                query.AsNoTracking();
        }

        return await query
            .SingleOrDefaultAsync(
                x =>
                    x.Id == versionId &&
                    x.FrameworkId ==
                        frameworkId,
                cancellationToken);
    }

    private static FrameworkDetailResponse ToDetail(
        FrameworkDefinition framework) =>
        new(
            framework.Id,
            framework.Code,
            framework.Name,
            framework.Description,
            framework.Layer,
            framework.OriginOrganizationId,
            framework.CurrentPublishedVersionId,
            framework.IsArchived,
            framework.ConcurrencyToken,
            framework.CreatedByUserId,
            framework.UpdatedByUserId,
            framework.CreatedAtUtc,
            framework.UpdatedAtUtc,
            framework.Versions
                .OrderByDescending(
                    x => x.CreatedAtUtc)
                .Select(
                    x =>
                        new FrameworkVersionSummaryResponse(
                            x.Id,
                            x.VersionLabel,
                            x.Revision,
                            x.Level,
                            x.Profile,
                            x.Status,
                            x.ConcurrencyToken,
                            x.CreatedAtUtc,
                            x.PublishedAtUtc))
                .ToList());

    private static FrameworkVersionDetailResponse
        ToVersionDetail(
            FrameworkVersion version) =>
        new(
            version.Id,
            version.FrameworkId,
            version.VersionLabel,
            version.Revision,
            version.Level,
            version.Profile,
            version.Status,
            version.TerminologyJson,
            version.ConcurrencyToken,
            version.CreatedByUserId,
            version.UpdatedByUserId,
            version.PublishedByUserId,
            version.CreatedAtUtc,
            version.UpdatedAtUtc,
            version.PublishedAtUtc,
            version.Nodes
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code)
                .Select(
                    x =>
                        new FrameworkNodeResponse(
                            x.Id,
                            x.LogicalNodeId,
                            x.ParentNodeId,
                            x.Key,
                            x.CanonicalType,
                            x.DisplayType,
                            x.Code,
                            x.Title,
                            x.Description,
                            x.Guidance,
                            x.SortOrder,
                            x.IsAssessable,
                            x.IsScoreBearing,
                            x.AllowNotApplicable,
                            x.RollupFromChildren,
                            x.InheritanceAllowed,
                            x.IsSupplemental))
                .ToList(),
            version.ScoringProfile is null
                ? null
                : new FrameworkScoringProfileResponse(
                    version.ScoringProfile.Id,
                    version.ScoringProfile.Name,
                    version.ScoringProfile.Method,
                    version.ScoringProfile.PresetKey,
                    version.ScoringProfile.InitialScore,
                    version.ScoringProfile.AllowNegativeScores,
                    version.ScoringProfile.MinimumScore,
                    version.ScoringProfile.MaximumScore,
                    version.ScoringProfile.Rules
                        .OrderBy(
                            x =>
                                x.FrameworkNode
                                    .SortOrder)
                        .Select(
                            x =>
                                new FrameworkScoringRuleResponse(
                                    x.Id,
                                    x.FrameworkNodeId,
                                    x.MetDelta,
                                    x.NotMetDelta,
                                    x.NeedsEvidenceDelta,
                                    x.NotApplicableDelta,
                                    x.IsRequiredForCompletion))
                        .ToList()));

    private static void AddAudit(
        TenantDbContext tenantDb,
        Guid frameworkId,
        Guid? frameworkVersionId,
        string eventType,
        ActiveSecurityContext current,
        object? details,
        DateTime occurredAtUtc)
    {
        tenantDb.FrameworkAuditEvents.Add(
            new FrameworkAuditEvent
            {
                FrameworkId =
                    frameworkId,

                FrameworkVersionId =
                    frameworkVersionId,

                EventType =
                    eventType,

                UserId =
                    current.UserId,

                TargetOrganizationId =
                    current.TargetOrganizationId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                DetailsJson =
                    details is null
                        ? null
                        : JsonSerializer.Serialize(
                            details),

                OccurredAtUtc =
                    occurredAtUtc
            });
    }

    private static bool IsAuthoritative(
        FrameworkDefinition framework) =>
        string.Equals(
            framework.Layer,
            FrameworkLayers.Authoritative,
            StringComparison.Ordinal);

    private static async Task<bool>
        IsAuthoritativeFrameworkAsync(
            TenantDbContext tenantDb,
            Guid frameworkId,
            CancellationToken cancellationToken)
    {
        var layer =
            await tenantDb.Frameworks
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                        frameworkId)
                .Select(x => x.Layer)
                .SingleOrDefaultAsync(
                    cancellationToken);

        return string.Equals(
            layer,
            FrameworkLayers.Authoritative,
            StringComparison.Ordinal);
    }

    private static IResult
        AuthoritativeFrameworkConflict() =>
        Results.Conflict(
            new
            {
                error =
                    "Arty authoritative framework baselines are immutable. Create an organization framework instead of modifying a built-in regulatory baseline."
            });

    private static IResult BadRequest(
        string error) =>
        Results.BadRequest(
            new
            {
                error
            });

    private static IResult FrameworkConcurrencyConflict(
        FrameworkDefinition framework) =>
        Results.Conflict(
            new
            {
                error =
                    "The framework changed since it was loaded. Reload it before retrying.",

                concurrencyToken =
                    framework.ConcurrencyToken
            });

    private static IResult VersionConcurrencyConflict(
        FrameworkVersion version) =>
        Results.Conflict(
            new
            {
                error =
                    "The framework version changed since it was loaded. Reload it before retrying.",

                concurrencyToken =
                    version.ConcurrencyToken
            });

    private static string? Normalize(
        string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
}
