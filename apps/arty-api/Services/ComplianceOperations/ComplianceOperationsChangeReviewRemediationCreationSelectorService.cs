using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

/*
 * STEP240OBR34EEBB1_GOVERNED_CREATION_OPTIONS
 *
 * This service is the server-owned selector authority for Change Review
 * remediation creation.
 *
 * It deliberately does not reuse the Settings principal selector:
 * Settings selectors are section-scoped configuration surfaces, while
 * remediation ownership is canonical Work / POA&M data.
 *
 * User IDs are Arty control-plane user IDs resolved through active
 * OrganizationMembership records. Tenant Compliance inventory IDs are
 * never accepted as owner identities.
 */
public static class
    ComplianceOperationsRemediationCreationOptionKinds
{
    public const string Assessment =
        "Assessment";

    public const string User =
        "User";

    public const string ResourceRole =
        "ResourceRole";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            [
                Assessment,
                User,
                ResourceRole
            ],
            StringComparer.Ordinal);
}

public sealed record
    ComplianceOperationsRemediationCreationOption(
        string Kind,
        Guid Id,
        string DisplayName,
        string? Detail,
        Guid? OrganizationId,
        string? OrganizationName);

public sealed record
    ComplianceOperationsRemediationCreationOptionsResponse(
        Guid ChangeReviewId,
        string CategoryKey,
        string OptionKind,
        IReadOnlyList<string> CreatableKinds,
        IReadOnlyList<
            ComplianceOperationsRemediationCreationOption>
            Items);

public sealed class
    ComplianceOperationsChangeReviewRemediationCreationSelectorService
{
    private const int MaximumSearchLength =
        200;

    private const int MaximumTake =
        50;

    private readonly ArtyDbContext
        _controlDb;

    private readonly ICurrentSecurityContext
        _securityContext;

    public
        ComplianceOperationsChangeReviewRemediationCreationSelectorService(
            ArtyDbContext controlDb,
            ICurrentSecurityContext securityContext)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<
        ComplianceOperationsRemediationCreationOptionsResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid changeReviewId,
            string optionKind,
            string? search,
            int take = 25,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            targetOrganizationId ==
                Guid.Empty ||
            changeReviewId ==
                Guid.Empty)
        {
            throw Validation(
                "change-review.remediation-creation-options.identity-invalid",
                "A valid target Organization and Change Review are required.");
        }

        var normalizedKind =
            optionKind?.Trim() ??
            string.Empty;

        if (
            !ComplianceOperationsRemediationCreationOptionKinds
                .All
                .Contains(
                    normalizedKind))
        {
            throw Validation(
                "change-review.remediation-creation-options.kind-invalid",
                "The remediation creation option kind is invalid.");
        }

        if (
            take < 1 ||
            take > MaximumTake)
        {
            throw Validation(
                "change-review.remediation-creation-options.take-invalid",
                $"Remediation creation option take must be between 1 and {MaximumTake}.");
        }

        var normalizedSearch =
            string.IsNullOrWhiteSpace(
                search)
                ? null
                : search.Trim();

        if (
            normalizedSearch?.Length >
                MaximumSearchLength)
        {
            throw Validation(
                "change-review.remediation-creation-options.search-invalid",
                $"Remediation creation option search cannot exceed {MaximumSearchLength} characters.");
        }

        var authorized =
            await RequireReviewAsync(
                db,
                targetOrganizationId,
                changeReviewId,
                cancellationToken);

        RequireOptionKindAuthority(
            authorized.CreatableKinds,
            normalizedKind);

        IReadOnlyList<
            ComplianceOperationsRemediationCreationOption>
            items =
                normalizedKind switch
                {
                    ComplianceOperationsRemediationCreationOptionKinds
                        .Assessment =>
                        await ListAssessmentsAsync(
                            db,
                            normalizedSearch,
                            take,
                            cancellationToken),

                    ComplianceOperationsRemediationCreationOptionKinds
                        .User =>
                        await ListUsersAsync(
                            authorized.Current,
                            targetOrganizationId,
                            normalizedSearch,
                            take,
                            cancellationToken),

                    ComplianceOperationsRemediationCreationOptionKinds
                        .ResourceRole =>
                        await ListResourceRolesAsync(
                            db,
                            normalizedSearch,
                            take,
                            cancellationToken),

                    _ =>
                        Array.Empty<
                            ComplianceOperationsRemediationCreationOption>()
                };

        return new(
            authorized.Review.Id,
            authorized.Review.CategoryKey,
            normalizedKind,
            authorized.CreatableKinds,
            items);
    }

    /*
     * The mutation endpoint calls this method independently of the GUI.
     * Therefore a manually crafted request cannot persist an arbitrary
     * user GUID as a Task owner or POA&M responsible user.
     */
    public async Task RequireAssignableUserAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid changeReviewId,
        string remediationKind,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (!userId.HasValue)
        {
            return;
        }

        if (
            userId.Value ==
                Guid.Empty)
        {
            throw Validation(
                "change-review.remediation.assignment-user-invalid",
                "A remediation assignment user identifier cannot be empty.");
        }

        if (
            !string.Equals(
                remediationKind,
                ComplianceOperationsLinkedWorkKinds
                    .Task,
                StringComparison.Ordinal) &&
            !string.Equals(
                remediationKind,
                ComplianceOperationsLinkedWorkKinds
                    .Poam,
                StringComparison.Ordinal))
        {
            throw Validation(
                "change-review.remediation.assignment-kind-invalid",
                "User assignment is supported only for Task or POA&M remediation.");
        }

        var authorized =
            await RequireReviewAsync(
                db,
                targetOrganizationId,
                changeReviewId,
                cancellationToken);

        if (
            !authorized.CreatableKinds.Contains(
                remediationKind,
                StringComparer.Ordinal))
        {
            throw Forbidden(
                "change-review.remediation.assignment-kind-denied",
                "The active security context is not authorized to create the selected remediation kind.");
        }

        var allowedOrganizationIds =
            AllowedUserOrganizationIds(
                authorized.Current,
                targetOrganizationId);

        var userKey =
            userId.Value
                .ToString("D")
                .ToLowerInvariant();

        var exists =
            await _controlDb
                .OrganizationMemberships
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        allowedOrganizationIds.Contains(
                            value.OrganizationId) &&
                        value.Organization.IsActive &&
                        value.User.IsActive &&
                        value.UserId.ToLower() ==
                            userKey,
                    cancellationToken);

        if (!exists)
        {
            throw Forbidden(
                "change-review.remediation.assignment-user-denied",
                "The selected remediation assignment user is not an active authorized Organization member.");
        }
    }

    private async Task<AuthorizedReview>
        RequireReviewAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid changeReviewId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status401Unauthorized,
                    "change-review.security.context-required",
                    "An active security context is required.");
        }

        var target =
            new ComplianceOperationsTarget(
                ComplianceOperationsTarget.Organization,
                targetOrganizationId);

        if (
            !ComplianceOperationsTargetPolicy
                .CanOperate(
                    current,
                    target,
                    current.Permissions,
                    P.ChangeReviews.Decline))
        {
            throw Forbidden(
                "change-review.security.target-denied",
                "The active security context is not authorized for this Change Review operation.");
        }

        var review =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            changeReviewId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "change-review.not-found",
                    "The Change Review was not found.");

        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    current.Permissions,
                    P.ChangeReviews.Decline,
                    review.CategoryKey))
        {
            throw Forbidden(
                "change-review.security.subject-denied",
                "The active security context is not authorized to decline Change Reviews for this subject area.");
        }

        if (
            !string.Equals(
                review.Status,
                ComplianceOperationsChangeReviewStatuses
                    .Pending,
                StringComparison.Ordinal))
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status409Conflict,
                    "change-review.remediation-creation-options.review-not-pending",
                    "Remediation creation options are available only while the Change Review is pending.");
        }

        return new(
            current,
            review,
            CreatableKinds(
                current.Permissions));
    }

    private static IReadOnlyList<string>
        CreatableKinds(
            IReadOnlySet<string> permissions)
    {
        var result =
            new List<string>();

        if (
            permissions.Contains(
                ArtyPermissions.Work.View) &&
            permissions.Contains(
                ArtyPermissions.Work.Create))
        {
            result.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Task);
        }

        if (
            permissions.Contains(
                ArtyPermissions.Finding.View) &&
            permissions.Contains(
                ArtyPermissions.Finding.Create))
        {
            result.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Finding);
        }

        if (
            permissions.Contains(
                ArtyPermissions.Poam.View) &&
            permissions.Contains(
                ArtyPermissions.Poam.Create) &&
            permissions.Contains(
                ArtyPermissions.Poam.Manage))
        {
            result.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Poam);
        }

        return result;
    }

    private static void
        RequireOptionKindAuthority(
            IReadOnlyList<string> creatableKinds,
            string optionKind)
    {
        var permitted =
            optionKind switch
            {
                ComplianceOperationsRemediationCreationOptionKinds
                    .Assessment =>
                    creatableKinds.Contains(
                        ComplianceOperationsLinkedWorkKinds
                            .Finding,
                        StringComparer.Ordinal) ||
                    creatableKinds.Contains(
                        ComplianceOperationsLinkedWorkKinds
                            .Poam,
                        StringComparer.Ordinal),

                ComplianceOperationsRemediationCreationOptionKinds
                    .User =>
                    creatableKinds.Contains(
                        ComplianceOperationsLinkedWorkKinds
                            .Task,
                        StringComparer.Ordinal) ||
                    creatableKinds.Contains(
                        ComplianceOperationsLinkedWorkKinds
                            .Poam,
                        StringComparer.Ordinal),

                ComplianceOperationsRemediationCreationOptionKinds
                    .ResourceRole =>
                    creatableKinds.Contains(
                        ComplianceOperationsLinkedWorkKinds
                            .Task,
                        StringComparer.Ordinal),

                _ =>
                    false
            };

        if (!permitted)
        {
            throw Forbidden(
                "change-review.remediation-creation-options.kind-denied",
                "The active security context is not authorized to use the requested remediation creation options.");
        }
    }

    private static async Task<
        IReadOnlyList<
            ComplianceOperationsRemediationCreationOption>>
        ListAssessmentsAsync(
            TenantDbContext db,
            string? search,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<Assessment>()
                .AsNoTracking()
                .Where(
                    value =>
                        !value.IsFinalized);

        if (search is not null)
        {
            var normalized =
                search.ToLower();

            query =
                query.Where(
                    value =>
                        value.Name
                            .ToLower()
                            .Contains(
                                normalized) ||
                        value.Framework
                            .ToLower()
                            .Contains(
                                normalized) ||
                        value.Status
                            .ToLower()
                            .Contains(
                                normalized));
        }

        var rows =
            await query
                .OrderBy(
                    value =>
                        value.Name)
                .ThenBy(
                    value =>
                        value.Id)
                .Take(
                    take)
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.Name,
                            value.Framework,
                            value.Level,
                            value.Status
                        })
                .ToArrayAsync(
                    cancellationToken);

        return rows
            .Select(
                value =>
                    new
                        ComplianceOperationsRemediationCreationOption(
                            ComplianceOperationsRemediationCreationOptionKinds
                                .Assessment,
                            value.Id,
                            value.Name,
                            string.Join(
                                " · ",
                                new[]
                                {
                                    value.Framework,
                                    value.Level,
                                    value.Status
                                }
                                .Where(
                                    item =>
                                        !string.IsNullOrWhiteSpace(
                                            item))),
                            null,
                            null))
            .ToArray();
    }

    private async Task<
        IReadOnlyList<
            ComplianceOperationsRemediationCreationOption>>
        ListUsersAsync(
            ActiveSecurityContext current,
            Guid targetOrganizationId,
            string? search,
            int take,
            CancellationToken cancellationToken)
    {
        var allowedOrganizationIds =
            AllowedUserOrganizationIds(
                current,
                targetOrganizationId);

        var query =
            _controlDb
                .OrganizationMemberships
                .AsNoTracking()
                .Where(
                    value =>
                        allowedOrganizationIds.Contains(
                            value.OrganizationId) &&
                        value.Organization.IsActive &&
                        value.User.IsActive);

        if (search is not null)
        {
            query =
                query.Where(
                    value =>
                        value.User.DisplayName
                            .Contains(
                                search) ||
                        (
                            value.User.Email !=
                                null &&
                            value.User.Email
                                .Contains(
                                    search)
                        ));
        }

        var rows =
            await query
                .OrderBy(
                    value =>
                        value.OrganizationId ==
                            targetOrganizationId
                            ? 0
                            : 1)
                .ThenBy(
                    value =>
                        value.User.DisplayName)
                .ThenBy(
                    value =>
                        value.Organization.Name)
                .ThenBy(
                    value =>
                        value.UserId)
                .Take(
                    Math.Min(
                        200,
                        take * 4))
                .Select(
                    value =>
                        new
                        {
                            value.UserId,
                            value.User.DisplayName,
                            value.User.Email,
                            value.OrganizationId,
                            OrganizationName =
                                value.Organization.Name
                        })
                .ToArrayAsync(
                    cancellationToken);

        var seen =
            new HashSet<Guid>();

        var result =
            new List<
                ComplianceOperationsRemediationCreationOption>();

        foreach (var row in rows)
        {
            if (
                !Guid.TryParse(
                    row.UserId,
                    out var userId) ||
                userId ==
                    Guid.Empty ||
                !seen.Add(
                    userId))
            {
                continue;
            }

            var detail =
                string.IsNullOrWhiteSpace(
                    row.Email)
                    ? row.OrganizationName
                    : $"{row.Email} · {row.OrganizationName}";

            result.Add(
                new
                    ComplianceOperationsRemediationCreationOption(
                        ComplianceOperationsRemediationCreationOptionKinds
                            .User,
                        userId,
                        row.DisplayName,
                        detail,
                        row.OrganizationId,
                        row.OrganizationName));

            if (
                result.Count >=
                    take)
            {
                break;
            }
        }

        return result;
    }

    private static async Task<
        IReadOnlyList<
            ComplianceOperationsRemediationCreationOption>>
        ListResourceRolesAsync(
            TenantDbContext db,
            string? search,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<ResourceRoleDefinition>()
                .AsNoTracking()
                .Where(
                    value =>
                        !value.IsArchived);

        if (search is not null)
        {
            var normalized =
                search.ToLower();

            query =
                query.Where(
                    value =>
                        value.Name
                            .ToLower()
                            .Contains(
                                normalized) ||
                        value.RoleKey
                            .ToLower()
                            .Contains(
                                normalized) ||
                        (
                            value.Description !=
                                null &&
                            value.Description
                                .ToLower()
                                .Contains(
                                    normalized)
                        ));
        }

        var rows =
            await query
                .OrderBy(
                    value =>
                        value.Name)
                .ThenBy(
                    value =>
                        value.RoleKey)
                .ThenBy(
                    value =>
                        value.Id)
                .Take(
                    take)
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.RoleKey,
                            value.Name,
                            value.Description
                        })
                .ToArrayAsync(
                    cancellationToken);

        return rows
            .Select(
                value =>
                    new
                        ComplianceOperationsRemediationCreationOption(
                            ComplianceOperationsRemediationCreationOptionKinds
                                .ResourceRole,
                            value.Id,
                            value.Name,
                            string.IsNullOrWhiteSpace(
                                value.Description)
                                ? value.RoleKey
                                : $"{value.RoleKey} · {value.Description}",
                            null,
                            null))
            .ToArray();
    }

    private static Guid[]
        AllowedUserOrganizationIds(
            ActiveSecurityContext current,
            Guid targetOrganizationId)
    {
        if (
            current.AccessPath ==
                AccessPath.ProviderDelegated &&
            current.ActorOrganizationId
                .HasValue &&
            current.ActorOrganizationId
                .Value !=
                Guid.Empty &&
            current.ActorOrganizationId
                .Value !=
                targetOrganizationId)
        {
            return
            [
                targetOrganizationId,
                current.ActorOrganizationId
                    .Value
            ];
        }

        return
        [
            targetOrganizationId
        ];
    }

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Validation(
            string code,
            string message) =>
            new(
                StatusCodes.Status422UnprocessableEntity,
                code,
                message);

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Forbidden(
            string code,
            string message) =>
            new(
                StatusCodes.Status403Forbidden,
                code,
                message);

    private sealed record
        AuthorizedReview(
            ActiveSecurityContext Current,
            ComplianceChangeReview Review,
            IReadOnlyList<string> CreatableKinds);
}