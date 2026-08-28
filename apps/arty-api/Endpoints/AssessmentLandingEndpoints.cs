using System.Globalization;
using Arty.Api.Data;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Services;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class AssessmentLandingEndpoints
{
    private static readonly HashSet<string>
        AllowedSortFields =
            new(
                new[]
                {
                    "name",
                    "assessmentdate",
                    "status",
                    "framework",
                    "progress",
                    "readiness",
                    "score",
                    "updated"
                },
                StringComparer.OrdinalIgnoreCase);

    public static void MapAssessmentLandingEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/assessments/landing")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                GetLandingAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);

        group.MapGet(
                "/filter-options",
                GetFilterOptionsAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);
    }

    private static async Task<IResult>
        GetLandingAsync(
            Guid organizationId,
            HttpRequest request,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        if (
            !TryParseQuery(
                request,
                out var query,
                out var error)
        )
        {
            return Results.BadRequest(
                new
                {
                    error
                });
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new AssessmentLandingTenantService(
                db);

        var result =
            await service.GetAsync(
                query!,
                cancellationToken);

        var assignedUserIds =
            result.Items
                .SelectMany(
                    item =>
                        item.PrimaryAssignedResources)
                .Select(
                    resource =>
                        resource
                            .AssignedUserId
                            .ToString())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (assignedUserIds.Length == 0)
        {
            return Results.Ok(
                result);
        }

        var userRows =
            await controlDb.Users
                .AsNoTracking()
                .Where(
                    user =>
                        user.IsActive &&
                        assignedUserIds.Contains(
                            user.Id))
                .Select(
                    user =>
                        new
                        {
                            user.Id,
                            user.DisplayName
                        })
                .ToListAsync(
                    cancellationToken);

        var displayNames =
            userRows.ToDictionary(
                user =>
                    user.Id,
                user =>
                    user.DisplayName,
                StringComparer.OrdinalIgnoreCase);

        var items =
            result.Items
                .Select(
                    item =>
                        item with
                        {
                            PrimaryAssignedResources =
                                item
                                    .PrimaryAssignedResources
                                    .Select(
                                        resource =>
                                            resource with
                                            {
                                                DisplayName =
                                                    displayNames
                                                        .TryGetValue(
                                                            resource
                                                                .AssignedUserId
                                                                .ToString(),
                                                            out var displayName)
                                                        ? displayName
                                                        : null
                                            })
                                    .ToArray()
                        })
                .ToArray();

        return Results.Ok(
            result with
            {
                Items =
                    items
            });
    }
    private static async Task<IResult>
        GetFilterOptionsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new AssessmentLandingTenantService(
                db);

        return Results.Ok(
            await service
                .GetFilterOptionsAsync(
                    cancellationToken));
    }

    private static bool TryParseQuery(
        HttpRequest request,
        out AssessmentLandingQuery? query,
        out string? error)
    {
        query = null;
        error = null;

        var search =
            request.Query["search"]
                .ToString()
                .Trim();

        if (search.Length > 250)
        {
            error =
                "Search cannot exceed 250 characters.";

            return false;
        }

        var statuses =
            ParseStrings(
                request.Query["statuses"]
                    .ToString());

        if (statuses.Count > 25)
        {
            error =
                "No more than 25 statuses may be selected.";

            return false;
        }

        if (
            !TryParseGuids(
                request.Query["frameworkIds"]
                    .ToString(),
                "frameworkIds",
                out var frameworkIds,
                out error)
        )
        {
            return false;
        }

        if (
            !TryParseGuids(
                request.Query["serviceAgreementIds"]
                    .ToString(),
                "serviceAgreementIds",
                out var serviceAgreementIds,
                out error)
        )
        {
            return false;
        }

        if (
            !TryParseGuids(
                request.Query["technologyIds"]
                    .ToString(),
                "technologyIds",
                out var technologyIds,
                out error)
        )
        {
            return false;
        }

        if (
            frameworkIds.Count > 100 ||
            serviceAgreementIds.Count > 100 ||
            technologyIds.Count > 100
        )
        {
            error =
                "No filter dimension may contain more than 100 identifiers.";

            return false;
        }

        if (
            !TryParseDate(
                request.Query["assessmentDateFrom"]
                    .ToString(),
                "assessmentDateFrom",
                out var dateFrom,
                out error)
        )
        {
            return false;
        }

        if (
            !TryParseDate(
                request.Query["assessmentDateTo"]
                    .ToString(),
                "assessmentDateTo",
                out var dateTo,
                out error)
        )
        {
            return false;
        }

        if (
            dateFrom.HasValue &&
            dateTo.HasValue &&
            dateFrom.Value >
                dateTo.Value
        )
        {
            error =
                "assessmentDateFrom cannot be after assessmentDateTo.";

            return false;
        }

        var activeOnly = false;

        var activeOnlyRaw =
            request.Query["activeOnly"]
                .ToString();

        if (
            !string.IsNullOrWhiteSpace(
                activeOnlyRaw) &&
            !bool.TryParse(
                activeOnlyRaw,
                out activeOnly)
        )
        {
            error =
                "activeOnly must be true or false.";

            return false;
        }

        var sort =
            request.Query["sort"]
                .ToString()
                .Trim();

        if (
            string.IsNullOrWhiteSpace(
                sort)
        )
        {
            sort =
                "updated";
        }

        sort =
            sort.ToLowerInvariant();

        if (
            !AllowedSortFields.Contains(
                sort)
        )
        {
            error =
                $"Unsupported sort field '{sort}'.";

            return false;
        }

        var direction =
            request.Query["direction"]
                .ToString()
                .Trim()
                .ToLowerInvariant();

        if (
            string.IsNullOrWhiteSpace(
                direction)
        )
        {
            direction =
                "desc";
        }

        if (
            direction != "asc" &&
            direction != "desc"
        )
        {
            error =
                "direction must be asc or desc.";

            return false;
        }

        var page = 1;

        var pageRaw =
            request.Query["page"]
                .ToString();

        if (
            !string.IsNullOrWhiteSpace(
                pageRaw) &&
            (
                !int.TryParse(
                    pageRaw,
                    out page) ||
                page < 1
            )
        )
        {
            error =
                "page must be a positive integer.";

            return false;
        }

        var pageSize = 25;

        var pageSizeRaw =
            request.Query["pageSize"]
                .ToString();

        if (
            !string.IsNullOrWhiteSpace(
                pageSizeRaw) &&
            (
                !int.TryParse(
                    pageSizeRaw,
                    out pageSize) ||
                pageSize < 1 ||
                pageSize > 100
            )
        )
        {
            error =
                "pageSize must be between 1 and 100.";

            return false;
        }

        query =
            new AssessmentLandingQuery(
                string.IsNullOrWhiteSpace(
                    search)
                    ? null
                    : search,
                statuses,
                frameworkIds,
                serviceAgreementIds,
                technologyIds,
                dateFrom,
                dateTo,
                activeOnly,
                sort,
                direction,
                page,
                pageSize);

        return true;
    }

    private static IReadOnlyList<string>
        ParseStrings(
            string raw)
    {
        if (
            string.IsNullOrWhiteSpace(
                raw)
        )
        {
            return Array.Empty<string>();
        }

        return raw
            .Split(
                ',',
                StringSplitOptions
                    .RemoveEmptyEntries |
                StringSplitOptions
                    .TrimEntries)
            .Where(
                x =>
                    !string.IsNullOrWhiteSpace(
                        x))
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool TryParseGuids(
        string raw,
        string fieldName,
        out IReadOnlyList<Guid> values,
        out string? error)
    {
        values =
            Array.Empty<Guid>();

        error =
            null;

        var parts =
            ParseStrings(
                raw);

        if (parts.Count == 0)
        {
            return true;
        }

        var result =
            new List<Guid>(
                parts.Count);

        foreach (var part in parts)
        {
            if (
                !Guid.TryParse(
                    part,
                    out var id)
            )
            {
                error =
                    $"{fieldName} contains an invalid identifier.";

                return false;
            }

            if (!result.Contains(id))
            {
                result.Add(id);
            }
        }

        values =
            result;

        return true;
    }

    private static bool TryParseDate(
        string raw,
        string fieldName,
        out DateOnly? value,
        out string? error)
    {
        value =
            null;

        error =
            null;

        if (
            string.IsNullOrWhiteSpace(
                raw)
        )
        {
            return true;
        }

        if (
            !DateOnly.TryParseExact(
                raw,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed)
        )
        {
            error =
                $"{fieldName} must use yyyy-MM-dd.";

            return false;
        }

        value =
            parsed;

        return true;
    }
}