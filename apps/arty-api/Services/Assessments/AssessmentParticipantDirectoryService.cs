using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Data;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Assessments;

public sealed class AssessmentParticipantDirectoryService
{
    private const int MaximumResults =
        50;

    private readonly ArtyDbContext
        _controlDb;

    private readonly ICurrentSecurityContext
        _securityContext;

    public AssessmentParticipantDirectoryService(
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
        IReadOnlyList<AssessmentC3PaoOptionResult>>
        ListC3PaoCandidatesAsync(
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

        var now =
            DateTime.UtcNow;

        var query =
            _controlDb
                .OrganizationRelationships
                .AsNoTracking()
                .Where(
                    relationship =>
                        relationship
                            .TargetOrganizationId ==
                            organizationId &&
                        relationship
                            .RelationshipType ==
                            OrganizationRelationshipType
                                .ProviderClient &&
                        relationship.IsActive &&
                        !relationship.RevokedAtUtc
                            .HasValue &&
                        relationship
                            .EffectiveFromUtc <=
                            now &&
                        (
                            !relationship.ExpiresAtUtc
                                .HasValue ||
                            relationship.ExpiresAtUtc
                                .Value >
                                now
                        ) &&
                        relationship
                            .SourceOrganization
                            .IsActive);

        if (
            !string.IsNullOrWhiteSpace(
                normalizedSearch))
        {
            query =
                query.Where(
                    relationship =>
                        relationship
                            .SourceOrganization
                            .Name
                            .ToLower()
                            .Contains(
                                normalizedSearch));
        }

        return await query
            .OrderBy(
                relationship =>
                    relationship
                        .SourceOrganization
                        .Name)
            .ThenBy(
                relationship =>
                    relationship
                        .SourceOrganizationId)
            .Select(
                relationship =>
                    new AssessmentC3PaoOptionResult(
                        relationship
                            .SourceOrganizationId,
                        relationship
                            .SourceOrganization
                            .Name))
            .Distinct()
            .Take(
                MaximumResults)
            .ToArrayAsync(
                cancellationToken);
    }

    public async Task<
        IReadOnlyList<AssessmentDirectoryUserResult>>
        ListAssessorCandidatesAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid? c3PaoOrganizationId,
            string? search,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var directoryOrganizationId =
            await ResolveAssessorDirectoryOrganizationAsync(
                current,
                organizationId,
                c3PaoOrganizationId,
                cancellationToken);

        var candidates =
            new Dictionary<
                Guid,
                AssessmentDirectoryUserResult>();

        if (
            directoryOrganizationId
                .HasValue)
        {
            foreach (
                var candidate
                in await ListMembershipUsersAsync(
                    directoryOrganizationId
                        .Value,
                    search,
                    c3PaoOrganizationId.HasValue
                        ? "C3PaoMembership"
                        : current.AccessPath ==
                            AccessPath
                                .ProviderDelegated
                            ? "ProviderMembership"
                            : "TargetMembership",
                    cancellationToken))
            {
                candidates[
                    candidate.UserId] =
                    candidate;
            }
        }

        foreach (
            var candidate
            in await ListExternalAssessorUsersAsync(
                organizationId,
                assessmentId,
                search,
                cancellationToken))
        {
            candidates[
                candidate.UserId] =
                candidate;
        }

        return candidates.Values
            .OrderBy(
                x => x.DisplayName)
            .ThenBy(
                x => x.Email)
            .Take(
                MaximumResults)
            .ToArray();
    }

    public async Task<
        IReadOnlyList<AssessmentDirectoryUserResult>>
        ListResourceCandidatesAsync(
            Guid organizationId,
            Guid assessmentId,
            string? search,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var directoryOrganizationId =
            await ResolveResourceDirectoryOrganizationAsync(
                current,
                organizationId,
                cancellationToken);

        if (
            !directoryOrganizationId
                .HasValue)
        {
            throw Forbidden(
                "assessment.directory.resource_context_forbidden",
                "The current access path cannot enumerate assignable assessment resources.");
        }

        return await ListMembershipUsersAsync(
            directoryOrganizationId.Value,
            search,
            current.AccessPath ==
                AccessPath.ProviderDelegated
                ? "ProviderMembership"
                : "TargetMembership",
            cancellationToken);
    }

    public async Task<bool>
        IsResourceCandidateAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid userId,
            CancellationToken cancellationToken =
                default)
    {
        if (userId == Guid.Empty)
        {
            return false;
        }

        ActiveSecurityContext current;

        try
        {
            current =
                await RequireContextAsync(
                    organizationId,
                    assessmentId,
                    cancellationToken);
        }
        catch (
            AssessmentParticipantDirectoryException)
        {
            return false;
        }

        var directoryOrganizationId =
            await ResolveResourceDirectoryOrganizationAsync(
                current,
                organizationId,
                cancellationToken);

        return
            directoryOrganizationId.HasValue &&
            await HasActiveMembershipAsync(
                directoryOrganizationId.Value,
                userId,
                cancellationToken);
    }

    public async Task<bool>
        IsC3PaoCandidateAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid c3PaoOrganizationId,
            CancellationToken cancellationToken =
                default)
    {
        if (
            c3PaoOrganizationId ==
                Guid.Empty)
        {
            return false;
        }

        _ =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        return await HasActiveProviderRelationshipAsync(
            c3PaoOrganizationId,
            organizationId,
            cancellationToken);
    }

    public async Task<bool>
        AreAssessorCandidatesAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid? c3PaoOrganizationId,
            IEnumerable<Guid> userIds,
            CancellationToken cancellationToken =
                default)
    {
        var distinct =
            userIds
                .Distinct()
                .ToArray();

        if (
            distinct.Any(
                x => x == Guid.Empty))
        {
            return false;
        }

        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var directoryOrganizationId =
            await ResolveAssessorDirectoryOrganizationAsync(
                current,
                organizationId,
                c3PaoOrganizationId,
                cancellationToken);

        foreach (var userId in distinct)
        {
            var eligible =
                directoryOrganizationId.HasValue &&
                await HasActiveMembershipAsync(
                    directoryOrganizationId.Value,
                    userId,
                    cancellationToken);

            if (!eligible)
            {
                eligible =
                    await HasValidExternalAssessorGrantAsync(
                        organizationId,
                        assessmentId,
                        userId,
                        cancellationToken);
            }

            if (!eligible)
            {
                return false;
            }
        }

        return true;
    }

    public async Task<
        IReadOnlyDictionary<
            Guid,
            AssessmentDirectoryUserResult>>
        ResolveUsersAsync(
            IEnumerable<Guid> userIds,
            CancellationToken cancellationToken =
                default)
    {
        var ids =
            userIds
                .Where(
                    x => x != Guid.Empty)
                .Distinct()
                .ToArray();

        if (ids.Length == 0)
        {
            return new Dictionary<
                Guid,
                AssessmentDirectoryUserResult>();
        }

        var idStrings =
            ids
                .Select(
                    x =>
                        x.ToString()
                            .ToLowerInvariant())
                .ToArray();

        var rows =
            await _controlDb.Users
                .AsNoTracking()
                .Where(
                    user =>
                        idStrings.Contains(
                            user.Id
                                .ToLower()))
                .Select(
                    user =>
                        new
                        {
                            user.Id,
                            user.DisplayName,
                            user.Email,
                            user.IsActive
                        })
                .ToArrayAsync(
                    cancellationToken);

        var result =
            new Dictionary<
                Guid,
                AssessmentDirectoryUserResult>();

        foreach (var row in rows)
        {
            if (
                !Guid.TryParse(
                    row.Id,
                    out var userId))
            {
                continue;
            }

            result[userId] =
                new AssessmentDirectoryUserResult(
                    userId,
                    DisplayName(
                        row.DisplayName,
                        row.Email),
                    row.Email,
                    "Resolved",
                    row.IsActive);
        }

        return result;
    }

    public async Task<
        IReadOnlyDictionary<Guid, string>>
        ResolveOrganizationNamesAsync(
            IEnumerable<Guid> organizationIds,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            organizationIds);

        var ids =
            organizationIds
                .Where(
                    organizationId =>
                        organizationId !=
                        Guid.Empty)
                .Distinct()
                .ToArray();

        if (ids.Length == 0)
        {
            return new Dictionary<
                Guid,
                string>();
        }

        return await _controlDb
            .Organizations
            .AsNoTracking()
            .Where(
                organization =>
                    ids.Contains(
                        organization.Id))
            .ToDictionaryAsync(
                organization =>
                    organization.Id,
                organization =>
                    organization.Name,
                cancellationToken);
    }
    public async Task<string?>
        ResolveOrganizationNameAsync(
            Guid organizationId,
            CancellationToken cancellationToken =
                default) =>
        await _controlDb.Organizations
            .AsNoTracking()
            .Where(
                organization =>
                    organization.Id ==
                        organizationId)
            .Select(
                organization =>
                    organization.Name)
            .SingleOrDefaultAsync(
                cancellationToken);

    private async Task<
        ActiveSecurityContext>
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
                "assessment.directory.context_required",
                "An active security context is required.");

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "assessment.directory.target_mismatch",
                "The active target Organization does not match this request.");
        }

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw Forbidden(
                "assessment.directory.assessment_mismatch",
                "The active security context is scoped to a different Assessment.");
        }

        return current;
    }

    private async Task<Guid?>
        ResolveResourceDirectoryOrganizationAsync(
            ActiveSecurityContext current,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        if (
            current.AccessPath ==
                AccessPath.DirectMember)
        {
            return targetOrganizationId;
        }

        if (
            current.AccessPath !=
                AccessPath.ProviderDelegated ||
            !current.ActorOrganizationId
                .HasValue)
        {
            return null;
        }

        return
            await HasActiveProviderRelationshipAsync(
                current.ActorOrganizationId.Value,
                targetOrganizationId,
                cancellationToken)
                ? current.ActorOrganizationId
                : null;
    }

    private async Task<Guid?>
        ResolveAssessorDirectoryOrganizationAsync(
            ActiveSecurityContext current,
            Guid targetOrganizationId,
            Guid? c3PaoOrganizationId,
            CancellationToken cancellationToken)
    {
        if (c3PaoOrganizationId.HasValue)
        {
            if (
                !await HasActiveProviderRelationshipAsync(
                    c3PaoOrganizationId.Value,
                    targetOrganizationId,
                    cancellationToken))
            {
                throw Validation(
                    "assessment.directory.c3pao_invalid",
                    "The selected C3PAO is not an active Provider relationship for the target Organization.");
            }

            return c3PaoOrganizationId;
        }

        return await
            ResolveResourceDirectoryOrganizationAsync(
                current,
                targetOrganizationId,
                cancellationToken);
    }

    private async Task<bool>
        HasActiveProviderRelationshipAsync(
            Guid sourceOrganizationId,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var now =
            DateTime.UtcNow;

        return await _controlDb
            .OrganizationRelationships
            .AsNoTracking()
            .AnyAsync(
                relationship =>
                    relationship
                        .SourceOrganizationId ==
                        sourceOrganizationId &&
                    relationship
                        .TargetOrganizationId ==
                        targetOrganizationId &&
                    relationship
                        .RelationshipType ==
                        OrganizationRelationshipType
                            .ProviderClient &&
                    relationship.IsActive &&
                    !relationship.RevokedAtUtc
                        .HasValue &&
                    relationship.EffectiveFromUtc <=
                        now &&
                    (
                        !relationship.ExpiresAtUtc
                            .HasValue ||
                        relationship.ExpiresAtUtc
                            .Value >
                            now
                    ) &&
                    relationship.SourceOrganization
                        .IsActive &&
                    relationship.TargetOrganization
                        .IsActive,
                cancellationToken);
    }

    private async Task<bool>
        HasActiveMembershipAsync(
            Guid organizationId,
            Guid userId,
            CancellationToken cancellationToken)
    {
        var normalizedUserId =
            userId
                .ToString()
                .ToLowerInvariant();

        return await (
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
                user.Id.ToLower() ==
                    normalizedUserId
            select membership.Id
        )
        .AnyAsync(
            cancellationToken);
    }

    private async Task<bool>
        HasValidExternalAssessorGrantAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid userId,
            CancellationToken cancellationToken)
    {
        var normalizedUserId =
            userId
                .ToString()
                .ToLowerInvariant();

        var now =
            DateTime.UtcNow;

        return await _controlDb
            .ThirdPartyAccessGrants
            .AsNoTracking()
            .AnyAsync(
                grant =>
                    grant.TargetOrganizationId ==
                        organizationId &&
                    (
                        !grant.AssessmentId.HasValue ||
                        grant.AssessmentId.Value ==
                            assessmentId
                    ) &&
                    grant.AccessPath ==
                        AccessPath.ExternalGrant &&
                    grant.Designation ==
                        AccessDesignation.Assessor &&
                    grant.IsActive &&
                    !grant.RevokedAtUtc.HasValue &&
                    grant.EffectiveFromUtc <=
                        now &&
                    (
                        !grant.ExpiresAtUtc.HasValue ||
                        grant.ExpiresAtUtc.Value >
                            now
                    ) &&
                    grant.User.IsActive &&
                    grant.UserId.ToLower() ==
                        normalizedUserId,
                cancellationToken);
    }

    private async Task<
        IReadOnlyList<AssessmentDirectoryUserResult>>
        ListMembershipUsersAsync(
            Guid organizationId,
            string? search,
            string source,
            CancellationToken cancellationToken)
    {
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
                            user.Email,
                            user.IsActive
                        })
                .ToArrayAsync(
                    cancellationToken);

        return rows
            .Select(
                row =>
                    ToDirectoryUser(
                        row.Id,
                        row.DisplayName,
                        row.Email,
                        source,
                        row.IsActive))
            .Where(
                x => x is not null)
            .Cast<
                AssessmentDirectoryUserResult>()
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

    private async Task<
        IReadOnlyList<AssessmentDirectoryUserResult>>
        ListExternalAssessorUsersAsync(
            Guid organizationId,
            Guid assessmentId,
            string? search,
            CancellationToken cancellationToken)
    {
        var normalizedSearch =
            NormalizeSearch(
                search);

        var now =
            DateTime.UtcNow;

        var query =
            _controlDb
                .ThirdPartyAccessGrants
                .AsNoTracking()
                .Where(
                    grant =>
                        grant.TargetOrganizationId ==
                            organizationId &&
                        (
                            !grant.AssessmentId
                                .HasValue ||
                            grant.AssessmentId
                                .Value ==
                                assessmentId
                        ) &&
                        grant.AccessPath ==
                            AccessPath.ExternalGrant &&
                        grant.Designation ==
                            AccessDesignation.Assessor &&
                        grant.IsActive &&
                        !grant.RevokedAtUtc
                            .HasValue &&
                        grant.EffectiveFromUtc <=
                            now &&
                        (
                            !grant.ExpiresAtUtc
                                .HasValue ||
                            grant.ExpiresAtUtc
                                .Value >
                                now
                        ) &&
                        grant.User.IsActive);

        if (
            !string.IsNullOrWhiteSpace(
                normalizedSearch))
        {
            query =
                query.Where(
                    grant =>
                        grant.User
                            .DisplayName
                            .ToLower()
                            .Contains(
                                normalizedSearch) ||
                        (
                            grant.User.Email != null &&
                            grant.User.Email
                                .ToLower()
                                .Contains(
                                    normalizedSearch)
                        ));
        }

        var rows =
            await query
                .OrderBy(
                    grant =>
                        grant.User.DisplayName)
                .ThenBy(
                    grant =>
                        grant.User.Email)
                .Take(
                    MaximumResults *
                    2)
                .Select(
                    grant =>
                        new
                        {
                            grant.User.Id,
                            grant.User.DisplayName,
                            grant.User.Email,
                            grant.User.IsActive
                        })
                .ToArrayAsync(
                    cancellationToken);

        return rows
            .Select(
                row =>
                    ToDirectoryUser(
                        row.Id,
                        row.DisplayName,
                        row.Email,
                        "ExternalAssessorGrant",
                        row.IsActive))
            .Where(
                x => x is not null)
            .Cast<
                AssessmentDirectoryUserResult>()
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

    private static
        AssessmentDirectoryUserResult?
        ToDirectoryUser(
            string rawUserId,
            string displayName,
            string? email,
            string source,
            bool isActive)
    {
        if (
            !Guid.TryParse(
                rawUserId,
                out var userId))
        {
            return null;
        }

        return new AssessmentDirectoryUserResult(
            userId,
            DisplayName(
                displayName,
                email),
            email,
            source,
            isActive);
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
                "assessment.directory.search_too_long",
                "Directory search cannot exceed 200 characters.");
        }

        return normalized;
    }

    private static
        AssessmentParticipantDirectoryException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static
        AssessmentParticipantDirectoryException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);
}

public sealed class
    AssessmentParticipantDirectoryException
    : Exception
{
    public AssessmentParticipantDirectoryException(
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