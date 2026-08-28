using Arty.Api.Data;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Assessments;

public sealed class
    AssessmentPointOfContactDirectoryService
{
    private const int MaximumResults =
        50;

    private readonly ArtyDbContext
        _controlDb;

    private readonly ICurrentSecurityContext
        _securityContext;

    public AssessmentPointOfContactDirectoryService(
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
        IReadOnlyList<
            AssessmentPointOfContactUserOption>>
        ListOrganizationUsersAsync(
            Guid organizationId,
            Guid assessmentId,
            string? search,
            CancellationToken cancellationToken =
                default)
    {
        _ =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var normalizedSearch =
            NormalizeSearch(
                search);

        var query =
            from membership
                in _controlDb
                    .OrganizationMemberships
                    .AsNoTracking()
            join user
                in _controlDb
                    .Users
                    .AsNoTracking()
                on membership.UserId
                equals user.Id
            where
                membership.OrganizationId ==
                    organizationId &&
                user.IsActive
            select user;

        if (
            !string.IsNullOrWhiteSpace(
                normalizedSearch))
        {
            query =
                query.Where(
                    user =>
                        user.DisplayName
                            .ToLower()
                            .Contains(
                                normalizedSearch) ||
                        (
                            user.Email != null &&
                            user.Email
                                .ToLower()
                                .Contains(
                                    normalizedSearch)
                        ));
        }

        var rows =
            await query
                .OrderBy(
                    user =>
                        user.DisplayName)
                .ThenBy(
                    user =>
                        user.Email)
                .Take(
                    MaximumResults *
                    2)
                .Select(
                    user =>
                        new
                        {
                            user.Id,
                            user.DisplayName,
                            user.Email
                        })
                .ToArrayAsync(
                    cancellationToken);

        return rows
            .Select(
                row =>
                    ToOption(
                        row.Id,
                        row.DisplayName,
                        row.Email))
            .Where(
                x => x is not null)
            .Cast<
                AssessmentPointOfContactUserOption>()
            .GroupBy(
                x => x.UserId)
            .Select(
                group =>
                    group.First())
            .OrderBy(
                x => x.DisplayName)
            .ThenBy(
                x => x.Email)
            .Take(
                MaximumResults)
            .ToArray();
    }

    public async Task<
        IReadOnlyDictionary<
            Guid,
            AssessmentPointOfContactUserOption>>
        ResolveOrganizationUsersAsync(
            Guid organizationId,
            Guid assessmentId,
            IEnumerable<Guid> userIds,
            CancellationToken cancellationToken =
                default)
    {
        _ =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var ids =
            userIds
                .Where(
                    id =>
                        id !=
                        Guid.Empty)
                .Distinct()
                .ToArray();

        if (ids.Length == 0)
        {
            return new Dictionary<
                Guid,
                AssessmentPointOfContactUserOption>();
        }

        var normalizedIds =
            ids
                .Select(
                    id =>
                        id
                            .ToString()
                            .ToLowerInvariant())
                .ToArray();

        var rows =
            await (
                from membership
                    in _controlDb
                        .OrganizationMemberships
                        .AsNoTracking()
                join user
                    in _controlDb
                        .Users
                        .AsNoTracking()
                    on membership.UserId
                    equals user.Id
                where
                    membership.OrganizationId ==
                        organizationId &&
                    user.IsActive &&
                    normalizedIds.Contains(
                        user.Id.ToLower())
                select
                    new
                    {
                        user.Id,
                        user.DisplayName,
                        user.Email
                    }
            )
            .ToArrayAsync(
                cancellationToken);

        var result =
            new Dictionary<
                Guid,
                AssessmentPointOfContactUserOption>();

        foreach (var row in rows)
        {
            var option =
                ToOption(
                    row.Id,
                    row.DisplayName,
                    row.Email);

            if (option is not null)
            {
                result[
                    option.UserId] =
                    option;
            }
        }

        return result;
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
            ?? throw Forbidden(
                "assessment.poc.context_required",
                "An active security context is required.");

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "assessment.poc.target_mismatch",
                "The active Target Organization does not match this request.");
        }

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw Forbidden(
                "assessment.poc.assessment_mismatch",
                "The active security context is scoped to a different Assessment.");
        }

        return current;
    }


    private static
        AssessmentPointOfContactUserOption?
        ToOption(
            string id,
            string? displayName,
            string? email)
    {
        if (
            !Guid.TryParse(
                id,
                out var userId))
        {
            return null;
        }

        return new AssessmentPointOfContactUserOption(
            userId,
            DisplayName(
                displayName,
                email),
            email);
    }

    private static string DisplayName(
        string? displayName,
        string? email)
    {
        if (
            !string.IsNullOrWhiteSpace(
                displayName))
        {
            return displayName.Trim();
        }

        if (
            !string.IsNullOrWhiteSpace(
                email))
        {
            return email.Trim();
        }

        return "Unknown user";
    }

    private static string NormalizeSearch(
        string? search)
    {
        var normalized =
            search?
                .Trim()
                .ToLowerInvariant() ??
            string.Empty;

        if (normalized.Length > 200)
        {
            throw Validation(
                "assessment.poc.search_too_long",
                "Contact directory search cannot exceed 200 characters.");
        }

        return normalized;
    }

    private static
        AssessmentPointOfContactDirectoryException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static
        AssessmentPointOfContactDirectoryException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);
}

public sealed class
    AssessmentPointOfContactDirectoryException
    : Exception
{
    public AssessmentPointOfContactDirectoryException(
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