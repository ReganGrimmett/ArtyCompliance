using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Frameworks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    private const string OrganizationOwnershipKind =
        "Organization";

    private const string StandardClassification =
        "Standard";

    private readonly TenantDbContext _db;

    public OrganizationArtifactTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<OrganizationArtifactLibraryResult>
        ListAsync(
            OrganizationArtifactLibraryQuery request,
            CancellationToken cancellationToken = default)
    {
        ValidateTargetOrganization(
            request.TargetOrganizationId);

        if (request.Page <= 0)
        {
            throw Validation(
                "artifact.library.page_invalid",
                "Artifact Library page must be greater than zero.");
        }

        if (
            request.PageSize <= 0 ||
            request.PageSize > 200
        )
        {
            throw Validation(
                "artifact.library.page_size_invalid",
                "Artifact Library page size must be between 1 and 200.");
        }

        static string? NormalizeFilter(
            string? value)
        {
            return string.IsNullOrWhiteSpace(
                    value)
                ? null
                : value.Trim();
        }

        var search =
            NormalizeFilter(
                request.Search);

        if (search?.Length > 250)
        {
            throw Validation(
                "artifact.library.search_too_long",
                "Artifact Library search cannot exceed 250 characters.");
        }

        var statusFilter =
            NormalizeFilter(
                request.Status);

        var artifactTypeFilter =
            NormalizeFilter(
                request.ArtifactType);

        var frameworkFilter =
            NormalizeFilter(
                request.Framework);

        var collectionMethodFilter =
            NormalizeFilter(
                request.CollectionMethod);

        var sourceTypeFilter =
            NormalizeFilter(
                request.SourceType);

        var assessmentUsage =
            NormalizeFilter(
                request.AssessmentUsage)?
                .ToLowerInvariant();

        if (
            assessmentUsage is not null &&
            assessmentUsage != "used" &&
            assessmentUsage != "unused"
        )
        {
            throw Validation(
                "artifact.library.assessment_usage_invalid",
                "Artifact Library assessment usage must be used or unused.");
        }

        if (
            request.UpdatedWithinDays.HasValue &&
            (
                request.UpdatedWithinDays.Value <= 0 ||
                request.UpdatedWithinDays.Value > 3650
            )
        )
        {
            throw Validation(
                "artifact.library.updated_range_invalid",
                "Artifact Library updated range must be between 1 and 3650 days.");
        }

        var sortField =
            NormalizeFilter(
                request.SortField)?
                .ToLowerInvariant()
            ??
            "name";

        var allowedSortFields =
            new HashSet<string>(
                StringComparer.Ordinal)
            {
                "name",
                "artifacttype",
                "framework",
                "objectivemappingcount",
                "assessmentusecount",
                "collectionmethod",
                "lastupdated",
                "status"
            };

        if (!allowedSortFields.Contains(
                sortField))
        {
            throw Validation(
                "artifact.library.sort_invalid",
                "Artifact Library sort field is invalid.");
        }

        var sortDirection =
            NormalizeFilter(
                request.SortDirection)?
                .ToLowerInvariant()
            ??
            "asc";

        if (
            sortDirection != "asc" &&
            sortDirection != "desc"
        )
        {
            throw Validation(
                "artifact.library.sort_direction_invalid",
                "Artifact Library sort direction must be asc or desc.");
        }

        var descending =
            sortDirection == "desc";

        var artifactQuery =
            _db.Artifacts
                .AsNoTracking()
                .Where(
                    artifact =>
                        artifact.OwnerOrganizationId ==
                            request.TargetOrganizationId &&
                        artifact.OwnershipKind ==
                            OrganizationOwnershipKind);

        /*
         * Archive and recoverable deletion are independent
         * lifecycle dimensions. Deleted rows are excluded
         * unless an explicitly authorized governance request
         * opts into tombstones.
         */
        if (request.DeletedOnly)
        {
            artifactQuery =
                artifactQuery.Where(
                    artifact =>
                        artifact.IsDeleted);
        }
        else if (!request.IncludeDeleted)
        {
            artifactQuery =
                artifactQuery.Where(
                    artifact =>
                        !artifact.IsDeleted);
        }

        /*
         * Archive visibility applies to live Artifact inventory.
         * DeletedOnly is an explicit governance recovery projection,
         * so tombstones remain visible regardless of the last
         * preserved archive state.
         */
        if (
            !request.DeletedOnly &&
            !request.IncludeArchived
        )
        {
            artifactQuery =
                artifactQuery.Where(
                    artifact =>
                        !artifact.IsArchived);
        }

        artifactQuery =
            ApplyApplicabilityFilters(
                artifactQuery,
                request.TargetOrganizationId,
                request.ApplicabilityFilters);

        if (request.ApplicableAssessmentId.HasValue)
        {
            if (request.ApplicableAssessmentId == Guid.Empty || request.IncludeArchived || request.IncludeDeleted || request.DeletedOnly)
                throw Validation("artifact.library.assessment_scope_invalid", "Applicable Assessment inventory requires an active Assessment scope.");
            var applicable = await ResolveAssessmentArtifactMappingsAsync(request.TargetOrganizationId, request.ApplicableAssessmentId.Value, ct: cancellationToken);
            var ids = applicable.Keys.ToArray();
            artifactQuery = artifactQuery.Where(x => ids.Contains(x.Id));
        }

        var query =
            artifactQuery
                .Select(
                    artifact =>
                        new
                        {
                            Artifact =
                                artifact,

                            VersionCount =
                                _db.ArtifactVersions
                                    .Count(
                                        version =>
                                            version.ArtifactId ==
                                                artifact.Id),

                            AssessmentUseCount =
                                _db
                                    .AssessmentArtifactAssociations
                                    .Count(
                                        association =>
                                            association.ArtifactId ==
                                                artifact.Id &&
                                            association
                                                .ArtifactOwnerOrganizationId ==
                                                request.TargetOrganizationId &&
                                            association.IsActive),

                            DirectObjectiveMappingCount =
                                _db
                                    .OrganizationArtifactObjectiveMappings
                                    .Where(
                                        mapping =>
                                            mapping.TargetOrganizationId ==
                                                request.TargetOrganizationId &&
                                            mapping.ArtifactId ==
                                                artifact.Id)
                                    .Select(
                                        mapping =>
                                            mapping.LogicalNodeId)
                                    .Distinct()
                                    .Count(),

                            DirectFrameworkId =
                                (
                                    from mapping
                                        in _db
                                            .OrganizationArtifactObjectiveMappings
                                    join framework
                                        in _db.Frameworks
                                        on mapping.FrameworkId
                                        equals framework.Id
                                    where
                                        mapping.TargetOrganizationId ==
                                            request.TargetOrganizationId &&
                                        mapping.ArtifactId ==
                                            artifact.Id
                                    orderby
                                        framework.Name,
                                        mapping.FrameworkId,
                                        mapping.FrameworkVersionId
                                    select
                                        (Guid?)
                                        mapping.FrameworkId
                                )
                                .FirstOrDefault(),

                            DirectFrameworkName =
                                (
                                    from mapping
                                        in _db
                                            .OrganizationArtifactObjectiveMappings
                                    join framework
                                        in _db.Frameworks
                                        on mapping.FrameworkId
                                        equals framework.Id
                                    where
                                        mapping.TargetOrganizationId ==
                                            request.TargetOrganizationId &&
                                        mapping.ArtifactId ==
                                            artifact.Id
                                    orderby
                                        framework.Name,
                                        mapping.FrameworkId,
                                        mapping.FrameworkVersionId
                                    select
                                        framework.Name
                                )
                                .FirstOrDefault(),

                            DirectFrameworkVersionId =
                                (
                                    from mapping
                                        in _db
                                            .OrganizationArtifactObjectiveMappings
                                    join framework
                                        in _db.Frameworks
                                        on mapping.FrameworkId
                                        equals framework.Id
                                    where
                                        mapping.TargetOrganizationId ==
                                            request.TargetOrganizationId &&
                                        mapping.ArtifactId ==
                                            artifact.Id
                                    orderby
                                        framework.Name,
                                        mapping.FrameworkId,
                                        mapping.FrameworkVersionId
                                    select
                                        (Guid?)
                                        mapping.FrameworkVersionId
                                )
                                .FirstOrDefault(),

                            DefinitionFrameworkId =
                                (
                                    from mapping
                                        in _db
                                            .ArtifactDefinitionFrameworkMappings
                                    join framework
                                        in _db.Frameworks
                                        on mapping.FrameworkId
                                        equals framework.Id
                                    where
                                        artifact
                                            .ArtifactDefinitionVersionId
                                            .HasValue &&
                                        mapping
                                            .ArtifactDefinitionVersionId ==
                                        artifact
                                            .ArtifactDefinitionVersionId
                                            .Value
                                    orderby
                                        framework.Name,
                                        mapping.FrameworkId,
                                        mapping.FrameworkVersionId
                                    select
                                        (Guid?)
                                        mapping.FrameworkId
                                )
                                .FirstOrDefault(),

                            DefinitionFrameworkName =
                                (
                                    from mapping
                                        in _db
                                            .ArtifactDefinitionFrameworkMappings
                                    join framework
                                        in _db.Frameworks
                                        on mapping.FrameworkId
                                        equals framework.Id
                                    where
                                        artifact
                                            .ArtifactDefinitionVersionId
                                            .HasValue &&
                                        mapping
                                            .ArtifactDefinitionVersionId ==
                                        artifact
                                            .ArtifactDefinitionVersionId
                                            .Value
                                    orderby
                                        framework.Name,
                                        mapping.FrameworkId,
                                        mapping.FrameworkVersionId
                                    select
                                        framework.Name
                                )
                                .FirstOrDefault(),

                            DefinitionFrameworkVersionId =
                                (
                                    from mapping
                                        in _db
                                            .ArtifactDefinitionFrameworkMappings
                                    join framework
                                        in _db.Frameworks
                                        on mapping.FrameworkId
                                        equals framework.Id
                                    where
                                        artifact
                                            .ArtifactDefinitionVersionId
                                            .HasValue &&
                                        mapping
                                            .ArtifactDefinitionVersionId ==
                                        artifact
                                            .ArtifactDefinitionVersionId
                                            .Value
                                    orderby
                                        framework.Name,
                                        mapping.FrameworkId,
                                        mapping.FrameworkVersionId
                                    select
                                        (Guid?)
                                        mapping.FrameworkVersionId
                                )
                                .FirstOrDefault(),

                            DefinitionObjectiveMappingCount =
                                _db
                                    .ArtifactDefinitionFrameworkMappings
                                    .Where(
                                        mapping =>
                                            artifact
                                                .ArtifactDefinitionVersionId
                                                .HasValue &&
                                            mapping
                                                .ArtifactDefinitionVersionId ==
                                            artifact
                                                .ArtifactDefinitionVersionId
                                                .Value &&
                                            mapping.MappingScope ==
                                                ArtifactDefinitionMappingScopes
                                                    .Node &&
                                            mapping.LogicalNodeId
                                                .HasValue &&
                                            _db.FrameworkNodes
                                                .Any(
                                                    node =>
                                                        node.FrameworkVersionId ==
                                                            mapping
                                                                .FrameworkVersionId &&
                                                        node.LogicalNodeId ==
                                                            mapping
                                                                .LogicalNodeId
                                                                .Value &&
                                                        node.IsAssessable &&
                                                        (
                                                            node.CanonicalType ==
                                                                FrameworkNodeTypes
                                                                    .Objective ||
                                                            node.CanonicalType ==
                                                                FrameworkNodeTypes
                                                                    .SubObjective
                                                        )))
                                    .Select(
                                        mapping =>
                                            mapping.LogicalNodeId)
                                    .Distinct()
                                    .Count()
                        })
                .Select(
                    value =>
                        new
                        {
                            value.Artifact,

                            value.VersionCount,

                            value.AssessmentUseCount,

                            FrameworkId =
                                value
                                    .DirectObjectiveMappingCount >
                                0
                                    ? value.DirectFrameworkId
                                    : value.DefinitionFrameworkId,

                            FrameworkName =
                                value
                                    .DirectObjectiveMappingCount >
                                0
                                    ? value.DirectFrameworkName
                                    : value.DefinitionFrameworkName,

                            FrameworkVersionId =
                                value
                                    .DirectObjectiveMappingCount >
                                0
                                    ? value
                                        .DirectFrameworkVersionId
                                    : value
                                        .DefinitionFrameworkVersionId,

                            ObjectiveMappingCount =
                                value
                                    .DirectObjectiveMappingCount >
                                0
                                    ? value
                                        .DirectObjectiveMappingCount
                                    : value
                                        .DefinitionObjectiveMappingCount
                        });

        if (search is not null)
        {
            var searchLower =
                search.ToLowerInvariant();

            query =
                query.Where(
                    value =>
                        value.Artifact.Name
                            .ToLower()
                            .Contains(
                                searchLower) ||
                        (
                            value.Artifact.Description !=
                                null &&
                            value.Artifact.Description
                                .ToLower()
                                .Contains(
                                    searchLower)
                        ) ||
                        value.Artifact.ArtifactType
                            .ToLower()
                            .Contains(
                                searchLower) ||
                        value.Artifact.PublicationState
                            .ToLower()
                            .Contains(
                                searchLower) ||
                        value.Artifact.CollectionMethod
                            .ToLower()
                            .Contains(
                                searchLower) ||
                        value.Artifact.SourceType
                            .ToLower()
                            .Contains(
                                searchLower) ||
                        (
                            value.Artifact.SourceSystem !=
                                null &&
                            value.Artifact.SourceSystem
                                .ToLower()
                                .Contains(
                                    searchLower)
                        ) ||
                        (
                            value.FrameworkName !=
                                null &&
                            value.FrameworkName
                                .ToLower()
                                .Contains(
                                    searchLower)
                        ));
        }

        if (statusFilter is not null)
        {
            query =
                query.Where(
                    value =>
                        value.Artifact.PublicationState ==
                            statusFilter);
        }

        if (artifactTypeFilter is not null)
        {
            query =
                query.Where(
                    value =>
                        value.Artifact.ArtifactType ==
                            artifactTypeFilter);
        }

        if (frameworkFilter is not null)
        {
            query =
                query.Where(
                    value =>
                        value.FrameworkName ==
                            frameworkFilter);
        }

        if (collectionMethodFilter is not null)
        {
            query =
                query.Where(
                    value =>
                        value.Artifact.CollectionMethod ==
                            collectionMethodFilter);
        }

        if (sourceTypeFilter is not null)
        {
            query =
                query.Where(
                    value =>
                        value.Artifact.SourceType ==
                            sourceTypeFilter);
        }

        if (assessmentUsage == "used")
        {
            query =
                query.Where(
                    value =>
                        value.AssessmentUseCount > 0);
        }
        else if (assessmentUsage == "unused")
        {
            query =
                query.Where(
                    value =>
                        value.AssessmentUseCount == 0);
        }

        if (request.UpdatedWithinDays.HasValue)
        {
            var cutoff =
                DateTime.UtcNow.AddDays(
                    -request
                        .UpdatedWithinDays
                        .Value);

            query =
                query.Where(
                    value =>
                        (
                            value.Artifact.UpdatedAtUtc ??
                            value.Artifact.CreatedAtUtc
                        ) >= cutoff);
        }

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var orderedQuery =
            sortField switch
            {
                "artifacttype" =>
                    descending
                        ? query
                            .OrderByDescending(
                                value =>
                                    value.Artifact
                                        .ArtifactType)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
                        : query
                            .OrderBy(
                                value =>
                                    value.Artifact
                                        .ArtifactType)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id),

                "framework" =>
                    descending
                        ? query
                            .OrderBy(
                                value =>
                                    value.FrameworkName ==
                                    null)
                            .ThenByDescending(
                                value =>
                                    value.FrameworkName)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
                        : query
                            .OrderBy(
                                value =>
                                    value.FrameworkName ==
                                    null)
                            .ThenBy(
                                value =>
                                    value.FrameworkName)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id),

                "objectivemappingcount" =>
                    descending
                        ? query
                            .OrderByDescending(
                                value =>
                                    value
                                        .ObjectiveMappingCount)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
                        : query
                            .OrderBy(
                                value =>
                                    value
                                        .ObjectiveMappingCount)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id),

                "assessmentusecount" =>
                    descending
                        ? query
                            .OrderByDescending(
                                value =>
                                    value
                                        .AssessmentUseCount)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
                        : query
                            .OrderBy(
                                value =>
                                    value
                                        .AssessmentUseCount)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id),

                "collectionmethod" =>
                    descending
                        ? query
                            .OrderByDescending(
                                value =>
                                    value.Artifact
                                        .CollectionMethod)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
                        : query
                            .OrderBy(
                                value =>
                                    value.Artifact
                                        .CollectionMethod)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id),

                "lastupdated" =>
                    descending
                        ? query
                            .OrderByDescending(
                                value =>
                                    value.Artifact
                                        .UpdatedAtUtc ??
                                    value.Artifact
                                        .CreatedAtUtc)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
                        : query
                            .OrderBy(
                                value =>
                                    value.Artifact
                                        .UpdatedAtUtc ??
                                    value.Artifact
                                        .CreatedAtUtc)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id),

                "status" =>
                    descending
                        ? query
                            .OrderByDescending(
                                value =>
                                    value.Artifact.PublicationState)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
                        : query
                            .OrderBy(
                                value =>
                                    value.Artifact.PublicationState)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id),

                _ =>
                    descending
                        ? query
                            .OrderByDescending(
                                value =>
                                    value.Artifact.Name)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
                        : query
                            .OrderBy(
                                value =>
                                    value.Artifact.Name)
                            .ThenBy(
                                value =>
                                    value.Artifact.Id)
            };

        var offset =
            (request.Page - 1) *
            request.PageSize;

        var items =
            await orderedQuery
                .Skip(
                    offset)
                .Take(
                    request.PageSize)
                .Select(
                    value =>
                        new OrganizationArtifactLibraryItemResult(
                            value.Artifact.Id,
                            value.Artifact
                                .OwnerOrganizationId
                                .Value,
                            value.Artifact
                                .OwnershipKind,
                            value.Artifact
                                .AccessClassification,
                            value.Artifact.Name,
                            value.Artifact.Description,
                            value.Artifact.ArtifactType,
                            value.Artifact.PublicationState,
                            value.Artifact.IsArchived,
                            value.Artifact.IsDeleted,
                            value.Artifact.DeletedAtUtc,
                            value.Artifact
                                .ArchivedFromStatus,
                            value.Artifact.ArchiveReason,
                            value.Artifact.RestoredAtUtc,
                            value.Artifact
                                .CollectionMethod,
                            value.Artifact.SourceType,
                            value.Artifact.SourceSystem,
                            value.Artifact
                                .ArtifactDefinitionId,
                            value.Artifact
                                .ArtifactDefinitionVersionId,
                            value.Artifact
                                .CurrentVersionId,
                            value.Artifact
                                .CurrentFinalizedVersionId,
                            value.VersionCount,
                            value.AssessmentUseCount,
                            value.Artifact.CreatedAtUtc,
                            value.Artifact.UpdatedAtUtc,
                            value.Artifact
                                .ConcurrencyToken,
                            value.FrameworkId,
                            value.FrameworkName,
                            value.FrameworkVersionId,
                            value.ObjectiveMappingCount))
                .ToArrayAsync(
                    cancellationToken);

        return new OrganizationArtifactLibraryResult(
            items,
            totalCount,
            request.Page,
            request.PageSize);
    }
    public async Task<OrganizationArtifactDetailResult?>
        GetAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken = default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (artifactId == Guid.Empty)
        {
            throw Validation(
                "artifact.library.artifact_required",
                "Artifact identifier is required.");
        }

        var artifact =
            await _db.Artifacts
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    item =>
                        item.Id ==
                            artifactId &&
                        item.OwnerOrganizationId ==
                            targetOrganizationId &&
                        item.OwnershipKind ==
                            OrganizationOwnershipKind &&
                        !item.IsDeleted,
                    cancellationToken);

        if (artifact is null)
        {
            return null;
        }

        var item =
            await ProjectItemAsync(
                artifact,
                cancellationToken);

        var applicability =
            await LoadArtifactApplicabilityAsync(
                targetOrganizationId,
                artifact.Id,
                cancellationToken);

        var objectiveMappings =
            await LoadObjectiveMappingsAsync(
                targetOrganizationId,
                artifact.Id,
                cancellationToken);

        var configuration =
            await LoadCreationConfigurationAsync(
                targetOrganizationId,
                artifact.Id,
                cancellationToken);

        var recentActivity =
            await LoadArtifactRecentActivityAsync(
                targetOrganizationId,
                artifact.Id,
                cancellationToken);

        var richText =
            await LoadOrganizationArtifactRichTextAsync(
                targetOrganizationId,
                artifact,
                cancellationToken);
        var associations =
            await _db.AssessmentArtifactAssociations
                .AsNoTracking()
                .Where(
                    association =>
                        association.ArtifactId ==
                            artifact.Id &&
                        association
                            .ArtifactOwnerOrganizationId ==
                            targetOrganizationId)
                .OrderByDescending(
                    association =>
                        association.LinkedAtUtc)
                .ThenBy(
                    association =>
                        association.Id)
                .ToListAsync(
                    cancellationToken);

        if (associations.Count == 0)
        {
            return new OrganizationArtifactDetailResult(
                item,
                Array.Empty<
                    OrganizationArtifactAssessmentUseResult>(),
                applicability,
                objectiveMappings,
                configuration,
                recentActivity,
                richText);
        }

        var associationIds =
            associations
                .Select(
                    association =>
                        association.Id)
                .ToArray();

        var objectiveLinks =
            await _db
                .AssessmentObjectiveArtifactAssociations
                .AsNoTracking()
                .Where(
                    association =>
                        associationIds.Contains(
                            association
                                .AssessmentArtifactAssociationId))
                .ToListAsync(
                    cancellationToken);

        var objectiveLookup =
            objectiveLinks
                .GroupBy(
                    association =>
                        association
                            .AssessmentArtifactAssociationId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        (
                            IReadOnlyList<Guid>
                        )
                        group
                            .OrderBy(
                                association =>
                                    association
                                        .AssessmentFrameworkNodeId)
                            .Select(
                                association =>
                                    association
                                        .AssessmentFrameworkNodeId)
                            .ToArray());

        var assessmentIds =
            associations
                .Select(
                    association =>
                        association.AssessmentId)
                .Distinct()
                .ToArray();

        var assessmentMetadata =
            await LoadAssessmentOverviewMetadataAsync(
                assessmentIds,
                cancellationToken);

        var usageMetadata =
            await LoadAssessmentUsageDerivedMetadataAsync(
                targetOrganizationId,
                artifact.Id,
                assessmentIds,
                cancellationToken);

        var uses =
            associations
                .Select(
                    association =>
                    {
                        assessmentMetadata.TryGetValue(
                            association.AssessmentId,
                            out var assessment);

                        usageMetadata.TryGetValue(
                            association.AssessmentId,
                            out var usage);

                        var relationshipActivityAtUtc =
                            association.UpdatedAtUtc ??
                            association.LinkedAtUtc;

                        var lastActivityAtUtc =
                            relationshipActivityAtUtc;

                        var assessmentActivityAtUtc =
                            assessment?.UpdatedAtUtc ??
                            assessment?.CreatedAtUtc;

                        if (
                            assessmentActivityAtUtc.HasValue &&
                            assessmentActivityAtUtc.Value >
                                lastActivityAtUtc
                        )
                        {
                            lastActivityAtUtc =
                                assessmentActivityAtUtc.Value;
                        }

                        if (
                            usage?.EvidenceRequestActivityAtUtc
                                .HasValue ==
                            true &&
                            usage
                                .EvidenceRequestActivityAtUtc
                                .Value >
                                lastActivityAtUtc
                        )
                        {
                            lastActivityAtUtc =
                                usage
                                    .EvidenceRequestActivityAtUtc
                                    .Value;
                        }

                        var artifactDueDate =
                            usage?.EvidenceRequestDueAtUtc ??
                            assessment?.ArtifactDueDate;

                        var submissionStatus =
                            usage?.SubmissionStatus ??
                            (
                                association
                                    .ArtifactVersionId
                                    .HasValue
                                    ? "Version Linked"
                                    : "Associated"
                            );

                        return new OrganizationArtifactAssessmentUseResult(
                            association.Id,
                            association.AssessmentId,
                            association.ArtifactVersionId,
                            association.IsActive,
                            objectiveLookup.TryGetValue(
                                association.Id,
                                out var objectiveIds)
                                ? objectiveIds
                                : Array.Empty<Guid>(),
                            association.LinkedAtUtc,
                            assessment?.Name,
                            assessment?.AssessmentType,
                            assessment?.Status,
                            artifactDueDate,
                            lastActivityAtUtc,
                            usage?.PrimaryResources ??
                                Array.Empty<
                                    OrganizationArtifactAssessmentPrimaryResourceResult>(),
                            submissionStatus,
                            usage?.EvidenceRequestCount ??
                                0);
                    })
                .ToArray();
        return new OrganizationArtifactDetailResult(
            item,
            uses,
            applicability,
            objectiveMappings,
            configuration,
                recentActivity,
                richText);
    }

    public async Task<OrganizationArtifactLibraryItemResult>
        CreateAsync(
            CreateOrganizationArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var name =
            NormalizeRequired(
                command.Name,
                "artifact.library.name_required",
                "Artifact name is required.");

        if (name.Length > 250)
        {
            throw Validation(
                "artifact.library.name_too_long",
                "Artifact name cannot exceed 250 characters.");
        }

        var description =
            Normalize(
                command.Description);

        if (description?.Length > 2000)
        {
            throw Validation(
                "artifact.library.description_too_long",
                "Artifact description cannot exceed 2000 characters.");
        }

        var artifactType =
            Normalize(
                command.ArtifactType) ??
            "Evidence";

        ValidateLength(
            artifactType,
            100,
            "Artifact type");

        var collectionMethod =
            NormalizeCollectionMethod(
                command.CollectionMethod);

        var sourceType =
            Normalize(
                command.SourceType) ??
            "Manual";

        ValidateLength(
            sourceType,
            100,
            "Artifact source type");

        var sourceSystem =
            Normalize(
                command.SourceSystem);

        ValidateLength(
            sourceSystem,
            250,
            "Artifact source system");

        if (
            command.ArtifactDefinitionVersionId.HasValue &&
            !command.ArtifactDefinitionId.HasValue)
        {
            throw Validation(
                "artifact.library.definition_identity_invalid",
                "Artifact Definition Version requires an Artifact Definition identifier.");
        }

        var metadataJson =
            NormalizeJsonObject(
                command.MetadataJson,
                "Artifact metadata");

        var provenanceJson =
            NormalizeJsonObject(
                command.ProvenanceJson,
                "Artifact provenance");

        var applicabilityIntent =
            NormalizeApplicabilitySelectionInputs(
                command.ApplicabilitySelections);

        var objectiveMappingIntent =
            NormalizeObjectiveMappingInputs(
                command.ObjectiveMappings);

        var configurationIntent =
            NormalizeCreationConfiguration(
                command.Configuration);

        if (
            command.AuthenticationSourceId.HasValue &&
            collectionMethod != "Automatic"
        )
        {
            throw Validation(
                "artifact.creation.authentication_source_requires_automatic",
                "Authentication Sources are available only for Automatic collection.");
        }

        if (
            command.AuthenticationSourceId.HasValue &&
            configurationIntent is null
        )
        {
            configurationIntent =
                NormalizeCreationConfiguration(
                    new OrganizationArtifactConfigurationInput(
                        null,
                        Array.Empty<string>(),
                        null,
                        null));
        }


        if (command.OriginOperationId.HasValue)
        {
            if (
                command.OriginOperationId.Value ==
                    Guid.Empty)
            {
                throw Validation(
                    "artifact.library.operation_id_invalid",
                    "Origin operation identifier cannot be empty.");
            }

            var existing =
                await FindByOperationAsync(
                    command.TargetOrganizationId,
                    command.OriginOperationId.Value,
                    cancellationToken);

            if (existing is not null)
            {
                EnsureCreateIntentMatches(
                    existing,
                    name,
                    description,
                    artifactType,
                    collectionMethod,
                    sourceType,
                    sourceSystem,
                    command.ArtifactDefinitionId,
                    command.ArtifactDefinitionVersionId,
                    metadataJson,
                    provenanceJson);

                await EnsureApplicabilityIntentMatchesAsync(
                    existing.Id,
                    applicabilityIntent,
                    cancellationToken);

                await EnsureObjectiveMappingIntentMatchesAsync(
                    existing.Id,
                    objectiveMappingIntent,
                    cancellationToken);

                await EnsureCreationConfigurationIntentMatchesAsync(
                    existing.Id,
                    configurationIntent,
                    command.AuthenticationSourceId,
                    cancellationToken);


                return await ProjectItemAsync(
                    existing,
                    cancellationToken);
            }
        }

        await ValidateAuthenticationSourceAsync(
            command.TargetOrganizationId,
            command.AuthenticationSourceId,
            cancellationToken);

        var applicabilityPlan =
            await ValidateApplicabilitySelectionsAsync(
                command.TargetOrganizationId,
                applicabilityIntent,
                cancellationToken);

        var objectiveMappingPlan =
            await ResolveObjectiveMappingsAsync(
                objectiveMappingIntent,
                cancellationToken);



        var now =
            DateTime.UtcNow;

        var artifact =
            new Artifact
            {
                AssessmentId =
                    null,

                OwnerOrganizationId =
                    command.TargetOrganizationId,

                OwnershipKind =
                    OrganizationOwnershipKind,

                AccessClassification =
                    StandardClassification,

                ArtifactDefinitionId =
                    command.ArtifactDefinitionId,

                ArtifactDefinitionVersionId =
                    command.ArtifactDefinitionVersionId,

                ArtifactType =
                    artifactType,

                SourceType =
                    sourceType,

                CollectionMethod =
                    collectionMethod,

                SourceSystem =
                    sourceSystem,

                OriginOperationId =
                    command.OriginOperationId,

                MetadataJson =
                    metadataJson,

                ProvenanceJson =
                    provenanceJson,

                Name =
                    name,

                Description =
                    description,

                Status =
                    "Pending",

                IsArchived =
                    false,

                IsDeleted =
                    false,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        _db.Artifacts.Add(
            artifact);

        AddApplicabilitySelectionRows(
            artifact.Id,
            command.TargetOrganizationId,
            applicabilityPlan,
            command.Actor,
            now);

        AddObjectiveMappingRows(
            artifact.Id,
            command.TargetOrganizationId,
            objectiveMappingPlan,
            command.Actor,
            now);

        AddCreationConfigurationRow(
            artifact.Id,
            command.TargetOrganizationId,
            configurationIntent,
            command.Actor,
            now,
            command.AuthenticationSourceId);


        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            null,
            "artifact.organization.created",
            command.Actor,
            new
            {
                artifact.Name,
                artifact.ArtifactType,
                artifact.CollectionMethod,
                artifact.SourceType,
                artifact.SourceSystem,
                artifact.ArtifactDefinitionId,
                artifact.ArtifactDefinitionVersionId,
                artifact.OriginOperationId,

                OwnershipKind =
                    artifact.OwnershipKind,

                ObjectiveMappingCount =
                    objectiveMappingPlan.Count,


                Configuration =
                    configurationIntent is null
                        ? null
                        : new
                        {
                            configurationIntent
                                .ExpectedFileNamePattern,

                            configurationIntent
                                .ExpectedFileExtensions,

                            HasCollectionInstructions =
                                configurationIntent
                                    .CollectionInstructions is not null,

                            HasReviewerGuidance =
                                configurationIntent
                                    .ReviewerGuidance is not null,

                            AuthenticationSourceId =
                                command.AuthenticationSourceId
                        },
                Applicability =
                    ToApplicabilityAuditDetails(
                        applicabilityPlan)
            },
            now);

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException exception)
        {
            throw Conflict(
                "artifact.library.persistence_concurrency",
                "Artifact state changed concurrently.",
                exception);
        }
        catch (
            DbUpdateException exception)
            when (
                command.OriginOperationId.HasValue)
        {
            /*
             * Concurrent retries race the unique operation
             * identity. The winner is idempotent only when
             * every canonical creation intent matches.
             */
            _db.ChangeTracker.Clear();

            var raced =
                await FindByOperationAsync(
                    command.TargetOrganizationId,
                    command.OriginOperationId.Value,
                    cancellationToken);

            if (raced is not null)
            {
                EnsureCreateIntentMatches(
                    raced,
                    name,
                    description,
                    artifactType,
                    collectionMethod,
                    sourceType,
                    sourceSystem,
                    command.ArtifactDefinitionId,
                    command.ArtifactDefinitionVersionId,
                    metadataJson,
                    provenanceJson);

                await EnsureApplicabilityIntentMatchesAsync(
                    raced.Id,
                    applicabilityIntent,
                    cancellationToken);

                await EnsureObjectiveMappingIntentMatchesAsync(
                    raced.Id,
                    objectiveMappingIntent,
                    cancellationToken);

                await EnsureCreationConfigurationIntentMatchesAsync(
                    raced.Id,
                    configurationIntent,
                    command.AuthenticationSourceId,
                    cancellationToken);


                return await ProjectItemAsync(
                    raced,
                    cancellationToken);
            }

            throw Conflict(
                "artifact.library.persistence_conflict",
                "Artifact creation violated a persistence constraint.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw Conflict(
                "artifact.library.persistence_conflict",
                "Artifact creation violated a persistence constraint.",
                exception);
        }

        return await ProjectItemAsync(
            artifact,
            cancellationToken);
    }


    public async Task<OrganizationArtifactAssessmentLinkResult>
        LinkToAssessmentAsync(
            LinkOrganizationArtifactToAssessmentCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        if (
            command.AssessmentId ==
                Guid.Empty ||
            command.ArtifactId ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact.association.identity_required",
                "Assessment and Artifact identifiers are required.");
        }

        if (
            command.ArtifactVersionId.HasValue &&
            command.ArtifactVersionId.Value ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact.association.version_invalid",
                "Artifact Version identifier cannot be empty.");
        }

        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .Where(
                    item =>
                        item.Id ==
                            command.AssessmentId)
                .Select(
                    item =>
                        new
                        {
                            item.Id,
                            item.IsFinalized
                        })
                .SingleOrDefaultAsync(
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.association.assessment_not_found",
                "Assessment was not found.");

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "artifact.association.assessment_finalized",
                "Finalized Assessments cannot accept new Artifact associations.");
        }

        var artifact =
            await _db.Artifacts
                .SingleOrDefaultAsync(
                    item =>
                        item.Id ==
                            command.ArtifactId &&
                        item.OwnerOrganizationId ==
                            command.TargetOrganizationId &&
                        item.OwnershipKind ==
                            OrganizationOwnershipKind &&
                        !item.IsDeleted &&
                        !item.IsArchived,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.association.artifact_not_found",
                "Artifact was not found in the target Organization Artifact Library.");

        if (command.ArtifactVersionId.HasValue)
        {
            var versionExists =
                await _db.ArtifactVersions
                    .AsNoTracking()
                    .AnyAsync(
                        version =>
                            version.Id ==
                                command
                                    .ArtifactVersionId
                                    .Value &&
                            version.ArtifactId ==
                                artifact.Id,
                        cancellationToken);

            if (!versionExists)
            {
                throw NotFound(
                    "artifact.association.version_not_found",
                    "Artifact Version was not found for the canonical Artifact.");
            }
        }

        var requestedNodeIds =
            (
                command.AssessmentFrameworkNodeIds ??
                Array.Empty<Guid>()
            )
            .Where(
                nodeId =>
                    nodeId != Guid.Empty)
            .Distinct()
            .ToArray();

        requestedNodeIds = await ResolveAssessmentLinkNodesAsync(command.TargetOrganizationId, command.AssessmentId,
            artifact.Id, requestedNodeIds, cancellationToken);

        var nodes =
            requestedNodeIds.Length == 0
                ? new List<AssessmentFrameworkNode>()
                : await _db.AssessmentFrameworkNodes
                    .AsNoTracking()
                    .Where(
                        node =>
                            node.AssessmentId ==
                                command.AssessmentId &&
                            requestedNodeIds.Contains(
                                node.Id))
                    .ToListAsync(
                        cancellationToken);

        if (
            nodes.Count !=
                requestedNodeIds.Length
        )
        {
            throw Validation(
                "artifact.association.objective_scope_invalid",
                "One or more requested Objective identifiers do not belong to this Assessment.");
        }

        if (
            nodes.Any(
                node =>
                    !node.IsAssessable ||
                    !string.Equals(
                        node.CanonicalType,
                        "Objective",
                        StringComparison.OrdinalIgnoreCase) && !string.Equals(node.CanonicalType, "SubObjective", StringComparison.OrdinalIgnoreCase))
        )
        {
            throw Validation(
                "artifact.association.objective_type_invalid",
                "Artifact Objective associations require assessable Objective nodes.");
        }

        var parentIds =
            nodes
                .Where(
                    node =>
                        node.ParentAssessmentNodeId
                            .HasValue)
                .Select(
                    node =>
                        node.ParentAssessmentNodeId!
                            .Value)
                .Distinct()
                .ToArray();

        var parents =
            parentIds.Length == 0
                ? new List<AssessmentFrameworkNode>()
                : await _db.AssessmentFrameworkNodes
                    .AsNoTracking()
                    .Where(
                        node =>
                            node.AssessmentId ==
                                command.AssessmentId &&
                            parentIds.Contains(
                                node.Id))
                    .ToListAsync(
                        cancellationToken);

        if (
            parents.Count !=
                parentIds.Length
        )
        {
            throw Conflict(
                "artifact.association.assessment_hierarchy_invalid",
                "Assessment Objective hierarchy is incomplete.");
        }

        var parentLookup =
            parents.ToDictionary(
                parent =>
                    parent.Id);

        var linkReason =
            Normalize(
                command.LinkReason);

        if (linkReason?.Length > 2000)
        {
            throw Validation(
                "artifact.association.reason_too_long",
                "Artifact association reason cannot exceed 2000 characters.");
        }

        var existing =
            await _db
                .AssessmentArtifactAssociations
                .SingleOrDefaultAsync(
                    association =>
                        association.AssessmentId ==
                            command.AssessmentId &&
                        association.ArtifactId ==
                            artifact.Id &&
                        association
                            .ArtifactOwnerOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        var createdAssociation =
            false;

        var reactivatedAssociation =
            false;

        AssessmentArtifactAssociation association;

        if (existing is null)
        {
            association =
                new AssessmentArtifactAssociation
                {
                    AssessmentId =
                        command.AssessmentId,

                    ArtifactId =
                        artifact.Id,

                    ArtifactVersionId =
                        command.ArtifactVersionId,

                    ArtifactOwnerOrganizationId =
                        command.TargetOrganizationId,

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
                        linkReason,

                    LinkedByUserId =
                        command.Actor.UserId!.Value,

                    ActorOrganizationId =
                        command.Actor
                            .ActorOrganizationId,

                    AccessPath =
                        command.Actor.AccessPath,

                    Designation =
                        command.Actor.Designation,

                    AccessGrantId =
                        command.Actor.AccessGrantId,

                    LinkedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            _db.AssessmentArtifactAssociations.Add(
                association);

            createdAssociation =
                true;
        }
        else
        {
            association =
                existing;

            if (
                association.ArtifactVersionId !=
                    command.ArtifactVersionId
            )
            {
                throw Conflict(
                    "artifact.association.version_conflict",
                    "The Artifact is already associated to this Assessment with a different version boundary.");
            }

            if (
                association.IsActive &&
                linkReason is not null &&
                !string.Equals(
                    association.LinkReason,
                    linkReason,
                    StringComparison.Ordinal)
            )
            {
                throw Conflict(
                    "artifact.association.intent_conflict",
                    "The active Artifact association already exists with different relationship metadata.");
            }

            if (!association.IsActive)
            {
                association.IsActive =
                    true;

                association.LinkReason =
                    linkReason;

                association.ArtifactNameSnapshot =
                    artifact.Name;

                association.LinkedByUserId =
                    command.Actor.UserId!.Value;

                association.ActorOrganizationId =
                    command.Actor
                        .ActorOrganizationId;

                association.AccessPath =
                    command.Actor.AccessPath;

                association.Designation =
                    command.Actor.Designation;

                association.AccessGrantId =
                    command.Actor.AccessGrantId;

                association.LinkedAtUtc =
                    now;

                association.UpdatedAtUtc =
                    now;

                association.ConcurrencyToken =
                    Guid.NewGuid();

                reactivatedAssociation =
                    true;
            }
        }

        var existingObjectiveIds =
            await _db
                .AssessmentObjectiveArtifactAssociations
                .AsNoTracking()
                .Where(
                    objectiveAssociation =>
                        objectiveAssociation
                            .AssessmentArtifactAssociationId ==
                            association.Id)
                .Select(
                    objectiveAssociation =>
                        objectiveAssociation
                            .AssessmentFrameworkNodeId)
                .ToListAsync(
                    cancellationToken);

        var existingObjectiveSet =
            existingObjectiveIds.ToHashSet();

        var createdObjectiveLinks =
            0;

        foreach (
            var node
            in nodes
                .OrderBy(
                    node =>
                        node.SortOrder)
                .ThenBy(
                    node =>
                        node.Code))
        {
            if (
                existingObjectiveSet.Contains(
                    node.Id)
            )
            {
                continue;
            }

            AssessmentFrameworkNode? parent =
                null;

            if (
                node.ParentAssessmentNodeId
                    .HasValue
            )
            {
                parentLookup.TryGetValue(
                    node.ParentAssessmentNodeId
                        .Value,
                    out parent);
            }

            _db
                .AssessmentObjectiveArtifactAssociations
                .Add(
                    new AssessmentObjectiveArtifactAssociation
                    {
                        AssessmentArtifactAssociationId =
                            association.Id,

                        AssessmentId =
                            command.AssessmentId,

                        AssessmentFrameworkNodeId =
                            node.Id,

                        ParentRequirementNodeId =
                            node.ParentAssessmentNodeId,

                        ObjectiveCodeSnapshot =
                            node.Code,

                        RequirementCodeSnapshot =
                            parent?.Code,

                        CreatedByUserId =
                            command.Actor.UserId!.Value,

                        ActorOrganizationId =
                            command.Actor
                                .ActorOrganizationId,

                        AccessPath =
                            command.Actor.AccessPath,

                        Designation =
                            command.Actor.Designation,

                        AccessGrantId =
                            command.Actor.AccessGrantId,

                        CreatedAtUtc =
                            now
                    });

            createdObjectiveLinks++;
        }

        if (
            createdAssociation ||
            reactivatedAssociation ||
            createdObjectiveLinks > 0
        )
        {
            AddAudit(
                command.TargetOrganizationId,
                command.AssessmentId,
                artifact.Id,
                command.ArtifactVersionId,
                "artifact.assessment.linked",
                command.Actor,
                new
                {
                    AssociationId =
                        association.Id,

                    command.ArtifactVersionId,

                    AssessmentFrameworkNodeIds =
                        requestedNodeIds,

                    CreatedAssociation =
                        createdAssociation,

                    ReactivatedAssociation =
                        reactivatedAssociation,

                    CreatedObjectiveLinks =
                        createdObjectiveLinks
                },
                now);

            await SaveAsync(
                cancellationToken);
        }

        var allObjectiveIds =
            await _db
                .AssessmentObjectiveArtifactAssociations
                .AsNoTracking()
                .Where(
                    objectiveAssociation =>
                        objectiveAssociation
                            .AssessmentArtifactAssociationId ==
                            association.Id)
                .Select(
                    objectiveAssociation =>
                        objectiveAssociation
                            .AssessmentFrameworkNodeId)
                .OrderBy(
                    nodeId =>
                        nodeId)
                .ToArrayAsync(
                    cancellationToken);

        return new OrganizationArtifactAssessmentLinkResult(
            association.Id,
            association.AssessmentId,
            association.ArtifactId,
            association.ArtifactVersionId,
            allObjectiveIds,
            createdAssociation,
            reactivatedAssociation,
            createdObjectiveLinks);
    }

    private async Task<Artifact?>
        FindByOperationAsync(
            Guid targetOrganizationId,
            Guid operationId,
            CancellationToken cancellationToken)
    {
        return await _db.Artifacts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                artifact =>
                    artifact.OwnerOrganizationId ==
                        targetOrganizationId &&
                    artifact.OwnershipKind ==
                        OrganizationOwnershipKind &&
                    artifact.OriginOperationId ==
                        operationId,
                cancellationToken);
    }

    private async Task<OrganizationArtifactLibraryItemResult>
        ProjectItemAsync(
            Artifact artifact,
            CancellationToken cancellationToken)
    {
        var versionCount =
            await _db.ArtifactVersions
                .AsNoTracking()
                .CountAsync(
                    version =>
                        version.ArtifactId ==
                            artifact.Id,
                    cancellationToken);

        var assessmentUseCount =
            await _db
                .AssessmentArtifactAssociations
                .AsNoTracking()
                .CountAsync(
                    association =>
                        association.ArtifactId ==
                            artifact.Id &&
                        association
                            .ArtifactOwnerOrganizationId ==
                            artifact.OwnerOrganizationId &&
                        association.IsActive,
                    cancellationToken);

        Guid? frameworkId = null;
        string? frameworkName = null;
        Guid? frameworkVersionId = null;
        var objectiveMappingCount = 0;

        var directMappingProjection =
            await LoadOrganizationArtifactMappingProjectionAsync(
                artifact.Id,
                cancellationToken);

        if (
            directMappingProjection
                .ObjectiveMappingCount >
            0)
        {
            frameworkId =
                directMappingProjection.FrameworkId;

            frameworkName =
                directMappingProjection.FrameworkName;

            frameworkVersionId =
                directMappingProjection.FrameworkVersionId;

            objectiveMappingCount =
                directMappingProjection
                    .ObjectiveMappingCount;
        }
        else if (
            artifact.ArtifactDefinitionVersionId
                .HasValue
        )
        {
            var artifactDefinitionVersionId =
                artifact
                    .ArtifactDefinitionVersionId
                    .Value;

            var framework =
                await _db
                    .ArtifactDefinitionFrameworkMappings
                    .AsNoTracking()
                    .Where(
                        mapping =>
                            mapping
                                .ArtifactDefinitionVersionId ==
                                artifactDefinitionVersionId)
                    .Join(
                        _db.Frameworks
                            .AsNoTracking(),
                        mapping =>
                            mapping.FrameworkId,
                        definition =>
                            definition.Id,
                        (
                            mapping,
                            definition
                        ) =>
                            new
                            {
                                mapping.FrameworkId,
                                FrameworkName =
                                    definition.Name,
                                mapping.FrameworkVersionId
                            })
                    .OrderBy(
                        value =>
                            value.FrameworkName)
                    .ThenBy(
                        value =>
                            value.FrameworkId)
                    .ThenBy(
                        value =>
                            value.FrameworkVersionId)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (framework is not null)
            {
                frameworkId =
                    framework.FrameworkId;

                frameworkName =
                    framework.FrameworkName;

                frameworkVersionId =
                    framework.FrameworkVersionId;
            }

            objectiveMappingCount =
                await _db
                    .ArtifactDefinitionFrameworkMappings
                    .AsNoTracking()
                    .Where(
                        mapping =>
                            mapping
                                .ArtifactDefinitionVersionId ==
                                artifactDefinitionVersionId &&
                            mapping.MappingScope ==
                                ArtifactDefinitionMappingScopes
                                    .Node &&
                            mapping.LogicalNodeId
                                .HasValue &&
                            _db.FrameworkNodes
                                .Any(
                                    node =>
                                        node.FrameworkVersionId ==
                                            mapping
                                                .FrameworkVersionId &&
                                        node.LogicalNodeId ==
                                            mapping
                                                .LogicalNodeId
                                                .Value &&
                                        node.IsAssessable &&
                                        (
                                                            node.CanonicalType == FrameworkNodeTypes.Objective ||
                                                            node.CanonicalType == FrameworkNodeTypes.SubObjective
                                                        )))
                    .Select(
                        mapping =>
                            mapping.LogicalNodeId)
                    .Distinct()
                    .CountAsync(
                        cancellationToken);
        }

        return ToItem(
            artifact,
            versionCount,
            assessmentUseCount,
            frameworkId,
            frameworkName,
            frameworkVersionId,
            objectiveMappingCount);
    }

    private static OrganizationArtifactLibraryItemResult
        ToItem(
            Artifact artifact,
            int versionCount,
            int assessmentUseCount,
            Guid? frameworkId,
            string? frameworkName,
            Guid? frameworkVersionId,
            int objectiveMappingCount)
    {
        var ownerOrganizationId =
            artifact.OwnerOrganizationId
            ??
            throw new InvalidOperationException(
                "Canonical Organization Artifact is missing its owner Organization.");

        return new OrganizationArtifactLibraryItemResult(
            artifact.Id,
            ownerOrganizationId,
            artifact.OwnershipKind,
            artifact.AccessClassification,
            artifact.Name,
            artifact.Description,
            artifact.ArtifactType,
            artifact.PublicationState,
            artifact.IsArchived,
            artifact.IsDeleted,
            artifact.DeletedAtUtc,
            artifact.ArchivedFromStatus,
            artifact.ArchiveReason,
            artifact.RestoredAtUtc,
            artifact.CollectionMethod,
            artifact.SourceType,
            artifact.SourceSystem,
            artifact.ArtifactDefinitionId,
            artifact.ArtifactDefinitionVersionId,
            artifact.CurrentVersionId,
            artifact.CurrentFinalizedVersionId,
            versionCount,
            assessmentUseCount,
            artifact.CreatedAtUtc,
            artifact.UpdatedAtUtc,
            artifact.ConcurrencyToken,
            frameworkId,
            frameworkName,
            frameworkVersionId,
            objectiveMappingCount);
    }
    private static void EnsureCreateIntentMatches(
        Artifact artifact,
        string name,
        string? description,
        string artifactType,
        string collectionMethod,
        string sourceType,
        string? sourceSystem,
        Guid? artifactDefinitionId,
        Guid? artifactDefinitionVersionId,
        string metadataJson,
        string provenanceJson)
    {
        if (
            !string.Equals(
                artifact.Name,
                name,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.Description,
                description,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.ArtifactType,
                artifactType,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.CollectionMethod,
                collectionMethod,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.SourceType,
                sourceType,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.SourceSystem,
                sourceSystem,
                StringComparison.Ordinal) ||
            artifact.ArtifactDefinitionId !=
                artifactDefinitionId ||
            artifact.ArtifactDefinitionVersionId !=
                artifactDefinitionVersionId ||
            !string.Equals(
                artifact.MetadataJson,
                metadataJson,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.ProvenanceJson,
                provenanceJson,
                StringComparison.Ordinal)
        )
        {
            throw Conflict(
                "artifact.library.operation_reused",
                "Origin operation identifier was already used for a different Artifact creation intent.");
        }
    }

    private void AddAudit(
        Guid targetOrganizationId,
        Guid? assessmentId,
        Guid artifactId,
        Guid? artifactVersionId,
        string eventType,
        DefinitionActorContext actor,
        object details,
        DateTime occurredAtUtc)
    {
        _db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .Add(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        eventType,

                    AssessmentId =
                        assessmentId,

                    ArtifactId =
                        artifactId,

                    ArtifactVersionId =
                        artifactVersionId,

                    UserId =
                        actor.UserId!.Value,

                    ActorOrganizationId =
                        actor.ActorOrganizationId!.Value,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        actor.AccessPath!,

                    Designation =
                        actor.Designation,

                    AccessGrantId =
                        actor.AccessGrantId,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            details),

                    OccurredAtUtc =
                        occurredAtUtc
                });
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException exception)
        {
            throw Conflict(
                "artifact.library.persistence_concurrency",
                "Artifact relationship state changed concurrently.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw Conflict(
                "artifact.library.persistence_conflict",
                "Artifact relationship state violated a persistence constraint.",
                exception);
        }
    }

    private static string NormalizeCollectionMethod(
        string? value)
    {
        var requested =
            Normalize(value) ??
            "Manual";

        var canonical =
            ArtifactCollectionMethods.All
                .FirstOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            requested,
                            StringComparison.OrdinalIgnoreCase));

        return canonical
            ??
            throw Validation(
                "artifact.library.collection_method_invalid",
                "Artifact collection method is invalid.");
    }

    private static string NormalizeJsonObject(
        string? value,
        string field)
    {
        var normalized =
            string.IsNullOrWhiteSpace(value)
                ? "{}"
                : value.Trim();

        try
        {
            using var document =
                JsonDocument.Parse(
                    normalized);

            if (
                document.RootElement.ValueKind !=
                    JsonValueKind.Object
            )
            {
                throw Validation(
                    "artifact.library.json_invalid",
                    $"{field} must be a JSON object.");
            }

            return JsonSerializer.Serialize(
                document.RootElement);
        }
        catch (
            JsonException exception)
        {
            throw new OrganizationArtifactTenantException(
                StatusCodes.Status400BadRequest,
                "artifact.library.json_invalid",
                $"{field} is not valid JSON.",
                exception);
        }
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value ==
                Guid.Empty ||
            !actor.ActorOrganizationId
                .HasValue ||
            actor.ActorOrganizationId
                .Value ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                actor.AccessPath)
        )
        {
            throw Forbidden(
                "artifact.library.actor_invalid",
                "Artifact operations require an attributed actor security context.");
        }

        if (
            string.Equals(
                actor.AccessPath,
                "ExternalGrant",
                StringComparison.OrdinalIgnoreCase)
        )
        {
            throw Forbidden(
                "artifact.library.external_grant_denied",
                "External grants cannot operate on the Organization Artifact Library.");
        }
    }

    private static void ValidateTargetOrganization(
        Guid targetOrganizationId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "artifact.library.target_required",
                "Target Organization identifier is required.");
        }
    }

    private static string NormalizeRequired(
        string? value,
        string code,
        string message)
    {
        return Normalize(value)
            ??
            throw Validation(
                code,
                message);
    }

    private static string? Normalize(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static void ValidateLength(
        string? value,
        int maximumLength,
        string field)
    {
        if (
            value is not null &&
            value.Length > maximumLength
        )
        {
            throw Validation(
                "artifact.library.value_too_long",
                $"{field} cannot exceed {maximumLength} characters.");
        }
    }

    private static OrganizationArtifactTenantException
        Validation(
            string code,
            string message)
    {
        return new OrganizationArtifactTenantException(
            StatusCodes.Status400BadRequest,
            code,
            message);
    }

    private static OrganizationArtifactTenantException
        Forbidden(
            string code,
            string message)
    {
        return new OrganizationArtifactTenantException(
            StatusCodes.Status403Forbidden,
            code,
            message);
    }

    private static OrganizationArtifactTenantException
        NotFound(
            string code,
            string message)
    {
        return new OrganizationArtifactTenantException(
            StatusCodes.Status404NotFound,
            code,
            message);
    }

    private static OrganizationArtifactTenantException
        Conflict(
            string code,
            string message,
            Exception? innerException = null)
    {
        return new OrganizationArtifactTenantException(
            StatusCodes.Status409Conflict,
            code,
            message,
            innerException);
    }
}
