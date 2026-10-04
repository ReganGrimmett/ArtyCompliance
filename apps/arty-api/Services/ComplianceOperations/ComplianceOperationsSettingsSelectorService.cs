using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceOperationsSettingsPrincipalSelectorItem(
        string Kind,
        Guid OrganizationId,
        string OrganizationName,
        Guid Id,
        string DisplayName,
        string? Detail);

public sealed record
    ComplianceOperationsSettingsPrincipalSelectorResponse(
        string SectionKey,
        string Kind,
        IReadOnlyList<
            ComplianceOperationsSettingsPrincipalSelectorItem>
            Items);

public sealed record
    ComplianceOperationsSettingsInventorySelectorItem(
        string Kind,
        Guid Id,
        string DisplayName,
        string? Detail);

public sealed record
    ComplianceOperationsSettingsInventorySelectorResponse(
        string SectionKey,
        string Kind,
        IReadOnlyList<
            ComplianceOperationsSettingsInventorySelectorItem>
            Items);

public sealed record
    ComplianceOperationsSettingsConnectionSelectorItem(
        Guid ConnectionId,
        Guid ConnectionVersionId,
        string Key,
        string ServiceType,
        string CloudEnvironment,
        int VersionNumber);

public sealed record
    ComplianceOperationsSettingsConnectionSelectorResponse(
        string SectionKey,
        IReadOnlyList<
            ComplianceOperationsSettingsConnectionSelectorItem>
            Items);

public sealed class
    ComplianceOperationsSettingsSelectorService
{
    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;
    private const int MaximumSearchLength =
        200;

    private const int MaximumTake =
        50;

    private readonly ArtyDbContext
        _controlDb;

    private readonly ComplianceOperationsAccessService
        _access;

    private readonly TenantDbContextResolver
        _resolver;

    public ComplianceOperationsSettingsSelectorService(
        ArtyDbContext controlDb,
        ComplianceOperationsAccessService access,
        TenantDbContextResolver resolver, IArtimationConnectionExecutionAuthority? connectionAuthority = null)
    {
        _connectionAuthority = connectionAuthority ?? ArtimationConnectionExecutionAuthorityUnavailable.Instance;
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _access =
            access ??
            throw new ArgumentNullException(
                nameof(access));

        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));
    }

    public async Task<
        ComplianceOperationsSettingsPrincipalSelectorResponse>
        ListPrincipalsAsync(
            ComplianceOperationsTarget target,
            string sectionKey,
            string kind,
            string? search,
            int take,
            CancellationToken cancellationToken = default,
            string? ids = null)
    {
        var definition =
            RequireSelectorSection(
                sectionKey,
                [
                    ComplianceOperationsSettingsSectionKeys
                        .Responsibilities,
                    ComplianceOperationsSettingsSectionKeys
                        .AlertRules,
                    ComplianceOperationsSettingsSectionKeys
                        .Escalations
                ]);

        var access =
            await RequireManageAsync(
                target,
                definition,
                cancellationToken);

        var normalizedKind =
            kind?.Trim() ??
            string.Empty;

        if (
            !string.Equals(
                normalizedKind,
                ComplianceSettingsPrincipalKinds.User,
                StringComparison.Ordinal) &&
            !string.Equals(
                normalizedKind,
                ComplianceSettingsPrincipalKinds.Role,
                StringComparison.Ordinal))
        {
            throw Validation(
                "compliance.settings.selector.principal_kind_invalid",
                "Settings principal selector kind must be User or Role.");
        }

        var normalizedSearch =
            NormalizeSearch(
                search);

        var exactIds =
            NormalizeIds(
                ids);

        ValidateTake(
            take);

        var organizations =
            await AllowedOrganizationsAsync(
                target,
                access,
                cancellationToken);

        if (
            string.Equals(
                normalizedKind,
                ComplianceSettingsPrincipalKinds.User,
                StringComparison.Ordinal))
        {
            return new(
                definition.Key,
                normalizedKind,
                await ListUsersAsync(
                    organizations,
                    normalizedSearch,
                    exactIds,
                    take,
                    cancellationToken));
        }

        return new(
            definition.Key,
            normalizedKind!,
            await ListRolesAsync(
                organizations,
                normalizedSearch,
                exactIds,
                take,
                cancellationToken));
    }

    public async Task<
        ComplianceOperationsSettingsInventorySelectorResponse>
        ListInventoryAsync(
            ComplianceOperationsTarget target,
            string sectionKey,
            string kind,
            string? search,
            int take,
            CancellationToken cancellationToken = default,
            string? ids = null)
    {
        var normalizedKind =
            kind?.Trim();

        var allowedSections =
            string.Equals(
                normalizedKind,
                "Device",
                StringComparison.Ordinal)
                ? new[]
                {
                    ComplianceOperationsSettingsSectionKeys
                        .InactivityRules
                }
                : new[]
                {
                    ComplianceOperationsSettingsSectionKeys
                        .InactivityRules,
                    ComplianceOperationsSettingsSectionKeys
                        .ServiceAccountRules
                };

        var definition =
            RequireSelectorSection(
                sectionKey,
                allowedSections);

        if (
            !string.Equals(
                normalizedKind,
                "User",
                StringComparison.Ordinal) &&
            !string.Equals(
                normalizedKind,
                "Device",
                StringComparison.Ordinal))
        {
            throw Validation(
                "compliance.settings.selector.inventory_kind_invalid",
                "Settings inventory selector kind must be User or Device.");
        }

        var manageAccess =
            await RequireManageAsync(
                target,
                definition,
                cancellationToken);

        var inventoryAccess =
            await _access.RequireAsync(
                target,
                string.Equals(
                    normalizedKind,
                    "User",
                    StringComparison.Ordinal)
                    ? P.Users.View
                    : P.Devices.View,
                cancellationToken);

        RequireSameContext(
            manageAccess,
            inventoryAccess);

        var normalizedSearch =
            NormalizeSearch(
                search);

        var exactIds =
            NormalizeIds(
                ids);

        ValidateTake(
            take);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        if (
            string.Equals(
                normalizedKind,
                "User",
                StringComparison.Ordinal))
        {
            var query =
                db.Set<ComplianceUser>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                target.Id &&
                            !value.IsDeleted);

            if (exactIds.Length > 0)
            {
                query =
                    query.Where(
                        value =>
                            exactIds.Contains(
                                value.Id));
            }

            if (normalizedSearch is not null)
            {
                query =
                    query.Where(
                        value =>
                            value.DisplayName.Contains(
                                normalizedSearch) ||
                            (
                                value.UserPrincipalName != null &&
                                value.UserPrincipalName.Contains(
                                    normalizedSearch)
                            ) ||
                            (
                                value.Email != null &&
                                value.Email.Contains(
                                    normalizedSearch)
                            ));
            }

            var rows =
                await query
                    .OrderBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.UserPrincipalName)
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
                                value.DisplayName,
                                value.UserPrincipalName,
                                value.Email
                            })
                    .ToArrayAsync(
                        cancellationToken);

            return new(
                definition.Key,
                "User",
                rows.Select(
                        value =>
                            new
                                ComplianceOperationsSettingsInventorySelectorItem(
                                    "User",
                                    value.Id,
                                    value.DisplayName,
                                    value.UserPrincipalName ??
                                    value.Email))
                    .ToArray());
        }

        var deviceQuery =
            db.Set<ComplianceDevice>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            target.Id &&
                        !value.IsDeleted);

        if (exactIds.Length > 0)
        {
            deviceQuery =
                deviceQuery.Where(
                    value =>
                        exactIds.Contains(
                            value.Id));
        }

        if (normalizedSearch is not null)
        {
            deviceQuery =
                deviceQuery.Where(
                    value =>
                        value.DisplayName.Contains(
                            normalizedSearch) ||
                        (
                            value.HostName != null &&
                            value.HostName.Contains(
                                normalizedSearch)
                        ) ||
                        (
                            value.SerialNumber != null &&
                            value.SerialNumber.Contains(
                                normalizedSearch)
                        ));
        }

        var devices =
            await deviceQuery
                .OrderBy(
                    value =>
                        value.DisplayName)
                .ThenBy(
                    value =>
                        value.HostName)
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
                            value.DisplayName,
                            value.HostName,
                            value.OperatingSystem
                        })
                .ToArrayAsync(
                    cancellationToken);

        return new(
            definition.Key,
            "Device",
            devices.Select(
                    value =>
                        new
                            ComplianceOperationsSettingsInventorySelectorItem(
                                "Device",
                                value.Id,
                                value.DisplayName,
                                value.HostName ??
                                value.OperatingSystem))
                .ToArray());
    }

    public async Task<
        ComplianceOperationsSettingsConnectionSelectorResponse>
        ListSourceConnectionsAsync(
            ComplianceOperationsTarget target,
            string sectionKey,
            string? search,
            int take,
            CancellationToken cancellationToken = default,
            Guid? connectionId = null,
            Guid? connectionVersionId = null)
    {
        var definition =
            RequireSelectorSection(
                sectionKey,
                [
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources
                ]);

        if (
            connectionId.HasValue !=
                connectionVersionId.HasValue ||
            connectionId == Guid.Empty ||
            connectionVersionId == Guid.Empty)
        {
            throw Validation(
                "compliance.settings.selector.connection_identity_incomplete",
                "Connection and connection version must be supplied together.");
        }

        var initialAccess =
            await RequireManageAsync(
                target,
                definition,
                cancellationToken);

        var sourceAccess =
            await _access.RequireAsync(
                target,
                P.Sources.Configure,
                cancellationToken);

        RequireSameContext(
            initialAccess,
            sourceAccess);

        var normalizedSearch =
            NormalizeSearch(
                search);

        ValidateTake(
            take);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        var query =
            db.ArtimationConnectionVersions
                .AsNoTracking()
                .Where(
                    value =>
                        value.Connection
                            .TargetOrganizationId ==
                            target.Id &&
                        value.Connection
                            .CurrentPublishedVersionNumber ==
                            value.VersionNumber);

        if (
            connectionId.HasValue &&
            connectionVersionId.HasValue)
        {
            query =
                query.Where(
                    value =>
                        value.ArtimationConnectionId ==
                            connectionId.Value &&
                        value.Id ==
                            connectionVersionId.Value);
        }

        if (normalizedSearch is not null)
        {
            query =
                query.Where(
                    value =>
                        value.Connection.Key.Contains(
                            normalizedSearch) ||
                        value.Connection.ServiceType.Contains(
                            normalizedSearch) ||
                        value.CloudEnvironment.Contains(
                            normalizedSearch));
        }

        var candidates =
            await query
                .OrderBy(
                    value =>
                        value.Connection.Key)
                .ThenBy(
                    value =>
                        value.VersionNumber)
                .Take(
                    Math.Min(
                        MaximumTake * 4,
                        take * 4))
                .Select(
                    value =>
                        new
                        {
                            ConnectionId =
                                value.ArtimationConnectionId,

                            ConnectionVersionId =
                                value.Id,

                            value.Connection.Key,
                            value.Connection.ServiceType,
                            value.CloudEnvironment,
                            value.VersionNumber
                        })
                .ToArrayAsync(
                    cancellationToken);

        var resolver =
            new ComplianceMicrosoftConnectionTenantService(_connectionAuthority);

        var items =
            new List<
                ComplianceOperationsSettingsConnectionSelectorItem>();

        foreach (var candidate in candidates)
        {
            try
            {
                _ =
                    await resolver.ResolveAsync(
                        db,
                        target.Id,
                        candidate.ConnectionId,
                        candidate.ConnectionVersionId,
                        cancellationToken);

                items.Add(
                    new(
                        candidate.ConnectionId,
                        candidate.ConnectionVersionId,
                        candidate.Key,
                        candidate.ServiceType,
                        candidate.CloudEnvironment,
                        candidate.VersionNumber));

                if (items.Count >= take)
                {
                    break;
                }
            }
            catch (ComplianceMicrosoftRuntimeException exception) when (exception.StatusCode != 503)
            {
                /*
                 * Non-executable, stale, disabled, wrong-service,
                 * or otherwise invalid connections are intentionally
                 * omitted from Settings selection.
                 */
            }
        }

        return new(
            definition.Key,
            items.ToArray());
    }

    private async Task<
        IReadOnlyList<
            ComplianceOperationsSettingsPrincipalSelectorItem>>
        ListUsersAsync(
            IReadOnlyList<
                AllowedOrganization> organizations,
            string? search,
            IReadOnlyCollection<Guid> exactIds,
            int take,
            CancellationToken cancellationToken)
    {
        var ids =
            organizations
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var query =
            _controlDb.OrganizationMemberships
                .AsNoTracking()
                .Where(
                    value =>
                        ids.Contains(
                            value.OrganizationId) &&
                        value.Organization.IsActive &&
                        value.User.IsActive);

        if (exactIds.Count > 0)
        {
            var exactUserIds =
                exactIds
                    .Select(
                        value =>
                            value.ToString("D"))
                    .ToArray();

            query =
                query.Where(
                    value =>
                        exactUserIds.Contains(
                            value.UserId));
        }

        if (search is not null)
        {
            query =
                query.Where(
                    value =>
                        value.User.DisplayName.Contains(
                            search) ||
                        (
                            value.User.Email != null &&
                            value.User.Email.Contains(
                                search)
                        ));
        }

        var rows =
            await query
                .OrderBy(
                    value =>
                        value.Organization.Name)
                .ThenBy(
                    value =>
                        value.User.DisplayName)
                .ThenBy(
                    value =>
                        value.UserId)
                .Take(
                    Math.Min(
                        MaximumTake * 4,
                        take * 4))
                .Select(
                    value =>
                        new
                        {
                            value.OrganizationId,
                            OrganizationName =
                                value.Organization.Name,
                            value.UserId,
                            value.User.DisplayName,
                            value.User.Email
                        })
                .ToArrayAsync(
                    cancellationToken);

        var result =
            new List<
                ComplianceOperationsSettingsPrincipalSelectorItem>();

        var seen =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (
                !Guid.TryParse(
                    row.UserId,
                    out var userId) ||
                userId ==
                    Guid.Empty)
            {
                continue;
            }

            var key =
                $"{row.OrganizationId:D}:{userId:D}";

            if (!seen.Add(key))
            {
                continue;
            }

            result.Add(
                new(
                    ComplianceSettingsPrincipalKinds.User,
                    row.OrganizationId,
                    row.OrganizationName,
                    userId,
                    row.DisplayName,
                    row.Email));

            if (result.Count >= take)
            {
                break;
            }
        }

        return result;
    }

    private async Task<
        IReadOnlyList<
            ComplianceOperationsSettingsPrincipalSelectorItem>>
        ListRolesAsync(
            IReadOnlyList<
                AllowedOrganization> organizations,
            string? search,
            IReadOnlyCollection<Guid> exactIds,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            _controlDb.ArtyRoles
                .AsNoTracking()
                .Where(
                    value =>
                        value.Scope ==
                            "Organization");

        if (exactIds.Count > 0)
        {
            var exactRoleIds =
                exactIds.ToArray();

            query =
                query.Where(
                    value =>
                        exactRoleIds.Contains(
                            value.Id));
        }

        if (search is not null)
        {
            query =
                query.Where(
                    value =>
                        value.Name.Contains(
                            search) ||
                        value.Description.Contains(
                            search));
        }

        var roles =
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
                            value.Description
                        })
                .ToArrayAsync(
                    cancellationToken);

        return (
            from organization
                in organizations
            from role
                in roles
            orderby
                organization.Name,
                role.Name,
                role.Id
            select
                new
                    ComplianceOperationsSettingsPrincipalSelectorItem(
                        ComplianceSettingsPrincipalKinds.Role,
                        organization.Id,
                        organization.Name,
                        role.Id,
                        role.Name,
                        string.IsNullOrWhiteSpace(
                            role.Description)
                            ? null
                            : role.Description)
        )
        .Take(
            take)
        .ToArray();
    }

    private async Task<
        IReadOnlyList<AllowedOrganization>>
        AllowedOrganizationsAsync(
            ComplianceOperationsTarget target,
            AuthorizedComplianceOperationsTarget access,
            CancellationToken cancellationToken)
    {
        var allowedIds =
            new HashSet<Guid>
            {
                target.Id
            };

        if (
            access.SecurityContext.AccessPath ==
                AccessPath.ProviderDelegated &&
            access.SecurityContext.ActorOrganizationId.HasValue)
        {
            allowedIds.Add(
                access.SecurityContext.ActorOrganizationId.Value);
        }

        return await _controlDb.Organizations
            .AsNoTracking()
            .Where(
                value =>
                    allowedIds.Contains(
                        value.Id) &&
                    value.IsActive)
            .OrderBy(
                value =>
                    value.Name)
            .Select(
                value =>
                    new AllowedOrganization(
                        value.Id,
                        value.Name))
            .ToArrayAsync(
                cancellationToken);
    }

    private async Task<
        AuthorizedComplianceOperationsTarget>
        RequireManageAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsSettingsSectionDefinition definition,
            CancellationToken cancellationToken)
    {
        var access =
            await _access.RequireAsync(
                target,
                definition.ManagePermission,
                cancellationToken);

        if (
            access.SecurityContext.AccessPath ==
                AccessPath.ExternalGrant ||
            access.SecurityContext.AssessmentId.HasValue)
        {
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status403Forbidden,
                "compliance.settings.selector.access_denied",
                "The active access path cannot manage Compliance Operations settings.");
        }

        return access;
    }

    private static
        ComplianceOperationsSettingsSectionDefinition
        RequireSelectorSection(
            string? sectionKey,
            IReadOnlyCollection<string> allowed)
    {
        var normalized =
            sectionKey?.Trim();

        var definition =
            ComplianceOperationsSettingsCatalog.Find(
                normalized)
            ??
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status404NotFound,
                "compliance.settings.section_not_found",
                "Compliance Operations settings section was not found.");

        if (
            !allowed.Contains(
                definition.Key,
                StringComparer.Ordinal))
        {
            throw Validation(
                "compliance.settings.selector.section_invalid",
                "The requested selector is not available for this settings section.");
        }

        return definition;
    }

    private static Guid[]
        NormalizeIds(
            string? ids)
    {
        if (
            string.IsNullOrWhiteSpace(
                ids))
        {
            return [];
        }

        var values =
            ids.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

        if (
            values.Length >
                MaximumTake)
        {
            throw Validation(
                "compliance.settings.selector.ids_invalid",
                $"Settings selector exact IDs cannot exceed {MaximumTake} values.");
        }

        var result =
            new HashSet<Guid>();

        foreach (var value in values)
        {
            if (
                !Guid.TryParse(
                    value,
                    out var id) ||
                id == Guid.Empty)
            {
                throw Validation(
                    "compliance.settings.selector.ids_invalid",
                    "Settings selector exact IDs must contain valid non-empty GUID values.");
            }

            result.Add(
                id);
        }

        return result.ToArray();
    }
    private static string?
        NormalizeSearch(
            string? search)
    {
        var normalized =
            string.IsNullOrWhiteSpace(
                search)
                ? null
                : search.Trim();

        if (
            normalized?.Length >
                MaximumSearchLength)
        {
            throw Validation(
                "compliance.settings.selector.search_invalid",
                $"Settings selector search cannot exceed {MaximumSearchLength} characters.");
        }

        return normalized;
    }

    private static void
        ValidateTake(
            int take)
    {
        if (
            take < 1 ||
            take > MaximumTake)
        {
            throw Validation(
                "compliance.settings.selector.take_invalid",
                $"Settings selector take must be between 1 and {MaximumTake}.");
        }
    }

    private static void
        RequireSameContext(
            AuthorizedComplianceOperationsTarget left,
            AuthorizedComplianceOperationsTarget right)
    {
        if (
            left.SecurityContext.UserId !=
                right.SecurityContext.UserId ||
            left.SecurityContext.ActorOrganizationId !=
                right.SecurityContext.ActorOrganizationId ||
            left.SecurityContext.TargetOrganizationId !=
                right.SecurityContext.TargetOrganizationId ||
            left.SecurityContext.AccessGrantId !=
                right.SecurityContext.AccessGrantId ||
            left.SecurityContext.AccessPath !=
                right.SecurityContext.AccessPath)
        {
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status409Conflict,
                "compliance.settings.security_context_changed",
                "The active security context changed while resolving Settings selector options. Reload before retrying.");
        }
    }

    private static
        ComplianceOperationsSettingsException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);

    private sealed record
        AllowedOrganization(
            Guid Id,
            string Name);
}