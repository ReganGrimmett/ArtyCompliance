using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.Authority;
using Arty.Application.ComplianceOperations;
using Arty.Contracts.ComplianceOperations;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed class ComplianceOperationsSettingsException
    : Exception
{
    public ComplianceOperationsSettingsException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class ComplianceOperationsSettingsService
{
    private readonly ArtyDbContext _controlDb;
    private readonly ComplianceOperationsAccessService _access;
    private readonly TenantDbContextResolver _resolver;
    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;

    public ComplianceOperationsSettingsService(
        ArtyDbContext controlDb,
        ComplianceOperationsAccessService access,
        TenantDbContextResolver resolver, IArtimationConnectionExecutionAuthority? connectionAuthority = null)
    {
        _controlDb = controlDb;
        _access = access;
        _resolver = resolver;
        _connectionAuthority = connectionAuthority ?? ArtimationConnectionExecutionAuthorityUnavailable.Instance;
    }

    public async Task<ComplianceOperationsSettingsBundleResponse>
        GetBundleAsync(
            ComplianceOperationsTarget target,
            CancellationToken cancellationToken = default)
    {
        var access =
            await _access.RequireAsync(
                target,
                Arty.Application.Security.ArtyPermissions
                    .ComplianceOperations
                    .Workspace
                    .View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        var tenantService =
            new ComplianceOperationsSettingsTenantService(
                db);

        var sections =
            new List<ComplianceOperationsSettingsSectionResponse>();

        foreach (
            var definition
            in ComplianceOperationsSettingsCatalog.Definitions)
        {
            if (!access.Can(definition.ViewPermission))
            {
                continue;
            }

            sections.Add(
                await tenantService.GetSectionAsync(
                    target.Id,
                    definition.Key,
                    definition.DisplayName,
                    cancellationToken));
        }

        return new(
            target.Kind,
            target.Id,
            sections);
    }

    public async Task<ComplianceOperationsSettingsSectionResponse>
        GetSectionAsync(
            ComplianceOperationsTarget target,
            string sectionKey,
            CancellationToken cancellationToken = default)
    {
        var definition =
            RequireDefinition(
                sectionKey);

        _ =
            await _access.RequireAsync(
                target,
                definition.ViewPermission,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new
            ComplianceOperationsSettingsTenantService(
                db)
            .GetSectionAsync(
                target.Id,
                definition.Key,
                definition.DisplayName,
                cancellationToken);
    }

    public async Task<ComplianceOperationsSettingsSectionResponse>
        UpdateSectionAsync(
            ComplianceOperationsTarget target,
            string sectionKey,
            UpdateComplianceOperationsSettingsSectionRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var definition =
            RequireDefinition(
                sectionKey);

        var initialAccess =
            await _access.RequireAsync(
                target,
                definition.ManagePermission,
                cancellationToken);

        ComplianceOperationsSettingsNormalizedSection normalized;

        try
        {
            normalized =
                ComplianceOperationsSettingsSchema.Normalize(
                    definition.Key,
                    request.Configuration);
        }
        catch (
            ComplianceOperationsSettingsValidationException
                exception)
        {
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status422UnprocessableEntity,
                exception.Code,
                exception.Message);
        }

        await ValidatePrincipalReferencesAsync(
            target,
            initialAccess,
            normalized.PrincipalReferences,
            cancellationToken);

        /*
         * Re-evaluate live authorization immediately before the
         * authoritative tenant mutation. A permission/grant removal
         * during request processing must fail closed.
         */
        var finalAccess =
            await _access.RequireAsync(
                target,
                definition.ManagePermission,
                cancellationToken);

        if (
            initialAccess.SecurityContext.UserId !=
                finalAccess.SecurityContext.UserId ||
            initialAccess.SecurityContext.ActorOrganizationId !=
                finalAccess.SecurityContext.ActorOrganizationId ||
            initialAccess.SecurityContext.AccessGrantId !=
                finalAccess.SecurityContext.AccessGrantId ||
            initialAccess.SecurityContext.AccessPath !=
                finalAccess.SecurityContext.AccessPath
        )
        {
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status409Conflict,
                "compliance.settings.security_context_changed",
                "The active security context changed during the settings update. Reload before retrying.");
        }

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        var actorOrganizationId =
            finalAccess.SecurityContext.ActorOrganizationId
            ??
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status403Forbidden,
                "compliance.settings.actor_invalid",
                "Compliance Operations settings require an attributed actor Organization.");

        var actor =
            new ComplianceOperationsSettingsActor(
                finalAccess.SecurityContext.UserId,
                actorOrganizationId,
                finalAccess.SecurityContext.AccessPath.ToString(),
                finalAccess.SecurityContext.Designation?.ToString(),
                finalAccess.SecurityContext.AccessGrantId);

        try
        {
            await ComplianceOperationsSettingsTenantReferenceValidator
                .ValidateAsync(
                    db,
                    target.Id,
                    definition.Key,
                    normalized.ConfigurationJson,
                    cancellationToken, _connectionAuthority);

            if (
                string.Equals(
                    definition.Key,
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    StringComparison.Ordinal) &&
                await ComplianceOperationsSettingsTenantReferenceValidator
                    .DataSourceBindingsChangedAsync(
                        db,
                        target.Id,
                        normalized.ConfigurationJson,
                        cancellationToken))
            {
                var configureAccess =
                    await _access.RequireAsync(
                        target,
                        Arty.Application.Security.ArtyPermissions
                            .ComplianceOperations
                            .Sources
                            .Configure,
                        cancellationToken);

                if (
                    finalAccess.SecurityContext.UserId !=
                        configureAccess.SecurityContext.UserId ||
                    finalAccess.SecurityContext.ActorOrganizationId !=
                        configureAccess.SecurityContext.ActorOrganizationId ||
                    finalAccess.SecurityContext.AccessGrantId !=
                        configureAccess.SecurityContext.AccessGrantId ||
                    finalAccess.SecurityContext.AccessPath !=
                        configureAccess.SecurityContext.AccessPath)
                {
                    throw new ComplianceOperationsSettingsException(
                        StatusCodes.Status409Conflict,
                        "compliance.settings.security_context_changed",
                        "The active security context changed during Data Source configuration. Reload before retrying.");
                }
            }

            return await new
                ComplianceOperationsSettingsTenantService(
                    db)
                .SaveSectionAsync(
                    target.Id,
                    definition.Key,
                    definition.DisplayName,
                    normalized.ConfigurationJson,
                    request.ExpectedConcurrencyToken,
                    actor,
                    cancellationToken);
        }
        catch (ComplianceMicrosoftRuntimeException exception) when (exception.StatusCode == 503)
        {
            throw new ComplianceOperationsSettingsException(503, exception.Code,
                "Approved Microsoft Connection source authority is unavailable.");
        }
        catch (
            ComplianceOperationsSettingsTenantReferenceException
                exception)
        {
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status422UnprocessableEntity,
                exception.Code,
                exception.Message);
        }
        catch (
            ComplianceOperationsSettingsTenantConcurrencyException
                exception)
        {
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status409Conflict,
                "compliance.settings.concurrency",
                exception.Message);
        }
        catch (
            ComplianceOperationsSettingsTenantPersistenceException
                exception)
        {
            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status409Conflict,
                "compliance.settings.persistence_conflict",
                exception.Message);
        }
    }

    private async Task ValidatePrincipalReferencesAsync(
        ComplianceOperationsTarget target,
        AuthorizedComplianceOperationsTarget access,
        IReadOnlyList<ComplianceSettingsPrincipalReference> principals,
        CancellationToken cancellationToken)
    {
        if (principals.Count == 0)
        {
            return;
        }

        var allowedOrganizations =
            new HashSet<Guid>
            {
                target.Id
            };

        if (
            access.SecurityContext.AccessPath ==
                AccessPath.ProviderDelegated &&
            access.SecurityContext.ActorOrganizationId.HasValue
        )
        {
            allowedOrganizations.Add(
                access.SecurityContext.ActorOrganizationId.Value);
        }

        foreach (var principal in principals)
        {
            if (
                !allowedOrganizations.Contains(
                    principal.OrganizationId)
            )
            {
                throw new ComplianceOperationsSettingsException(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.settings.principal.organization_invalid",
                    "Settings principal references must belong to the target Organization or the active delegated Provider Organization.");
            }

            if (
                string.Equals(
                    principal.Kind,
                    ComplianceSettingsPrincipalKinds.User,
                    StringComparison.Ordinal)
            )
            {
                var userId =
                    principal.Id.ToString("D");

                var exists =
                    await _controlDb
                        .OrganizationMemberships
                        .AsNoTracking()
                        .AnyAsync(
                            value =>
                                value.OrganizationId ==
                                    principal.OrganizationId &&
                                value.UserId ==
                                    userId &&
                                value.User.IsActive &&
                                value.Organization.IsActive,
                            cancellationToken);

                if (!exists)
                {
                    throw new ComplianceOperationsSettingsException(
                        StatusCodes.Status422UnprocessableEntity,
                        "compliance.settings.principal.user_invalid",
                        "A referenced settings user is not an active member of the permitted Organization.");
                }

                continue;
            }

            if (
                string.Equals(
                    principal.Kind,
                    ComplianceSettingsPrincipalKinds.Role,
                    StringComparison.Ordinal)
            )
            {
                var exists =
                    await _controlDb.ArtyRoles
                        .AsNoTracking()
                        .AnyAsync(
                            value =>
                                value.Id ==
                                    principal.Id,
                            cancellationToken);

                if (!exists)
                {
                    throw new ComplianceOperationsSettingsException(
                        StatusCodes.Status422UnprocessableEntity,
                        "compliance.settings.principal.role_invalid",
                        "A referenced settings role does not exist.");
                }

                continue;
            }

            throw new ComplianceOperationsSettingsException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.settings.principal.kind_invalid",
                "Settings principal kind must be User or Role.");
        }
    }

    private static ComplianceOperationsSettingsSectionDefinition
        RequireDefinition(
            string? sectionKey)
    {
        var normalized =
            sectionKey?.Trim();

        return ComplianceOperationsSettingsCatalog.Find(
                   normalized)
               ??
               throw new ComplianceOperationsSettingsException(
                   StatusCodes.Status404NotFound,
                   "compliance.settings.section_not_found",
                   "Compliance Operations settings section was not found.");
    }
}