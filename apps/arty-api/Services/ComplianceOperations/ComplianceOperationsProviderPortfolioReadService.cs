using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record ComplianceOperationsProviderPortfolioQuery(
    string? Search = null,
    int Page = 1,
    int PageSize = 50);

public sealed record
    ComplianceOperationsProviderPortfolioAccessGrant(
        Guid AccessGrantId,
        Guid RelationshipId,
        Guid RoleId,
        string RoleName,
        string AccessPath,
        string? Designation,
        DateTime EffectiveFromUtc,
        DateTime? ExpiresAtUtc,
        IReadOnlyList<string>
            ComplianceOperationsPermissions);

public sealed record
    ComplianceOperationsProviderPortfolioOrganization(
        Guid TargetOrganizationId,
        string TargetOrganizationName,
        string TargetOrganizationSlug,
        IReadOnlyList<
            ComplianceOperationsProviderPortfolioAccessGrant>
            Accesses);

public sealed record
    ComplianceOperationsProviderPortfolioSummary(
        int ManagedOrganizations,
        int ActiveProviderAccessGrants,
        int AccessGrantsExpiringWithinThirtyDays);

public sealed record
    ComplianceOperationsProviderPortfolioResponse(
        Guid ProviderOrganizationId,
        string ProviderOrganizationName,
        string ProviderOrganizationSlug,
        ComplianceOperationsProviderPortfolioSummary Summary,
        IReadOnlyList<
            ComplianceOperationsProviderPortfolioOrganization>
            Organizations,
        int Page,
        int PageSize,
        int TotalCount,
        DateTime EvaluatedAtUtc);

public sealed class
    ComplianceOperationsProviderPortfolioReadException
    : Exception
{
    public ComplianceOperationsProviderPortfolioReadException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

/*
 * Pure control-plane rules shared by the production projection and
 * deterministic unit tests.
 *
 * No rule below queries a tenant database or mutates relationship/grant
 * state. Current actor/provider authorization is established separately by
 * ComplianceOperationsAccessService before these rows are evaluated.
 */
public static class ComplianceOperationsProviderPortfolioRules
{
    private static readonly IReadOnlySet<string>
        CompliancePermissionKeys =
            ComplianceOperationsPermissionCatalog
                .Definitions
                .Select(
                    value =>
                        value.Key)
                .ToHashSet(
                    StringComparer.Ordinal);

    public static bool IsCurrentProviderDelegation(
        ThirdPartyAccessGrant grant,
        Guid providerOrganizationId,
        string userId,
        DateTime evaluatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(
            grant);

        if (
            providerOrganizationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        if (
            !string.Equals(
                grant.UserId,
                userId,
                StringComparison.Ordinal) ||
            grant.ActorOrganizationId !=
                providerOrganizationId ||
            grant.AccessPath !=
                AccessPath.ProviderDelegated ||
            grant.AssessmentId.HasValue ||
            !grant.IsActive ||
            grant.RevokedAtUtc.HasValue ||
            grant.EffectiveFromUtc >
                evaluatedAtUtc ||
            (
                grant.ExpiresAtUtc.HasValue &&
                grant.ExpiresAtUtc.Value <=
                    evaluatedAtUtc
            ))
        {
            return false;
        }

        if (
            grant.TargetOrganization is null ||
            !grant.TargetOrganization.IsActive ||
            grant.ActorOrganization is null ||
            grant.ActorOrganization.Id !=
                providerOrganizationId ||
            !grant.ActorOrganization.IsActive)
        {
            return false;
        }

        var relationship =
            grant.OrganizationRelationship;

        if (
            relationship is null ||
            !grant.OrganizationRelationshipId.HasValue ||
            relationship.Id !=
                grant.OrganizationRelationshipId.Value ||
            !relationship.IsActive ||
            relationship.RevokedAtUtc.HasValue ||
            relationship.EffectiveFromUtc >
                evaluatedAtUtc ||
            (
                relationship.ExpiresAtUtc.HasValue &&
                relationship.ExpiresAtUtc.Value <=
                    evaluatedAtUtc
            ) ||
            relationship.RelationshipType !=
                OrganizationRelationshipType.ProviderClient ||
            relationship.SourceOrganizationId !=
                providerOrganizationId ||
            relationship.TargetOrganizationId !=
                grant.TargetOrganizationId)
        {
            return false;
        }

        if (grant.Role is null)
        {
            return false;
        }

        var effective =
            AccessPermissionPolicy.Apply(
                grant.AccessPath,
                grant.Designation,
                grant.Role.RolePermissions
                    .Where(
                        value =>
                            value.Permission is not null)
                    .Select(
                        value =>
                            value.Permission.Name));

        return
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    effective,
                    P.Workspace.View);
    }

    public static IReadOnlyList<string>
        EffectiveComplianceOperationsPermissions(
            ThirdPartyAccessGrant grant)
    {
        ArgumentNullException.ThrowIfNull(
            grant);

        if (grant.Role is null)
        {
            return Array.Empty<string>();
        }

        return AccessPermissionPolicy
            .Apply(
                grant.AccessPath,
                grant.Designation,
                grant.Role.RolePermissions
                    .Where(
                        value =>
                            value.Permission is not null)
                    .Select(
                        value =>
                            value.Permission.Name))
            .Where(
                CompliancePermissionKeys.Contains)
            .OrderBy(
                value =>
                    value,
                StringComparer.Ordinal)
            .ToArray();
    }
}

public sealed class
    ComplianceOperationsProviderPortfolioReadService
{
    private readonly ArtyDbContext
        _controlDb;

    private readonly ComplianceOperationsAccessService
        _access;

    public ComplianceOperationsProviderPortfolioReadService(
        ArtyDbContext controlDb,
        ComplianceOperationsAccessService access)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _access =
            access ??
            throw new ArgumentNullException(
                nameof(access));
    }

    public async Task<
        ComplianceOperationsProviderPortfolioResponse>
        GetAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsProviderPortfolioQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            target);

        ArgumentNullException.ThrowIfNull(
            query);

        /*
         * Canonical live control-plane authorization is deliberately the
         * first external-data operation. Target policy additionally
         * guarantees that ViewPortfolio is valid only for ProviderSelf.
         */
        var access =
            await _access.RequireAsync(
                target,
                P.Workspace.ViewPortfolio,
                cancellationToken);

        var normalized =
            Normalize(
                query);

        var evaluatedAtUtc =
            DateTime.UtcNow;

        var provider =
            await _controlDb
                .Organizations
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            target.Id &&
                        value.IsActive,
                    cancellationToken)
            ??
            throw new InvalidOperationException(
                "The authorized provider Organization could not be resolved.");

        var userId =
            access.SecurityContext
                .UserId
                .ToString(
                    "D");

        /*
         * This is intentionally a control-plane query only.
         *
         * Candidate restriction is applied in SQL. Canonical lifecycle,
         * relationship-shape and effective-permission rules are then applied
         * by ComplianceOperationsProviderPortfolioRules after all required
         * navigations have been loaded.
         *
         * No client tenant database is opened by this projection.
         */
        var candidates =
            await _controlDb
                .ThirdPartyAccessGrants
                .AsNoTracking()
                .Include(
                    value =>
                        value.TargetOrganization)
                .Include(
                    value =>
                        value.ActorOrganization)
                .Include(
                    value =>
                        value.OrganizationRelationship)
                .Include(
                    value =>
                        value.Role)
                    .ThenInclude(
                        value =>
                            value.RolePermissions)
                    .ThenInclude(
                        value =>
                            value.Permission)
                .Where(
                    value =>
                        value.UserId ==
                            userId &&
                        value.ActorOrganizationId ==
                            target.Id &&
                        value.AccessPath ==
                            AccessPath.ProviderDelegated &&
                        !value.AssessmentId.HasValue)
                .OrderBy(
                    value =>
                        value.TargetOrganization.Name)
                .ThenBy(
                    value =>
                        value.Role.Name)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var current =
            candidates
                .Where(
                    value =>
                        ComplianceOperationsProviderPortfolioRules
                            .IsCurrentProviderDelegation(
                                value,
                                target.Id,
                                userId,
                                evaluatedAtUtc))
                .ToArray();

        var projected =
            current
                .Select(
                    value =>
                        new
                        {
                            Grant =
                                value,

                            Access =
                                new
                                    ComplianceOperationsProviderPortfolioAccessGrant(
                                        value.Id,
                                        value.OrganizationRelationshipId!.Value,
                                        value.RoleId,
                                        value.Role.Name,
                                        value.AccessPath.ToString(),
                                        value.Designation?.ToString(),
                                        value.EffectiveFromUtc,
                                        value.ExpiresAtUtc,
                                        ComplianceOperationsProviderPortfolioRules
                                            .EffectiveComplianceOperationsPermissions(
                                                value))
                        })
                .ToArray();

        var allOrganizations =
            projected
                .GroupBy(
                    value =>
                        value.Grant.TargetOrganizationId)
                .Select(
                    group =>
                    {
                        var first =
                            group.First();

                        return new
                            ComplianceOperationsProviderPortfolioOrganization(
                                first.Grant.TargetOrganizationId,
                                first.Grant.TargetOrganization.Name,
                                first.Grant.TargetOrganization.Slug,
                                group
                                    .Select(
                                        value =>
                                            value.Access)
                                    .OrderBy(
                                        value =>
                                            value.RoleName,
                                        StringComparer.Ordinal)
                                    .ThenBy(
                                        value =>
                                            value.AccessGrantId)
                                    .ToArray());
                    })
                .OrderBy(
                    value =>
                        value.TargetOrganizationName,
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(
                    value =>
                        value.TargetOrganizationId)
                .ToArray();

        var filtered =
            normalized.Search is null
                ? allOrganizations
                : allOrganizations
                    .Where(
                        value =>
                            value.TargetOrganizationName.Contains(
                                normalized.Search,
                                StringComparison.OrdinalIgnoreCase) ||
                            value.TargetOrganizationSlug.Contains(
                                normalized.Search,
                                StringComparison.OrdinalIgnoreCase))
                    .ToArray();

        int skip;

        try
        {
            skip =
                checked(
                    (normalized.Page - 1) *
                    normalized.PageSize);
        }
        catch (OverflowException)
        {
            throw Invalid(
                "compliance.provider_portfolio.page_invalid",
                "Provider portfolio page offset exceeds the supported range.");
        }

        var page =
            filtered
                .Skip(
                    skip)
                .Take(
                    normalized.PageSize)
                .ToArray();

        var expirationWindow =
            evaluatedAtUtc
                .AddDays(
                    30);

        return new(
            provider.Id,
            provider.Name,
            provider.Slug,
            new(
                allOrganizations.Length,
                projected.Length,
                projected.Count(
                    value =>
                        value.Grant.ExpiresAtUtc.HasValue &&
                        value.Grant.ExpiresAtUtc.Value <=
                            expirationWindow)),
            page,
            normalized.Page,
            normalized.PageSize,
            filtered.Length,
            evaluatedAtUtc);
    }

    private static NormalizedQuery Normalize(
        ComplianceOperationsProviderPortfolioQuery query)
    {
        if (query.Page < 1)
        {
            throw Invalid(
                "compliance.provider_portfolio.page_invalid",
                "Provider portfolio page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw Invalid(
                "compliance.provider_portfolio.page_size_invalid",
                "Provider portfolio pageSize must be between 1 and 200.");
        }

        string? search =
            null;

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            search =
                query.Search.Trim();

            if (search.Length > 200)
            {
                throw Invalid(
                    "compliance.provider_portfolio.search_invalid",
                    "Provider portfolio search exceeds the supported length.");
            }
        }

        return new(
            search,
            query.Page,
            query.PageSize);
    }

    private static
        ComplianceOperationsProviderPortfolioReadException
        Invalid(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private sealed record NormalizedQuery(
        string? Search,
        int Page,
        int PageSize);
}