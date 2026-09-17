using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Findings;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class OrganizationInventoryEndpoints
{
    private const int DefaultPageSize = 50;
    private const int MaximumPageSize = 200;
    private const int MaximumSearchLength = 200;
    private const int MaximumFilterLength = 100;

    public static void MapOrganizationInventoryEndpoints(
        this WebApplication app)
    {
        app.MapGet(
                "/api/organizations/{organizationId:guid}/findings/inventory",
                GetFindingInventoryAsync)
            .RequirePermission(
                ArtyPermissions.Finding.View);

        app.MapGet(
                "/api/organizations/{organizationId:guid}/evidence/inventory",
                GetEvidenceInventoryAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);
    }

    private static async Task<IResult>
        GetFindingInventoryAsync(
            Guid organizationId,
            string? search,
            string? status,
            string? severity,
            bool? includeArchived,
            string? sortBy,
            string? sortDirection,
            int? page,
            int? pageSize,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var contextFailure =
            await ValidateTargetContextAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (contextFailure is not null)
        {
            return contextFailure;
        }

        var pagination =
            ValidatePagination(
                page,
                pageSize);

        if (pagination.Failure is not null)
        {
            return pagination.Failure;
        }

        var normalizedSearch =
            Normalize(search);

        if (normalizedSearch is not null &&
            normalizedSearch.Length >
                MaximumSearchLength)
        {
            return BadRequest(
                $"Search cannot exceed {MaximumSearchLength} characters.");
        }

        var normalizedSeverity =
            Normalize(severity);

        if (normalizedSeverity is not null &&
            normalizedSeverity.Length >
                MaximumFilterLength)
        {
            return BadRequest(
                $"Severity cannot exceed {MaximumFilterLength} characters.");
        }

        string? canonicalStatus = null;

        if (!string.IsNullOrWhiteSpace(status))
        {
            canonicalStatus =
                FindingLifecycleStates.All
                    .FirstOrDefault(
                        candidate =>
                            string.Equals(
                                candidate,
                                status.Trim(),
                                StringComparison.OrdinalIgnoreCase));

            if (canonicalStatus is null)
            {
                return BadRequest(
                    "Unknown finding status.");
            }
        }

        var normalizedSort =
            string.IsNullOrWhiteSpace(sortBy)
                ? "updated"
                : sortBy
                    .Trim()
                    .ToLowerInvariant();

        if (normalizedSort is not
            ("reference" or
             "title" or
             "assessment" or
             "severity" or
             "status" or
             "created" or
             "updated"))
        {
            return BadRequest(
                "Finding sortBy must be reference, title, assessment, severity, status, created, or updated.");
        }

        var direction =
            NormalizeSortDirection(
                sortDirection);

        if (direction is null)
        {
            return BadRequest(
                "sortDirection must be asc or desc.");
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var query =
            from finding in
                tenantDb
                    .Set<AssessmentFinding>()
                    .AsNoTracking()
            join assessmentCandidate in
                tenantDb
                    .Assessments
                    .AsNoTracking()
                on finding.AssessmentId
                equals (Guid?)assessmentCandidate.Id
                into findingAssessments
            from assessment in
                findingAssessments.DefaultIfEmpty()
            select new
            {
                finding.Id,
                finding.AssessmentId,
                AssessmentName =
                    assessment == null
                        ? null
                        : assessment.Name,
                finding.AssessmentFrameworkNodeId,
                finding.ReferenceCode,
                finding.FindingTypeKey,
                finding.Title,
                finding.SeverityKey,
                finding.LifecycleState,
                finding.SourceType,
                finding.CreatedAtUtc,
                finding.UpdatedAtUtc,
                finding.ResolvedAtUtc,
                finding.ClosedAtUtc,
                finding.IsArchived
            };

        if (includeArchived != true)
        {
            query =
                query.Where(
                    item =>
                        !item.IsArchived);
        }

        if (normalizedSearch is not null)
        {
            var searchValue =
                normalizedSearch.ToLowerInvariant();

            query =
                query.Where(
                    item =>
                        item.ReferenceCode
                            .ToLower()
                            .Contains(searchValue) ||
                        item.Title
                            .ToLower()
                            .Contains(searchValue) ||
                        item.FindingTypeKey
                            .ToLower()
                            .Contains(searchValue) ||
                        item.LifecycleState
                            .ToLower()
                            .Contains(searchValue) ||
                        (
                            item.AssessmentName != null &&
                            item.AssessmentName
                                .ToLower()
                                .Contains(searchValue)
                        ) ||
                        (
                            item.SeverityKey != null &&
                            item.SeverityKey
                                .ToLower()
                                .Contains(searchValue)
                        ));
        }

        if (canonicalStatus is not null)
        {
            query =
                query.Where(
                    item =>
                        item.LifecycleState ==
                            canonicalStatus);
        }

        if (normalizedSeverity is not null)
        {
            var severityValue =
                normalizedSeverity.ToLowerInvariant();

            query =
                query.Where(
                    item =>
                        item.SeverityKey != null &&
                        item.SeverityKey
                            .ToLower() ==
                            severityValue);
        }

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var descending =
            direction == "desc";

        query =
            normalizedSort switch
            {
                "reference" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.ReferenceCode)
                        .ThenByDescending(
                            item =>
                                item.Id),

                "reference" =>
                    query
                        .OrderBy(
                            item =>
                                item.ReferenceCode)
                        .ThenBy(
                            item =>
                                item.Id),

                "title" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.Title)
                        .ThenByDescending(
                            item =>
                                item.Id),

                "title" =>
                    query
                        .OrderBy(
                            item =>
                                item.Title)
                        .ThenBy(
                            item =>
                                item.Id),

                "assessment" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.AssessmentName)
                        .ThenByDescending(
                            item =>
                                item.ReferenceCode),

                "assessment" =>
                    query
                        .OrderBy(
                            item =>
                                item.AssessmentName)
                        .ThenBy(
                            item =>
                                item.ReferenceCode),

                "severity" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.SeverityKey)
                        .ThenByDescending(
                            item =>
                                item.ReferenceCode),

                "severity" =>
                    query
                        .OrderBy(
                            item =>
                                item.SeverityKey)
                        .ThenBy(
                            item =>
                                item.ReferenceCode),

                "status" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.LifecycleState)
                        .ThenByDescending(
                            item =>
                                item.ReferenceCode),

                "status" =>
                    query
                        .OrderBy(
                            item =>
                                item.LifecycleState)
                        .ThenBy(
                            item =>
                                item.ReferenceCode),

                "created" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.CreatedAtUtc)
                        .ThenByDescending(
                            item =>
                                item.Id),

                "created" =>
                    query
                        .OrderBy(
                            item =>
                                item.CreatedAtUtc)
                        .ThenBy(
                            item =>
                                item.Id),

                "updated" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.UpdatedAtUtc ??
                                item.CreatedAtUtc)
                        .ThenByDescending(
                            item =>
                                item.Id),

                _ =>
                    query
                        .OrderBy(
                            item =>
                                item.UpdatedAtUtc ??
                                item.CreatedAtUtc)
                        .ThenBy(
                            item =>
                                item.Id)
            };

        var rows =
            await query
                .Skip(
                    (pagination.Page - 1) *
                    pagination.PageSize)
                .Take(
                    pagination.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            rows
                .Select(
                    item =>
                        new FindingInventoryItem(
                            item.Id,
                            item.AssessmentId,
                            item.AssessmentName,
                            item.AssessmentFrameworkNodeId,
                            item.ReferenceCode,
                            item.FindingTypeKey,
                            item.Title,
                            item.SeverityKey,
                            item.LifecycleState,
                            item.SourceType,
                            item.CreatedAtUtc,
                            item.UpdatedAtUtc,
                            item.ResolvedAtUtc,
                            item.ClosedAtUtc,
                            item.IsArchived))
                .ToArray();

        return Results.Ok(
            new FindingInventoryResponse(
                organizationId,
                items,
                totalCount,
                pagination.Page,
                pagination.PageSize));
    }

    private static async Task<IResult>
        GetEvidenceInventoryAsync(
            Guid organizationId,
            string? search,
            string? status,
            string? freshness,
            bool? includeArchived,
            string? sortBy,
            string? sortDirection,
            int? page,
            int? pageSize,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var contextFailure =
            await ValidateTargetContextAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (contextFailure is not null)
        {
            return contextFailure;
        }

        var pagination =
            ValidatePagination(
                page,
                pageSize);

        if (pagination.Failure is not null)
        {
            return pagination.Failure;
        }

        var normalizedSearch =
            Normalize(search);

        if (normalizedSearch is not null &&
            normalizedSearch.Length >
                MaximumSearchLength)
        {
            return BadRequest(
                $"Search cannot exceed {MaximumSearchLength} characters.");
        }

        string? canonicalStatus = null;

        if (!string.IsNullOrWhiteSpace(status))
        {
            canonicalStatus =
                ArtifactLifecycleStates.All
                    .FirstOrDefault(
                        candidate =>
                            string.Equals(
                                candidate,
                                status.Trim(),
                                StringComparison.OrdinalIgnoreCase));

            if (canonicalStatus is null)
            {
                return BadRequest(
                    "Unknown evidence status.");
            }
        }

        var normalizedFreshness =
            Normalize(freshness)?
                .ToLowerInvariant();

        if (normalizedFreshness is not null &&
            normalizedFreshness is not
                ("fresh" or
                 "stale" or
                 "expired" or
                 "unknown"))
        {
            return BadRequest(
                "freshness must be fresh, stale, expired, or unknown.");
        }

        var normalizedSort =
            string.IsNullOrWhiteSpace(sortBy)
                ? "updated"
                : sortBy
                    .Trim()
                    .ToLowerInvariant();

        if (normalizedSort is not
            ("name" or
             "assessment" or
             "status" or
             "created" or
             "updated" or
             "expires"))
        {
            return BadRequest(
                "Evidence sortBy must be name, assessment, status, created, updated, or expires.");
        }

        var direction =
            NormalizeSortDirection(
                sortDirection);

        if (direction is null)
        {
            return BadRequest(
                "sortDirection must be asc or desc.");
        }

        var nowUtc =
            DateTime.UtcNow;

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var query =
            from artifact in
                tenantDb
                    .Set<Artifact>()
                    .AsNoTracking()
            join assessment in
                tenantDb
                    .Assessments
                    .AsNoTracking()
                on artifact.AssessmentId
                equals assessment.Id
            join version in
                tenantDb
                    .Set<ArtifactVersion>()
                    .AsNoTracking()
                on artifact.CurrentVersionId
                equals (Guid?)version.Id
                into currentVersions
            from currentVersion in
                currentVersions.DefaultIfEmpty()
            select new
            {
                artifact.Id,
                AssessmentId = assessment.Id,
                AssessmentName =
                    assessment.Name,
                artifact.Name,
                artifact.Status,
                artifact.IsDeleted,
                artifact.IsArchived,
                artifact.CurrentVersionId,
                artifact.CurrentFinalizedVersionId,
                ArtifactCreatedAtUtc =
                    artifact.CreatedAtUtc,
                ArtifactUpdatedAtUtc =
                    artifact.UpdatedAtUtc,

                VersionId =
                    artifact.CurrentVersionId,

                VersionNumber =
                    currentVersion == null
                        ? (int?)null
                        : currentVersion.VersionNumber,

                FileName =
                    currentVersion == null
                        ? null
                        : currentVersion.FileName,

                ContentType =
                    currentVersion == null
                        ? null
                        : currentVersion.ContentType,

                FileSizeBytes =
                    currentVersion == null
                        ? (long?)null
                        : currentVersion.FileSizeBytes,

                Sha256Hash =
                    currentVersion == null
                        ? null
                        : currentVersion.Sha256Hash,

                VersionLifecycleState =
                    currentVersion == null
                        ? null
                        : currentVersion.LifecycleState,

                StorageState =
                    currentVersion == null
                        ? null
                        : currentVersion.StorageState,

                EvidenceObservedAtUtc =
                    currentVersion == null
                        ? null
                        : currentVersion.EvidenceObservedAtUtc,

                FreshUntilUtc =
                    currentVersion == null
                        ? null
                        : currentVersion.FreshUntilUtc,

                ExpiresAtUtc =
                    currentVersion == null
                        ? null
                        : currentVersion.ExpiresAtUtc,

                CurrentVersionCreatedAtUtc =
                    currentVersion == null
                        ? (DateTime?)null
                        : currentVersion.CreatedAtUtc
            };

        /*
         * Tombstoned evidence never participates in the normal
         * inventory. Archive visibility is independently
         * controlled by includeArchived.
         */
        query =
            query.Where(
                item =>
                    !item.IsDeleted);

        if (includeArchived != true)
        {
            query =
                query.Where(
                    item =>
                        !item.IsArchived);
        }

        if (normalizedSearch is not null)
        {
            var searchValue =
                normalizedSearch.ToLowerInvariant();

            query =
                query.Where(
                    item =>
                        item.Name
                            .ToLower()
                            .Contains(searchValue) ||
                        item.Status
                            .ToLower()
                            .Contains(searchValue) ||
                        item.AssessmentName
                            .ToLower()
                            .Contains(searchValue) ||
                        (
                            item.FileName != null &&
                            item.FileName
                                .ToLower()
                                .Contains(searchValue)
                        ));
        }

        if (canonicalStatus is not null)
        {
            query =
                query.Where(
                    item =>
                        item.Status ==
                            canonicalStatus);
        }

        if (normalizedFreshness is not null)
        {
            query =
                normalizedFreshness switch
                {
                    "expired" =>
                        query.Where(
                            item =>
                                item.VersionId.HasValue &&
                                item.ExpiresAtUtc.HasValue &&
                                item.ExpiresAtUtc.Value <=
                                    nowUtc),

                    "stale" =>
                        query.Where(
                            item =>
                                item.VersionId.HasValue &&
                                item.FreshUntilUtc.HasValue &&
                                item.FreshUntilUtc.Value <=
                                    nowUtc &&
                                (
                                    !item.ExpiresAtUtc.HasValue ||
                                    item.ExpiresAtUtc.Value >
                                        nowUtc
                                )),

                    "fresh" =>
                        query.Where(
                            item =>
                                item.VersionId.HasValue &&
                                (
                                    !item.ExpiresAtUtc.HasValue ||
                                    item.ExpiresAtUtc.Value >
                                        nowUtc
                                ) &&
                                (
                                    !item.FreshUntilUtc.HasValue ||
                                    item.FreshUntilUtc.Value >
                                        nowUtc
                                ) &&
                                (
                                    item.EvidenceObservedAtUtc.HasValue ||
                                    item.FreshUntilUtc.HasValue
                                )),

                    _ =>
                        query.Where(
                            item =>
                                !item.VersionId.HasValue ||
                                (
                                    !item.EvidenceObservedAtUtc.HasValue &&
                                    !item.FreshUntilUtc.HasValue &&
                                    (
                                        !item.ExpiresAtUtc.HasValue ||
                                        item.ExpiresAtUtc.Value >
                                            nowUtc
                                    )
                                ))
                };
        }

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var descending =
            direction == "desc";

        query =
            normalizedSort switch
            {
                "name" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.Name)
                        .ThenByDescending(
                            item =>
                                item.Id),

                "name" =>
                    query
                        .OrderBy(
                            item =>
                                item.Name)
                        .ThenBy(
                            item =>
                                item.Id),

                "assessment" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.AssessmentName)
                        .ThenByDescending(
                            item =>
                                item.Name),

                "assessment" =>
                    query
                        .OrderBy(
                            item =>
                                item.AssessmentName)
                        .ThenBy(
                            item =>
                                item.Name),

                "status" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.Status)
                        .ThenByDescending(
                            item =>
                                item.Name),

                "status" =>
                    query
                        .OrderBy(
                            item =>
                                item.Status)
                        .ThenBy(
                            item =>
                                item.Name),

                "created" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.ArtifactCreatedAtUtc)
                        .ThenByDescending(
                            item =>
                                item.Id),

                "created" =>
                    query
                        .OrderBy(
                            item =>
                                item.ArtifactCreatedAtUtc)
                        .ThenBy(
                            item =>
                                item.Id),

                "expires" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.ExpiresAtUtc)
                        .ThenByDescending(
                            item =>
                                item.Name),

                "expires" =>
                    query
                        .OrderBy(
                            item =>
                                item.ExpiresAtUtc)
                        .ThenBy(
                            item =>
                                item.Name),

                "updated" when descending =>
                    query
                        .OrderByDescending(
                            item =>
                                item.ArtifactUpdatedAtUtc ??
                                item.ArtifactCreatedAtUtc)
                        .ThenByDescending(
                            item =>
                                item.Id),

                _ =>
                    query
                        .OrderBy(
                            item =>
                                item.ArtifactUpdatedAtUtc ??
                                item.ArtifactCreatedAtUtc)
                        .ThenBy(
                            item =>
                                item.Id)
            };

        var rows =
            await query
                .Skip(
                    (pagination.Page - 1) *
                    pagination.PageSize)
                .Take(
                    pagination.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            rows
                .Select(
                    item =>
                        new EvidenceInventoryItem(
                            item.Id,
                            item.AssessmentId,
                            item.AssessmentName,
                            item.Name,
                            item.Status,
                            item.IsDeleted,
                            item.IsArchived,
                            item.CurrentVersionId,
                            item.CurrentFinalizedVersionId,
                            item.VersionNumber,
                            item.FileName,
                            item.ContentType,
                            item.FileSizeBytes,
                            item.Sha256Hash,
                            item.VersionLifecycleState,
                            item.StorageState,
                            EvaluateFreshness(
                                item.VersionId,
                                item.EvidenceObservedAtUtc,
                                item.FreshUntilUtc,
                                item.ExpiresAtUtc,
                                nowUtc),
                            item.EvidenceObservedAtUtc,
                            item.FreshUntilUtc,
                            item.ExpiresAtUtc,
                            item.CurrentVersionCreatedAtUtc,
                            item.ArtifactCreatedAtUtc,
                            item.ArtifactUpdatedAtUtc))
                .ToArray();

        return Results.Ok(
            new EvidenceInventoryResponse(
                organizationId,
                items,
                totalCount,
                pagination.Page,
                pagination.PageSize));
    }

    private static async Task<IResult?>
        ValidateTargetContextAsync(
            Guid organizationId,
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
            return Results.Forbid();
        }

        return null;
    }

    private static PaginationValidation
        ValidatePagination(
            int? page,
            int? pageSize)
    {
        var resolvedPage =
            page ?? 1;

        var resolvedPageSize =
            pageSize ?? DefaultPageSize;

        if (resolvedPage < 1)
        {
            return new PaginationValidation(
                resolvedPage,
                resolvedPageSize,
                BadRequest(
                    "page must be greater than or equal to 1."));
        }

        if (resolvedPageSize < 1 ||
            resolvedPageSize >
                MaximumPageSize)
        {
            return new PaginationValidation(
                resolvedPage,
                resolvedPageSize,
                BadRequest(
                    $"pageSize must be between 1 and {MaximumPageSize}."));
        }

        return new PaginationValidation(
            resolvedPage,
            resolvedPageSize,
            null);
    }

    private static string?
        NormalizeSortDirection(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "desc";
        }

        var normalized =
            value
                .Trim()
                .ToLowerInvariant();

        return normalized is
            ("asc" or "desc")
                ? normalized
                : null;
    }

    private static string EvaluateFreshness(
        Guid? versionId,
        DateTime? evidenceObservedAtUtc,
        DateTime? freshUntilUtc,
        DateTime? expiresAtUtc,
        DateTime nowUtc)
    {
        if (!versionId.HasValue)
        {
            return ArtifactFreshnessStates.Unknown;
        }

        if (expiresAtUtc.HasValue &&
            expiresAtUtc.Value <= nowUtc)
        {
            return ArtifactFreshnessStates.Expired;
        }

        if (freshUntilUtc.HasValue &&
            freshUntilUtc.Value <= nowUtc)
        {
            return ArtifactFreshnessStates.Stale;
        }

        if (evidenceObservedAtUtc.HasValue ||
            freshUntilUtc.HasValue)
        {
            return ArtifactFreshnessStates.Fresh;
        }

        return ArtifactFreshnessStates.Unknown;
    }

    private static string? Normalize(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static IResult BadRequest(
        string message)
    {
        return Results.BadRequest(
            new
            {
                error = message
            });
    }

    private sealed record PaginationValidation(
        int Page,
        int PageSize,
        IResult? Failure);
}

public sealed record FindingInventoryResponse(
    Guid OrganizationId,
    IReadOnlyList<FindingInventoryItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record FindingInventoryItem(
    Guid Id,
    Guid? AssessmentId,
    string? AssessmentName,
    Guid? AssessmentFrameworkNodeId,
    string ReferenceCode,
    string FindingTypeKey,
    string Title,
    string? SeverityKey,
    string LifecycleState,
    string? SourceType,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    DateTime? ResolvedAtUtc,
    DateTime? ClosedAtUtc,
    bool IsArchived);

public sealed record EvidenceInventoryResponse(
    Guid OrganizationId,
    IReadOnlyList<EvidenceInventoryItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record EvidenceInventoryItem(
    Guid Id,
    Guid AssessmentId,
    string AssessmentName,
    string Name,
    string Status,
    bool IsDeleted,
    bool IsArchived,
    Guid? CurrentVersionId,
    Guid? CurrentFinalizedVersionId,
    int? VersionNumber,
    string? FileName,
    string? ContentType,
    long? FileSizeBytes,
    string? Sha256Hash,
    string? LifecycleState,
    string? StorageState,
    string FreshnessState,
    DateTime? EvidenceObservedAtUtc,
    DateTime? FreshUntilUtc,
    DateTime? ExpiresAtUtc,
    DateTime? CurrentVersionCreatedAtUtc,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
