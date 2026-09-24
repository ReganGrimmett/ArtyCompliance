using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Artimation;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceEntraSourceSyncLiveValidationState(
        Guid OrganizationId,
        bool EntraConfigured,
        Guid? ConnectionId,
        Guid? ConnectionVersionId,
        bool ConnectionIdentityComplete,
        int RunCount,
        bool RunScopesValidated,
        bool RunsPersisted,
        bool SourceHealthValidated,
        string? SourceAuthorityKey,
        int UserBindingCount,
        int GroupBindingCount,
        int PrivilegedBindingCount,
        int PrivilegedTotalBindingCount,
        int PrivilegedUnboundBindingCount,
        int PrivilegedObservationCount,
        int PrivilegedCurrentCanonicalCount,
        string PrivilegedUnboundMatchMethods,
        int PrivilegedReadTotalCount,
        int PrivilegedReadDistinctUserCount,
        int PrivilegedReadDirectCount,
        int PrivilegedReadGroupBasedCount,
        bool PrivilegedReadProjectionValidated,
        bool CanonicalReferencesValidated,
        bool UserInventoryObserved,
        bool Passed,
        string? FailureCode,
        string? FailureMessage);

public sealed record
    ComplianceEntraSourceSyncLiveConfigurationCandidate(
        Guid ConnectionId,
        string Status,
        int? PublishedVersionNumber,
        Guid? ConnectionVersionId,
        string? AuthenticationMode,
        bool CredentialReferencePresent,
        bool CredentialReferenceOpaque,
        bool Executable,
        string? FailureCode);

public sealed record
    ComplianceEntraSourceSyncLiveConfigurationState(
        Guid OrganizationId,
        string? OrganizationName,
        string? OrganizationSlug,
        bool OrganizationActive,
        IReadOnlyList<string>
            EnabledEntraExternalTenantIds,
        bool DataSourcesSectionPersisted,
        bool EntraRulePresent,
        Guid? ConfiguredConnectionId,
        Guid? ConfiguredConnectionVersionId,
        bool ConfiguredConnectionIdentityComplete,
        IReadOnlyList<
            ComplianceEntraSourceSyncLiveConfigurationCandidate>
            Candidates);

public sealed record
    ComplianceEntraSourceSyncLiveOperatorCandidate(
        Guid UserId,
        string DisplayName,
        string? Email,
        bool MatchingEntraIdentity,
        int MatchingEntraIdentityCount);

public sealed record
    ComplianceEntraSourceSyncLiveOperatorInspectionResult(
        Guid OrganizationId,
        string? OrganizationName,
        Guid DirectoryTenantId,
        IReadOnlyList<
            ComplianceEntraSourceSyncLiveOperatorCandidate>
            Candidates);

public sealed record
    ComplianceEntraSourceSyncLiveProvisioningRequest(
        string? DirectoryTenantId,
        string? ClientId,
        string? CredentialReference,
        string? OperatorUserId);

public sealed record
    ComplianceEntraSourceSyncLiveProvisioningResult(
        Guid OrganizationId,
        Guid ConnectionId,
        Guid ConnectionVersionId,
        int ConnectionVersionNumber,
        int SettingsVersion,
        bool ConnectionResolved,
        bool EntraSourceBound);

public sealed class
    ComplianceEntraSourceSyncLiveValidationMaintenanceService
{
    private const string LiveGraphConnectionKey =
        "compliance.entra.graph";

    private static readonly IReadOnlyList<string>
        EntraApprovedScopes =
        Array.AsReadOnly(
            new[]
            {
                "User.Read.All",
                "AuditLog.Read.All",
                "Group.Read.All",
                "GroupMember.Read.All",
                "RoleManagement.Read.Directory",
                "RoleAssignmentSchedule.Read.Directory",
                "RoleEligibilitySchedule.Read.Directory"
            });

    private readonly ArtyDbContext
        _controlPlane;

    private readonly TenantDbContextResolver
        _resolver;

    private readonly
        ComplianceOperationsSourceSyncDispatcherTenantService
        _dispatcher;

    private readonly
        ComplianceMicrosoftConnectionTenantService
        _connections;

    public
        ComplianceEntraSourceSyncLiveValidationMaintenanceService(
            ArtyDbContext controlPlane,
            TenantDbContextResolver resolver,
            ComplianceOperationsSourceSyncDispatcherTenantService
                dispatcher,
            ComplianceMicrosoftConnectionTenantService
                connections)
    {
        _controlPlane =
            controlPlane ??
            throw new ArgumentNullException(
                nameof(controlPlane));

        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));

        _dispatcher =
            dispatcher ??
            throw new ArgumentNullException(
                nameof(dispatcher));

        _connections =
            connections ??
            throw new ArgumentNullException(
                nameof(connections));
    }

    public async Task<
        IReadOnlyList<
            ComplianceEntraSourceSyncLiveConfigurationState>>
        InspectAllAsync(
            CancellationToken cancellationToken = default)
    {
        var targetOrganizationIds =
            await LoadAuthoritativeOrganizationsAsync(
                cancellationToken);

        var states =
            new List<
                ComplianceEntraSourceSyncLiveConfigurationState>(
                    targetOrganizationIds.Length);

        foreach (
            var targetOrganizationId
            in targetOrganizationIds)
        {
            states.Add(
                await InspectOneAsync(
                    targetOrganizationId,
                    cancellationToken));
        }

        return states;
    }

    public async Task<
        ComplianceEntraSourceSyncLiveOperatorInspectionResult>
        InspectProvisioningOperatorsAsync(
            string? directoryTenantIdText,
            CancellationToken cancellationToken = default)
    {
        if (
            !Guid.TryParse(
                directoryTenantIdText,
                out var directoryTenantId) ||
            directoryTenantId ==
                Guid.Empty)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.operator_inspection.directory_tenant_invalid",
                    "A valid Microsoft Entra directory tenant ID is required.");
        }

        /*
         * Reuse the existing canonical-authority/configuration inspector
         * rather than introducing a second target-resolution authority.
         */
        var configurationStates =
            await InspectAllAsync(
                cancellationToken);

        var matchingStates =
            configurationStates
                .Where(
                    state =>
                        state.EnabledEntraExternalTenantIds
                            .Any(
                                value =>
                                    Guid.TryParse(
                                        value,
                                        out var parsed) &&
                                    parsed ==
                                        directoryTenantId))
                .ToArray();

        if (matchingStates.Length == 0)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.operator_inspection.target_not_found",
                    "No canonically authoritative Organization is mapped to the requested Microsoft Entra directory tenant.");
        }

        if (matchingStates.Length != 1)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.operator_inspection.target_ambiguous",
                    "The requested Microsoft Entra directory tenant maps to more than one canonically authoritative Organization.");
        }

        var target =
            matchingStates[0];

        var members =
            await _controlPlane
                .OrganizationMemberships
                .AsNoTracking()
                .Where(
                    value =>
                        value.OrganizationId ==
                            target.OrganizationId &&
                        value.User.IsActive &&
                        value.Organization.IsActive)
                .Select(
                    value =>
                        new
                        {
                            value.UserId,
                            value.User.DisplayName,
                            value.User.Email
                        })
                .Distinct()
                .OrderBy(
                    value =>
                        value.DisplayName)
                .ThenBy(
                    value =>
                        value.UserId)
                .ToArrayAsync(
                    cancellationToken);

        var parseableMembers =
            members
                .Select(
                    member =>
                    {
                        var parsed =
                            Guid.TryParse(
                                member.UserId,
                                out var userId);

                        return new
                        {
                            Parsed = parsed,
                            UserId = userId,
                            member.DisplayName,
                            member.Email
                        };
                    })
                .Where(
                    value =>
                        value.Parsed &&
                        value.UserId !=
                            Guid.Empty)
                .ToArray();

        var memberUserIds =
            parseableMembers
                .Select(
                    value =>
                        value.UserId.ToString("D"))
                .ToArray();

        var identities =
            memberUserIds.Length == 0
                ? Array.Empty<
                    ComplianceEntraOperatorIdentityProjection>()
                : await _controlPlane
                    .UserExternalIdentities
                    .AsNoTracking()
                    .Where(
                        value =>
                            memberUserIds.Contains(
                                value.UserId) &&
                            value.ProviderType ==
                                IdentityProviderType
                                    .MicrosoftEntra &&
                            value.ExternalTenantId !=
                                null)
                    .Select(
                        value =>
                            new
                                ComplianceEntraOperatorIdentityProjection(
                                    value.UserId,
                                    value.ExternalTenantId!))
                    .ToArrayAsync(
                        cancellationToken);

        var candidates =
            parseableMembers
                .Select(
                    member =>
                    {
                        var matchingIdentityCount =
                            identities.Count(
                                identity =>
                                    string.Equals(
                                        identity.UserId,
                                        member.UserId.ToString("D"),
                                        StringComparison.OrdinalIgnoreCase) &&
                                    Guid.TryParse(
                                        identity.ExternalTenantId,
                                        out var identityTenantId) &&
                                    identityTenantId ==
                                        directoryTenantId);

                        return new
                            ComplianceEntraSourceSyncLiveOperatorCandidate(
                                member.UserId,
                                member.DisplayName,
                                member.Email,
                                matchingIdentityCount > 0,
                                matchingIdentityCount);
                    })
                .OrderByDescending(
                    value =>
                        value.MatchingEntraIdentity)
                .ThenBy(
                    value =>
                        value.DisplayName,
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(
                    value =>
                        value.UserId)
                .ToArray();

        return new(
            target.OrganizationId,
            target.OrganizationName,
            directoryTenantId,
            candidates);
    }

    private sealed record
        ComplianceEntraOperatorIdentityProjection(
            string UserId,
            string ExternalTenantId);

    public async Task<
        ComplianceEntraSourceSyncLiveProvisioningResult>
        ProvisionAsync(
            ComplianceEntraSourceSyncLiveProvisioningRequest
                request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        if (
            !Guid.TryParse(
                request.DirectoryTenantId,
                out var directoryTenantId) ||
            directoryTenantId ==
                Guid.Empty)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.directory_tenant_invalid",
                    "A valid Microsoft Entra directory tenant ID is required.");
        }

        if (
            !Guid.TryParse(
                request.ClientId,
                out var clientId) ||
            clientId ==
                Guid.Empty)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.client_id_invalid",
                    "A valid Microsoft Entra application client ID is required.");
        }

        if (
            string.IsNullOrWhiteSpace(
                request.CredentialReference) ||
            !request.CredentialReference
                .Trim()
                .StartsWith(
                    "secretref:",
                    StringComparison.OrdinalIgnoreCase))
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.credential_reference_invalid",
                    "The Microsoft Graph credential must be supplied as an opaque secretref reference.");
        }

        var credentialReference =
            request.CredentialReference.Trim();

        var authoritativeOrganizationIds =
            await LoadAuthoritativeOrganizationsAsync(
                cancellationToken);

        var enabledEntraProviders =
            await _controlPlane
                .OrganizationIdentityProviders
                .AsNoTracking()
                .Where(
                    value =>
                        authoritativeOrganizationIds.Contains(
                            value.OrganizationId) &&
                        value.ProviderType ==
                            IdentityProviderType.MicrosoftEntra &&
                        value.IsEnabled &&
                        value.Organization.IsActive &&
                        value.ExternalTenantId !=
                            null)
                .Select(
                    value =>
                        new
                        {
                            value.OrganizationId,
                            value.ExternalTenantId
                        })
                .ToArrayAsync(
                    cancellationToken);

        var matchingOrganizationIds =
            enabledEntraProviders
                .Where(
                    value =>
                        Guid.TryParse(
                            value.ExternalTenantId,
                            out var parsedTenantId) &&
                        parsedTenantId ==
                            directoryTenantId)
                .Select(
                    value =>
                        value.OrganizationId)
                .Distinct()
                .ToArray();

        if (matchingOrganizationIds.Length == 0)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.target_not_found",
                    "No canonically authoritative Organization is mapped to the requested Microsoft Entra directory tenant.");
        }

        if (matchingOrganizationIds.Length != 1)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.target_ambiguous",
                    "The requested Microsoft Entra directory tenant maps to more than one canonically authoritative Organization.");
        }

        var targetOrganizationId =
            matchingOrganizationIds[0];

        var operatorUserId =
            await ResolveProvisioningOperatorUserIdAsync(
                targetOrganizationId,
                request.OperatorUserId,
                cancellationToken);

        await using var db =
            await _resolver
                .CreateForTrustedMaintenanceAsync(
                    targetOrganizationId,
                    cancellationToken);

        var settingsService =
            new ComplianceOperationsSettingsTenantService(
                db);

        var currentDataSources =
            await settingsService.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .DataSources,
                "Data Sources",
                cancellationToken);

        var configuration =
            currentDataSources.Configuration
                .Deserialize<
                    ComplianceDataSourcesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
            ??
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.data_sources_invalid",
                    "Compliance Operations Data Sources configuration could not be loaded.");

        var entraRules =
            configuration.Sources
                .Where(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Entra,
                            StringComparison.Ordinal))
                .ToArray();

        if (entraRules.Length != 1)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.entra_rule_invalid",
                    "Compliance Operations must contain exactly one canonical Entra data-source rule.");
        }

        var entraRule =
            entraRules[0];

        if (
            entraRule.ConnectionId.HasValue ||
            entraRule.ConnectionVersionId.HasValue)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.source_already_bound",
                    "The target Organization already has an Entra source connection configured.");
        }

        var existingGraphConnection =
            await db
                .ArtimationConnections
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        (
                            value.ServiceType ==
                                ComplianceMicrosoftRuntimeRules
                                    .MicrosoftGraphServiceType ||
                            value.Key ==
                                LiveGraphConnectionKey
                        ),
                    cancellationToken);

        if (existingGraphConnection)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.graph_connection_exists",
                    "The target Organization already contains a Microsoft Graph Artimation Connection or the reserved Compliance Entra connection key.");
        }

        var expectedSettingsConcurrencyToken =
            currentDataSources.IsDefault
                ? null
                : currentDataSources.ConcurrencyToken;

        if (
            !currentDataSources.IsDefault &&
            !expectedSettingsConcurrencyToken.HasValue)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.settings_concurrency_missing",
                    "Persisted Data Sources settings are missing their concurrency token.");
        }

        var artimationActor =
            new ArtimationActorContext(
                operatorUserId,
                targetOrganizationId,
                targetOrganizationId,
                "DirectMember",
                null,
                null);

        var settingsActor =
            new ComplianceOperationsSettingsActor(
                operatorUserId,
                targetOrganizationId,
                "DirectMember",
                null,
                null);

        var cloud =
            ComplianceMicrosoftRuntimeRules.ResolveCloud(
                "Commercial");

        await using var transaction =
            await db.Database
                .BeginTransactionAsync(
                    cancellationToken);

        try
        {
            var connectionService =
                new ArtimationConnectionTenantService(
                    db);

            var connection =
                await connectionService.CreateAsync(
                    new CreateArtimationConnectionCommand(
                        targetOrganizationId,
                        LiveGraphConnectionKey,
                        ComplianceMicrosoftRuntimeRules
                            .MicrosoftGraphServiceType,
                        artimationActor),
                    cancellationToken);

            var metadataJson =
                JsonSerializer.Serialize(
                    new ComplianceMicrosoftConnectionMetadata(
                        directoryTenantId,
                        clientId),
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions);

            var publishedVersion =
                await connectionService.PublishVersionAsync(
                    new PublishArtimationConnectionVersionCommand(
                        connection.Id,
                        connection.ConcurrencyToken,
                        new ArtimationConnectionVersionDraft(
                            cloud.CloudEnvironment,
                            ArtimationAuthenticationModes
                                .ApplicationOAuth,
                            credentialReference,
                            new[]
                            {
                                cloud.GraphRoot.Host,
                                cloud.AuthorityRoot.Host
                            },
                            EntraApprovedScopes,
                            Array.Empty<string>(),
                            Array.Empty<string>(),
                            metadataJson),
                        artimationActor),
                    cancellationToken);

            var resolved =
                await _connections.ResolveAsync(
                    db,
                    targetOrganizationId,
                    connection.Id,
                    publishedVersion.ConnectionVersionId,
                    cancellationToken);

            var connectionResolved =
                resolved.TargetOrganizationId ==
                    targetOrganizationId &&
                resolved.DirectoryTenantId ==
                    directoryTenantId &&
                resolved.ClientId ==
                    clientId &&
                string.Equals(
                    resolved.CredentialReference,
                    credentialReference,
                    StringComparison.Ordinal) &&
                EntraApprovedScopes.All(
                    permission =>
                        resolved.ApprovedScopes.Contains(
                            permission,
                            StringComparer.Ordinal));

            Require(
                connectionResolved,
                "compliance.entra.live.provision.connection_resolution_invalid",
                "The published Microsoft Graph Artimation Connection did not resolve to the requested target, tenant, client, credential reference, and approved permissions.");

            entraRule.ConnectionId =
                connection.Id;

            entraRule.ConnectionVersionId =
                publishedVersion.ConnectionVersionId;

            var normalized =
                ComplianceOperationsSettingsSchema.Normalize(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    JsonSerializer.SerializeToElement(
                        configuration,
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions));

            var saved =
                await settingsService.SaveSectionAsync(
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    "Data Sources",
                    normalized.ConfigurationJson,
                    expectedSettingsConcurrencyToken,
                    settingsActor,
                    cancellationToken);

            var persistedConfiguration =
                await LoadDataSourcesAsync(
                    db,
                    targetOrganizationId,
                    cancellationToken);

            var persistedEntraRule =
                persistedConfiguration.Sources
                    .Single(
                        value =>
                            string.Equals(
                                value.SourceKey,
                                ComplianceOperationsSourceKeys
                                    .Entra,
                                StringComparison.Ordinal));

            var sourceBound =
                persistedEntraRule.ConnectionId ==
                    connection.Id &&
                persistedEntraRule.ConnectionVersionId ==
                    publishedVersion.ConnectionVersionId &&
                !saved.IsDefault &&
                saved.Version > 0 &&
                saved.ConcurrencyToken.HasValue;

            Require(
                sourceBound,
                "compliance.entra.live.provision.source_binding_invalid",
                "The published Microsoft Graph connection was not persisted as the canonical Entra Data Source binding.");

            await transaction.CommitAsync(
                cancellationToken);

            return new(
                targetOrganizationId,
                connection.Id,
                publishedVersion.ConnectionVersionId,
                publishedVersion.VersionNumber,
                saved.Version,
                connectionResolved,
                sourceBound);
        }
        catch
        {
            await transaction.RollbackAsync(
                cancellationToken);

            throw;
        }
    }

    private async Task<Guid>
        ResolveProvisioningOperatorUserIdAsync(
            Guid targetOrganizationId,
            string? requestedOperatorUserId,
            CancellationToken cancellationToken)
    {
        var membershipUserIds =
            await _controlPlane
                .OrganizationMemberships
                .AsNoTracking()
                .Where(
                    value =>
                        value.OrganizationId ==
                            targetOrganizationId &&
                        value.User.IsActive &&
                        value.Organization.IsActive)
                .Select(
                    value =>
                        value.UserId)
                .Distinct()
                .ToArrayAsync(
                    cancellationToken);

        var candidateUserIds =
            membershipUserIds
                .Select(
                    value =>
                        Guid.TryParse(
                            value,
                            out var parsed)
                            ? (Guid?)parsed
                            : null)
                .Where(
                    value =>
                        value.HasValue &&
                        value.Value !=
                            Guid.Empty)
                .Select(
                    value =>
                        value!.Value)
                .Distinct()
                .ToArray();

        if (
            !string.IsNullOrWhiteSpace(
                requestedOperatorUserId))
        {
            if (
                !Guid.TryParse(
                    requestedOperatorUserId,
                    out var requested) ||
                requested ==
                    Guid.Empty)
            {
                throw new
                    ComplianceEntraSourceSyncLiveValidationException(
                        "compliance.entra.live.provision.operator_invalid",
                        "The explicit provisioning operator user ID is invalid.");
            }

            if (
                !candidateUserIds.Contains(
                    requested))
            {
                throw new
                    ComplianceEntraSourceSyncLiveValidationException(
                        "compliance.entra.live.provision.operator_not_member",
                        "The explicit provisioning operator is not an active direct member of the target Organization.");
            }

            return requested;
        }

        if (candidateUserIds.Length == 0)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.operator_missing",
                    "No attributable active direct-member operator could be resolved for the target Organization.");
        }

        if (candidateUserIds.Length != 1)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.provision.operator_ambiguous",
                    "More than one active direct-member operator exists. Supply ARTY_COMPLIANCE_LIVE_OPERATOR_USER_ID explicitly.");
        }

        return candidateUserIds[0];
    }

    public async Task<
        IReadOnlyList<
            ComplianceEntraSourceSyncLiveValidationState>>
        ValidateAllAsync(
            CancellationToken cancellationToken = default)
    {
        /*
         * Trusted maintenance enumerates only Organizations with
         * established canonical authority. It never bootstraps tenant
         * authority and never uses legacy tenant-registration paths.
         */
        var targetOrganizationIds =
            await LoadAuthoritativeOrganizationsAsync(
                cancellationToken);

        var states =
            new List<
                ComplianceEntraSourceSyncLiveValidationState>();

        foreach (
            var targetOrganizationId
            in targetOrganizationIds)
        {
            var state =
                await ValidateIfConfiguredAsync(
                    targetOrganizationId,
                    cancellationToken);

            if (state is not null)
            {
                states.Add(
                    state);
            }
        }

        return states;
    }

    private async Task<Guid[]>
        LoadAuthoritativeOrganizationsAsync(
            CancellationToken cancellationToken)
    {
        return
            await _controlPlane
                .OrganizationAuthorityStates
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.OrganizationId)
                .Select(
                    value =>
                        value.OrganizationId)
                .ToArrayAsync(
                    cancellationToken);
    }

    private async Task<
        ComplianceEntraSourceSyncLiveConfigurationState>
        InspectOneAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var organization =
            await _controlPlane
                .Organizations
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            targetOrganizationId,
                    cancellationToken);

        var persistedEntraTenantIds =
            await _controlPlane
                .OrganizationIdentityProviders
                .AsNoTracking()
                .Where(
                    value =>
                        value.OrganizationId ==
                            targetOrganizationId &&
                        value.ProviderType ==
                            IdentityProviderType
                                .MicrosoftEntra &&
                        value.IsEnabled &&
                        value.ExternalTenantId !=
                            null)
                .Select(
                    value =>
                        value.ExternalTenantId!)
                .ToArrayAsync(
                    cancellationToken);

        var enabledEntraExternalTenantIds =
            persistedEntraTenantIds
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .Select(
                    value =>
                        value.Trim())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        await using var db =
            await _resolver
                .CreateForTrustedMaintenanceAsync(
                    targetOrganizationId,
                    cancellationToken);

        var persistedSection =
            await db
                .Set<ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            ComplianceOperationsSettingsSectionKeys
                                .DataSources,
                    cancellationToken);

        var configuration =
            await LoadDataSourcesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        var entraRule =
            configuration.Sources
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Entra,
                            StringComparison.Ordinal));

        var graphConnections =
            await db
                .ArtimationConnections
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ServiceType ==
                            ComplianceMicrosoftRuntimeRules
                                .MicrosoftGraphServiceType)
                .OrderBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var candidates =
            new List<
                ComplianceEntraSourceSyncLiveConfigurationCandidate>(
                    graphConnections.Length);

        foreach (
            var connection
            in graphConnections)
        {
            ArtimationConnectionVersion?
                publishedVersion =
                    null;

            if (
                connection
                    .CurrentPublishedVersionNumber
                    .HasValue)
            {
                var publishedVersionNumber =
                    connection
                        .CurrentPublishedVersionNumber
                        .Value;

                publishedVersion =
                    await db
                        .ArtimationConnectionVersions
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            value =>
                                value.ArtimationConnectionId ==
                                    connection.Id &&
                                value.VersionNumber ==
                                    publishedVersionNumber,
                            cancellationToken);
            }

            var credentialReferencePresent =
                !string.IsNullOrWhiteSpace(
                    publishedVersion?
                        .CredentialReference);

            var credentialReferenceOpaque =
                credentialReferencePresent &&
                publishedVersion!
                    .CredentialReference!
                    .Trim()
                    .StartsWith(
                        "secretref:",
                        StringComparison
                            .OrdinalIgnoreCase);

            var executable =
                false;

            string? failureCode =
                null;

            if (publishedVersion is null)
            {
                failureCode =
                    "artimation.connection.published_version_missing";
            }
            else
            {
                try
                {
                    _ =
                        await _connections
                            .ResolveAsync(
                                db,
                                targetOrganizationId,
                                connection.Id,
                                publishedVersion.Id,
                                cancellationToken);

                    executable =
                        true;
                }
                catch (
                    ComplianceMicrosoftRuntimeException
                        exception)
                {
                    failureCode =
                        exception.Code;
                }
            }

            candidates.Add(
                new(
                    connection.Id,
                    connection.Status,
                    connection
                        .CurrentPublishedVersionNumber,
                    publishedVersion?.Id,
                    publishedVersion?
                        .AuthenticationMode,
                    credentialReferencePresent,
                    credentialReferenceOpaque,
                    executable,
                    failureCode));
        }

        return new(
            targetOrganizationId,
            organization?.Name,
            organization?.Slug,
            organization?.IsActive ??
                false,
            enabledEntraExternalTenantIds,
            persistedSection is not null,
            entraRule is not null,
            entraRule?.ConnectionId,
            entraRule?.ConnectionVersionId,
            entraRule?.ConnectionId.HasValue ==
                true &&
            entraRule.ConnectionVersionId.HasValue,
            candidates);
    }

    private async Task<
        ComplianceEntraSourceSyncLiveValidationState?>
        ValidateIfConfiguredAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var state =
            new ValidationAccumulator(
                targetOrganizationId);

        try
        {
            await using var db =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        targetOrganizationId,
                        cancellationToken);

            var configuration =
                await LoadDataSourcesAsync(
                    db,
                    targetOrganizationId,
                    cancellationToken);

            var entraRule =
                configuration.Sources
                    .SingleOrDefault(
                        value =>
                            string.Equals(
                                value.SourceKey,
                                ComplianceOperationsSourceKeys
                                    .Entra,
                                StringComparison.Ordinal));

            /*
             * Default configuration intentionally contains no
             * connection identity. Those tenants are outside this
             * live-source validation and are skipped.
             */
            if (
                entraRule is null ||
                (
                    !entraRule.ConnectionId.HasValue &&
                    !entraRule.ConnectionVersionId.HasValue
                )
            )
            {
                return null;
            }

            state.EntraConfigured =
                true;

            state.ConnectionId =
                entraRule.ConnectionId;

            state.ConnectionVersionId =
                entraRule.ConnectionVersionId;

            state.ConnectionIdentityComplete =
                entraRule.ConnectionId.HasValue &&
                entraRule.ConnectionVersionId.HasValue;

            Require(
                state.ConnectionIdentityComplete,
                "compliance.entra.live.connection_identity_incomplete",
                "Configured Entra source connection identity is incomplete.");

            var connectionId =
                entraRule.ConnectionId!.Value;

            var connectionVersionId =
                entraRule.ConnectionVersionId!.Value;

            /*
             * The maintenance command deliberately invokes the same
             * dispatcher used by governed source-sync operations.
             * No user or actor identity is fabricated for maintenance.
             */
            var idempotencyKey =
                $"maintenance:entra-live:{Guid.NewGuid():N}";

            var dispatch =
                await _dispatcher.DispatchAsync(
                    db,
                    new ComplianceOperationsSourceSyncDispatchCommand(
                        targetOrganizationId,
                        ComplianceOperationsSourceKeys.Entra,
                        ComplianceOperationsSyncModes.Manual,
                        idempotencyKey),
                    cancellationToken);

            state.RunCount =
                dispatch.Runs.Count;

            var expectedScopes =
                new HashSet<string>(
                    new[]
                    {
                        ComplianceOperationsSyncScopes.Users,
                        ComplianceOperationsSyncScopes.Groups,
                        ComplianceOperationsSyncScopes
                            .PrivilegedAccess
                    },
                    StringComparer.Ordinal);

            var actualScopes =
                dispatch.Runs
                    .Select(
                        value =>
                            value.ScopeKey)
                    .ToHashSet(
                        StringComparer.Ordinal);

            state.RunScopesValidated =
                string.Equals(
                    dispatch.SourceKey,
                    ComplianceOperationsSourceKeys.Entra,
                    StringComparison.Ordinal) &&
                string.Equals(
                    dispatch.RequestedMode,
                    ComplianceOperationsSyncModes.Manual,
                    StringComparison.Ordinal) &&
                string.Equals(
                    dispatch.EffectiveMode,
                    ComplianceOperationsSyncModes.Manual,
                    StringComparison.Ordinal) &&
                dispatch.Runs.Count ==
                    expectedScopes.Count &&
                expectedScopes.SetEquals(
                    actualScopes) &&
                dispatch.Runs.All(
                    value =>
                        string.Equals(
                            value.Mode,
                            ComplianceOperationsSyncModes.Manual,
                            StringComparison.Ordinal) &&
                        string.Equals(
                            value.Status,
                            ComplianceOperationsSyncRunStatuses
                                .Succeeded,
                            StringComparison.Ordinal) &&
                        !value.WasReplay);

            Require(
                state.RunScopesValidated,
                "compliance.entra.live.dispatch_result_invalid",
                "Live Entra dispatcher did not complete all three canonical scopes successfully.");

            var runIds =
                dispatch.Runs
                    .Select(
                        value =>
                            value.SyncRunId)
                    .Distinct()
                    .ToArray();

            Require(
                runIds.Length ==
                    expectedScopes.Count,
                "compliance.entra.live.run_identity_invalid",
                "Live Entra dispatcher did not return three unique sync-run identifiers.");

            var persistedRuns =
                await db
                    .Set<ComplianceSourceSyncRun>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            runIds.Contains(
                                value.Id))
                    .ToArrayAsync(
                        cancellationToken);

            state.RunsPersisted =
                persistedRuns.Length ==
                    expectedScopes.Count &&
                persistedRuns.All(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys.Entra,
                            StringComparison.Ordinal) &&
                        string.Equals(
                            value.Mode,
                            ComplianceOperationsSyncModes.Manual,
                            StringComparison.Ordinal) &&
                        string.Equals(
                            value.Status,
                            ComplianceOperationsSyncRunStatuses
                                .Succeeded,
                            StringComparison.Ordinal) &&
                        value.CompletedAtUtc.HasValue &&
                        value.ConnectionId ==
                            connectionId &&
                        value.ConnectionVersionId ==
                            connectionVersionId &&
                        value.FailureCode is null &&
                        value.FailureSummary is null);

            Require(
                state.RunsPersisted,
                "compliance.entra.live.persisted_runs_invalid",
                "Persisted Entra sync runs do not match the successful live dispatcher result.");

            var authorityKeys =
                persistedRuns
                    .Select(
                        value =>
                            value.SourceAuthorityKey)
                    .Where(
                        value =>
                            !string.IsNullOrWhiteSpace(
                                value))
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase)
                    .ToArray();

            Require(
                authorityKeys.Length == 1,
                "compliance.entra.live.source_authority_invalid",
                "Live Entra sync runs did not converge on exactly one source authority.");

            state.SourceAuthorityKey =
                authorityKeys[0];

            var sourceAuthorityKey =
                state.SourceAuthorityKey;

            var healthRows =
                await db
                    .Set<ComplianceSourceHealth>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey)
                    .ToArrayAsync(
                        cancellationToken);

            state.SourceHealthValidated =
                healthRows.Length > 0 &&
                healthRows.All(
                    value =>
                        string.Equals(
                            value.Status,
                            ComplianceOperationsSourceHealthStatuses
                                .Healthy,
                            StringComparison.Ordinal) &&
                        value.ConnectionId ==
                            connectionId &&
                        value.ConnectionVersionId ==
                            connectionVersionId &&
                        value.ActiveSyncRunId is null &&
                        value.LastSuccessfulSyncAtUtc.HasValue &&
                        value.LastAttemptAtUtc.HasValue &&
                        value.ConsecutiveFailures == 0 &&
                        value.LastFailureCode is null);

            Require(
                state.SourceHealthValidated,
                "compliance.entra.live.source_health_invalid",
                "Persisted Entra source health does not represent a successful completed live sync.");

            /*
             * ComplianceUser and ComplianceGroup are intentionally
             * source-neutral canonical objects. Source ownership is
             * therefore proven through ComplianceSourceBinding before
             * validating the referenced canonical rows.
             */
            var bindings =
                await db
                    .Set<ComplianceSourceBinding>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.BindingState ==
                                ComplianceOperationsSourceBindingStates
                                    .Bound &&
                            value.CanonicalObjectId.HasValue &&
                            (
                                value.ObjectKind ==
                                    ComplianceOperationsSourceObjectKinds
                                        .User ||
                                value.ObjectKind ==
                                    ComplianceOperationsSourceObjectKinds
                                        .Group ||
                                value.ObjectKind ==
                                    ComplianceOperationsSourceObjectKinds
                                        .PrivilegedAssignment
                            ))
                    .Select(
                        value =>
                            new
                            {
                                value.ObjectKind,
                                value.CanonicalObjectId
                            })
                    .ToArrayAsync(
                        cancellationToken);

            var userIds =
                bindings
                    .Where(
                        value =>
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .User)
                    .Select(
                        value =>
                            value.CanonicalObjectId!.Value)
                    .Distinct()
                    .ToArray();

            var groupIds =
                bindings
                    .Where(
                        value =>
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .Group)
                    .Select(
                        value =>
                            value.CanonicalObjectId!.Value)
                    .Distinct()
                    .ToArray();

            var privilegedIds =
                bindings
                    .Where(
                        value =>
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .PrivilegedAssignment)
                    .Select(
                        value =>
                            value.CanonicalObjectId!.Value)
                    .Distinct()
                    .ToArray();

            state.UserBindingCount =
                userIds.Length;

            state.GroupBindingCount =
                groupIds.Length;

            state.PrivilegedBindingCount =
                privilegedIds.Length;

            /*
             * STEP240OBR33CR3GR2R2_PRIVILEGED_DROP_DIAGNOSTICS
             *
             * The legacy PrivilegedBindingCount intentionally counts only
             * Bound privileged canonical IDs. That number cannot distinguish
             * collector under-emission from projection/reference failures.
             *
             * Capture the complete source-binding surface so live acceptance
             * can identify the exact failing boundary without exposing
             * credentials or raw Microsoft Graph response bodies.
             */
            var privilegedBindingDiagnostics =
                await db
                    .Set<ComplianceSourceBinding>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .PrivilegedAssignment)
                    .Select(
                        value =>
                            new
                            {
                                value.BindingState,
                                value.CanonicalObjectId,
                                value.MatchMethod
                            })
                    .ToArrayAsync(
                        cancellationToken);

            state.PrivilegedTotalBindingCount =
                privilegedBindingDiagnostics.Length;

            state.PrivilegedUnboundBindingCount =
                privilegedBindingDiagnostics.Count(
                    value =>
                        !value.CanonicalObjectId.HasValue ||
                        !string.Equals(
                            value.BindingState,
                            ComplianceOperationsSourceBindingStates
                                .Bound,
                            StringComparison.Ordinal));

            state.PrivilegedObservationCount =
                await db
                    .Set<ComplianceSourceObservation>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .PrivilegedAssignment,
                        cancellationToken);

            state.PrivilegedCurrentCanonicalCount =
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.IsCurrent,
                        cancellationToken);

            state.PrivilegedUnboundMatchMethods =
                string.Join(
                    ",",
                    privilegedBindingDiagnostics
                        .Where(
                            value =>
                                !value.CanonicalObjectId.HasValue ||
                                !string.Equals(
                                    value.BindingState,
                                    ComplianceOperationsSourceBindingStates
                                        .Bound,
                                    StringComparison.Ordinal))
                        .Select(
                            value =>
                                string.IsNullOrWhiteSpace(
                                    value.MatchMethod)
                                    ? "<none>"
                                    : value.MatchMethod!)
                        .Distinct(
                            StringComparer.Ordinal)
                        .OrderBy(
                            value =>
                                value,
                            StringComparer.Ordinal));

            /*
             * STEP240OBR33CR3GR3_LIVE_PRIVILEGED_READ_PROJECTION
             *
             * Validate the same read projection consumed by Asset Inventory.
             * The maintenance validator intentionally grants only the
             * canonical view permissions required to expose user/group
             * identity and review-aware privileged metadata.
             */
            var privilegedReadPermissions =
                new[]
                {
                    P.Workspace.View,
                    P.Users.View,
                    P.Groups.View,
                    P.PrivilegedAccess.View,
                    P.ChangeReviews.View
                };

            var privilegedRead =
                await new ComplianceOperationsPrivilegedAccessReadService()
                    .ListAsync(
                        db,
                        targetOrganizationId,
                        privilegedReadPermissions,
                        new ComplianceOperationsPrivilegedAccessListQuery(
                            Page:
                                1,
                            PageSize:
                                200,
                            Sort:
                                "role",
                            Direction:
                                "asc"),
                        cancellationToken);

            var canonicalDirectCount =
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.IsCurrent &&
                            value.AssignmentPath ==
                                ComplianceOperationsPrivilegedAssignmentPaths
                                    .Direct,
                        cancellationToken);

            var canonicalGroupBasedCount =
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.IsCurrent &&
                            value.AssignmentPath ==
                                ComplianceOperationsPrivilegedAssignmentPaths
                                    .GroupBased,
                        cancellationToken);

            state.PrivilegedReadTotalCount =
                privilegedRead.TotalCount;

            state.PrivilegedReadDistinctUserCount =
                privilegedRead.Summary
                    .DistinctPrivilegedUsers;

            state.PrivilegedReadDirectCount =
                privilegedRead.Summary
                    .DirectAssignments;

            state.PrivilegedReadGroupBasedCount =
                privilegedRead.Summary
                    .GroupBasedAssignments;

            state.PrivilegedReadProjectionValidated =
                privilegedRead.TotalCount ==
                    state.PrivilegedCurrentCanonicalCount &&
                privilegedRead.Summary.TotalAssignments ==
                    state.PrivilegedCurrentCanonicalCount &&
                privilegedRead.Summary.DirectAssignments ==
                    canonicalDirectCount &&
                privilegedRead.Summary.GroupBasedAssignments ==
                    canonicalGroupBasedCount &&
                privilegedRead.Items.All(
                    value =>
                        value.CanonicalUserAvailable &&
                        !string.IsNullOrWhiteSpace(
                            value.UserDisplayName) &&
                        !string.IsNullOrWhiteSpace(
                            value.RoleStableKey) &&
                        !string.IsNullOrWhiteSpace(
                            value.RoleDisplayName) &&
                        (
                            value.AssignmentPath !=
                                ComplianceOperationsPrivilegedAssignmentPaths
                                    .GroupBased ||
                            (
                                value.GroupDetailsVisible &&
                                value.ComplianceGroupId.HasValue &&
                                !string.IsNullOrWhiteSpace(
                                    value.GroupDisplayName)
                            )
                        ));

            Require(
                state.PrivilegedReadProjectionValidated,
                "compliance.entra.live.privileged_read_projection_invalid",
                "Live Privileged Access read projection does not match canonical Entra privileged inventory.");
            var canonicalUserCount =
                userIds.Length == 0
                    ? 0
                    : await db
                        .Set<ComplianceUser>()
                        .AsNoTracking()
                        .CountAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                userIds.Contains(
                                    value.Id),
                            cancellationToken);

            var canonicalGroupCount =
                groupIds.Length == 0
                    ? 0
                    : await db
                        .Set<ComplianceGroup>()
                        .AsNoTracking()
                        .CountAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                groupIds.Contains(
                                    value.Id),
                            cancellationToken);

            var canonicalPrivilegedCount =
                privilegedIds.Length == 0
                    ? 0
                    : await db
                        .Set<CompliancePrivilegedAssignment>()
                        .AsNoTracking()
                        .CountAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                privilegedIds.Contains(
                                    value.Id),
                            cancellationToken);

            state.CanonicalReferencesValidated =
                canonicalUserCount ==
                    userIds.Length &&
                canonicalGroupCount ==
                    groupIds.Length &&
                canonicalPrivilegedCount ==
                    privilegedIds.Length;

            Require(
                state.CanonicalReferencesValidated,
                "compliance.entra.live.canonical_reference_invalid",
                "One or more Entra source bindings reference missing canonical inventory rows.");

            state.UserInventoryObserved =
                state.UserBindingCount > 0;

            Require(
                state.UserInventoryObserved,
                "compliance.entra.live.user_inventory_empty",
                "Live Entra synchronization completed without producing canonical user inventory.");

            return state.ToResult(
                passed:
                    true,
                failureCode:
                    null,
                failureMessage:
                    null);
        }
        catch (
            ComplianceEntraSourceSyncLiveValidationException
                exception)
        {
            return state.ToResult(
                passed:
                    false,
                failureCode:
                    exception.Code,
                failureMessage:
                    exception.Message);
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
        {
            return state.ToResult(
                passed:
                    false,
                failureCode:
                    exception.Code,
                failureMessage:
                    exception.Message);
        }
        catch (Exception exception)
        {
            return state.ToResult(
                passed:
                    false,
                failureCode:
                    "compliance.entra.live.unexpected_failure",
                failureMessage:
                    exception.Message);
        }
    }

    private static async Task<
        ComplianceDataSourcesConfiguration>
        LoadDataSourcesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var persisted =
            await db
                .Set<ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            ComplianceOperationsSettingsSectionKeys
                                .DataSources,
                    cancellationToken);

        var json =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources);

        using var document =
            JsonDocument.Parse(
                json);

        var normalized =
            ComplianceOperationsSettingsSchema
                .Normalize(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    document.RootElement);

        return
            JsonSerializer.Deserialize<
                ComplianceDataSourcesConfiguration>(
                    normalized.ConfigurationJson,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    "compliance.entra.live.configuration_invalid",
                    "Compliance Operations Data Sources configuration could not be loaded.");
    }

    private static void Require(
        bool condition,
        string code,
        string message)
    {
        if (!condition)
        {
            throw new
                ComplianceEntraSourceSyncLiveValidationException(
                    code,
                    message);
        }
    }

    private sealed class ValidationAccumulator
    {
        public ValidationAccumulator(
            Guid organizationId)
        {
            OrganizationId =
                organizationId;
        }

        public Guid OrganizationId { get; }

        public bool EntraConfigured { get; set; }

        public Guid? ConnectionId { get; set; }

        public Guid? ConnectionVersionId { get; set; }

        public bool ConnectionIdentityComplete { get; set; }

        public int RunCount { get; set; }

        public bool RunScopesValidated { get; set; }

        public bool RunsPersisted { get; set; }

        public bool SourceHealthValidated { get; set; }

        public string? SourceAuthorityKey { get; set; }

        public int UserBindingCount { get; set; }

        public int GroupBindingCount { get; set; }

        public int PrivilegedBindingCount { get; set; }

        public int PrivilegedTotalBindingCount { get; set; }

        public int PrivilegedUnboundBindingCount { get; set; }

        public int PrivilegedObservationCount { get; set; }

        public int PrivilegedCurrentCanonicalCount { get; set; }

        public string PrivilegedUnboundMatchMethods { get; set; } =
            string.Empty;

        public int PrivilegedReadTotalCount { get; set; }

        public int PrivilegedReadDistinctUserCount { get; set; }

        public int PrivilegedReadDirectCount { get; set; }

        public int PrivilegedReadGroupBasedCount { get; set; }

        public bool PrivilegedReadProjectionValidated { get; set; }

        public bool CanonicalReferencesValidated { get; set; }

        public bool UserInventoryObserved { get; set; }

        public ComplianceEntraSourceSyncLiveValidationState
            ToResult(
                bool passed,
                string? failureCode,
                string? failureMessage) =>
            new(
                OrganizationId,
                EntraConfigured,
                ConnectionId,
                ConnectionVersionId,
                ConnectionIdentityComplete,
                RunCount,
                RunScopesValidated,
                RunsPersisted,
                SourceHealthValidated,
                SourceAuthorityKey,
                UserBindingCount,
                GroupBindingCount,
                PrivilegedBindingCount,
                PrivilegedTotalBindingCount,
                PrivilegedUnboundBindingCount,
                PrivilegedObservationCount,
                PrivilegedCurrentCanonicalCount,
                PrivilegedUnboundMatchMethods,
                PrivilegedReadTotalCount,
                PrivilegedReadDistinctUserCount,
                PrivilegedReadDirectCount,
                PrivilegedReadGroupBasedCount,
                PrivilegedReadProjectionValidated,
                CanonicalReferencesValidated,
                UserInventoryObserved,
                passed,
                failureCode,
                failureMessage);
    }

    private sealed class
        ComplianceEntraSourceSyncLiveValidationException
        : Exception
    {
        public
            ComplianceEntraSourceSyncLiveValidationException(
                string code,
                string message)
            : base(
                message)
        {
            Code =
                code;
        }

        public string Code { get; }
    }
}