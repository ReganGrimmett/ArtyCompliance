using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

/*
 * STEP240RCB_AZURE_CANONICAL_ACTIVATION
 *
 * Callback claims never activate Azure. Arty independently:
 *   1. resolves the original opaque credential authority;
 *   2. acquires an ARM application token;
 *   3. binds the token's app/SP identity to the submitted runtime SP;
 *   4. reads resources in every selected subscription;
 *   5. reads Azure RBAC and verifies one direct Reader assignment;
 *   6. publishes and resolves compliance.azure.arm;
 *   7. atomically binds the Azure Data Source.
 */
public sealed record
    ActivateComplianceAzureConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        Guid ExpectedConcurrencyToken,
        Guid RequestedByUserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed class
    ComplianceAzureConnectionActivationTenantService
{
    private const int MaximumRoleAssignmentPages =
        5000;

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private readonly
        IComplianceAzureAccessTokenProvider
        _tokenProvider;

    private readonly
        ComplianceAzureResourceManagerClient
        _arm;

    public ComplianceAzureConnectionActivationTenantService(
        IComplianceAzureAccessTokenProvider tokenProvider,
        ComplianceAzureResourceManagerClient arm)
    {
        _tokenProvider =
            tokenProvider ??
            throw new ArgumentNullException(
                nameof(tokenProvider));

        _arm =
            arm ??
            throw new ArgumentNullException(
                nameof(arm));
    }

    public async Task<
        ComplianceAzureConnectionEnrollmentState>
        ActivateAsync(
            TenantDbContext db,
            ActivateComplianceAzureConnectionEnrollmentCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        ValidateCommand(
            command);

        var enrollment =
            await db
                .Set<
                    ComplianceAzureConnectionEnrollment>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.EnrollmentId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken);

        if (enrollment is null)
        {
            throw Failure(
                StatusCodes.Status404NotFound,
                "compliance.azure.enrollment.not_found",
                "Microsoft Azure onboarding enrollment was not found.");
        }

        EnsureConcurrency(
            enrollment,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                enrollment.Status,
                ComplianceAzureConnectionEnrollmentStatuses
                    .Activated,
                StringComparison.Ordinal))
        {
            if (
                enrollment.AzureConnectionId.HasValue &&
                enrollment.AzureConnectionVersionId.HasValue)
            {
                return State(
                    enrollment);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.activation_incomplete",
                "The Azure enrollment is Activated without canonical connection identity.");
        }

        if (
            !string.Equals(
                enrollment.Status,
                ComplianceAzureConnectionEnrollmentStatuses
                    .Submitted,
                StringComparison.Ordinal) &&
            !string.Equals(
                enrollment.Status,
                ComplianceAzureConnectionEnrollmentStatuses
                    .Validated,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.activation_state_invalid",
                "Azure activation requires a Submitted or Validated enrollment.");
        }

        if (!enrollment.IsCurrent)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.not_current",
                "Azure activation requires the current enrollment.");
        }

        if (
            enrollment.ExpiresAtUtc <=
                DateTime.UtcNow)
        {
            enrollment.Status =
                ComplianceAzureConnectionEnrollmentStatuses
                    .Expired;

            enrollment.IsCurrent =
                false;

            enrollment.UpdatedAtUtc =
                DateTime.UtcNow;

            enrollment.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                db,
                cancellationToken);

            throw Failure(
                StatusCodes.Status410Gone,
                "compliance.azure.enrollment.expired",
                "The Azure onboarding enrollment expired before activation.");
        }

        var actions =
            ResolveRequiredActions(
                enrollment);

        var subscriptions =
            ResolveSubscriptions(
                enrollment);

        ValidateSubmission(
            enrollment,
            actions,
            subscriptions);

        ComplianceMicrosoftResolvedConnection
            sourceConnection;

        ComplianceAzureCloudProfile
            azureCloud;

        try
        {
            sourceConnection =
                await new
                    ComplianceMicrosoftConnectionTenantService()
                    .ResolveAsync(
                        db,
                        command.TargetOrganizationId,
                        enrollment.SourceConnectionId,
                        enrollment.SourceConnectionVersionId,
                        cancellationToken);

            ValidateSourceConnection(
                enrollment,
                sourceConnection);

            azureCloud =
                ComplianceAzureRuntimeRules
                    .ResolveCloud(
                        enrollment.CloudEnvironment);

            var approvedHosts =
                new[]
                {
                    azureCloud.ApiRoot.Host,
                    azureCloud.TokenResourceRoot.Host,
                    azureCloud.AuthorityRoot.Host
                }
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var probe =
                new ComplianceAzureResolvedConnection(
                    sourceConnection.ConnectionId,
                    sourceConnection.ConnectionVersionId,
                    command.TargetOrganizationId,
                    sourceConnection.VersionNumber,
                    azureCloud.CloudEnvironment,
                    ArtimationAuthenticationModes
                        .ApplicationOAuth,
                    sourceConnection.ConnectionFingerprint,
                    azureCloud.ApiRoot,
                    azureCloud.TokenResourceRoot,
                    azureCloud.AuthorityRoot,
                    enrollment.DirectoryTenantId,
                    enrollment.ClientId,
                    sourceConnection.CredentialReference,
                    approvedHosts,
                    actions,
                    subscriptions);

            var execution =
                new ComplianceMicrosoftExecutionContext(
                    command.TargetOrganizationId,
                    command.RequestedByUserId,
                    command.ActorOrganizationId,
                    command.AccessPath,
                    command.Designation,
                    command.AccessGrantId);

            /*
             * Acquire the app token explicitly so its oid/appid identity
             * is independently compared with the service principal
             * observed by the administrator package.
             */
            var token =
                await _tokenProvider.GetAccessTokenAsync(
                    new ComplianceAzureTokenRequest(
                        probe,
                        actions,
                        execution),
                    cancellationToken);

            var tokenPrincipalId =
                ResolveTokenPrincipal(
                    token,
                    enrollment.ClientId);

            if (
                !enrollment.ObservedServicePrincipalId.HasValue ||
                tokenPrincipalId !=
                    enrollment.ObservedServicePrincipalId.Value)
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.azure.enrollment.runtime_principal_mismatch",
                    "The ARM application token service principal does not match the runtime principal submitted by the Azure administrator package.");
            }

            foreach (
                var subscriptionId in
                    subscriptions)
            {
                var resourceUri =
                    new Uri(
                        azureCloud.ApiRoot.AbsoluteUri
                            .TrimEnd('/') +
                        $"/subscriptions/{subscriptionId:D}/resources" +
                        $"?api-version={ComplianceAzureRuntimeRules.ResourcesApiVersion}&$top=1",
                        UriKind.Absolute);

                _ =
                    await _arm.GetPageAsync(
                        probe,
                        new[]
                        {
                            ComplianceAzureRuntimeRules
                                .ResourceReadAction
                        },
                        execution,
                        resourceUri,
                        cancellationToken);

                await VerifyDirectReaderAsync(
                    probe,
                    execution,
                    subscriptionId,
                    tokenPrincipalId,
                    cancellationToken);
            }

            azureCloud =
                ComplianceAzureRuntimeRules
                    .ResolveCloud(
                        enrollment.CloudEnvironment);
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
        {
            AddAudit(
                db,
                enrollment,
                "artimation.connection.enrollment.validation_failed",
                command,
                new
                {
                    enrollment.Id,
                    exception.Code
                });

            await SaveAsync(
                db,
                cancellationToken);

            throw Failure(
                exception.StatusCode,
                "compliance.azure.enrollment.validation_failed",
                $"Arty could not independently validate Azure Resource Manager access. {exception.Message}");
        }

        if (
            string.Equals(
                enrollment.Status,
                ComplianceAzureConnectionEnrollmentStatuses
                    .Submitted,
                StringComparison.Ordinal))
        {
            enrollment.Status =
                ComplianceAzureConnectionEnrollmentStatuses
                    .Validated;

            enrollment.ValidatedAtUtc =
                DateTime.UtcNow;

            enrollment.UpdatedAtUtc =
                DateTime.UtcNow;

            enrollment.ConcurrencyToken =
                Guid.NewGuid();

            AddAudit(
                db,
                enrollment,
                "artimation.connection.enrollment.validated",
                command,
                new
                {
                    enrollment.Id,
                    enrollment.DirectoryTenantId,
                    enrollment.ClientId,
                    enrollment.ObservedServicePrincipalId,
                    SelectedSubscriptionIds =
                        subscriptions,
                    RequiredActions =
                        actions
                });

            await SaveAsync(
                db,
                cancellationToken);
        }

        return await ActivateValidatedAsync(
            db,
            enrollment,
            sourceConnection,
            azureCloud,
            actions,
            subscriptions,
            command,
            cancellationToken);
    }

    private async Task VerifyDirectReaderAsync(
        ComplianceAzureResolvedConnection connection,
        ComplianceMicrosoftExecutionContext execution,
        Guid subscriptionId,
        Guid servicePrincipalId,
        CancellationToken cancellationToken)
    {
        var scope =
            $"/subscriptions/{subscriptionId:D}";

        Uri? next =
            new(
                connection.ApiRoot.AbsoluteUri
                    .TrimEnd('/') +
                scope +
                "/providers/Microsoft.Authorization/roleAssignments" +
                $"?api-version={ComplianceAzureRuntimeRules.RoleAssignmentsApiVersion}&$filter=atScope()",
                UriKind.Absolute);

        var matches =
            0;

        var pages =
            0;

        while (next is not null)
        {
            pages++;

            if (
                pages >
                    MaximumRoleAssignmentPages)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.enrollment.role_assignment_page_limit",
                    "Azure role-assignment validation exceeded the governed page limit.");
            }

            var page =
                await _arm.GetPageAsync(
                    connection,
                    new[]
                    {
                        ComplianceAzureRuntimeRules
                            .RoleAssignmentsReadAction
                    },
                    execution,
                    next,
                    cancellationToken);

            foreach (
                var item in
                    page.Items)
            {
                if (
                    !item.TryGetProperty(
                        "properties",
                        out var properties) ||
                    properties.ValueKind !=
                        JsonValueKind.Object)
                {
                    continue;
                }

                if (
                    !TryReadGuid(
                        properties,
                        "principalId",
                        out var principalId) ||
                    principalId !=
                        servicePrincipalId)
                {
                    continue;
                }

                if (
                    !properties.TryGetProperty(
                        "roleDefinitionId",
                        out var roleDefinition) ||
                    roleDefinition.ValueKind !=
                        JsonValueKind.String ||
                    !TryReadLastGuid(
                        roleDefinition.GetString(),
                        out var roleDefinitionId) ||
                    roleDefinitionId !=
                        Guid.Parse(
                            ComplianceAzureConnectionEnrollmentRules
                                .ReaderRoleDefinitionId))
                {
                    continue;
                }

                if (
                    !properties.TryGetProperty(
                        "scope",
                        out var assignedScope) ||
                    assignedScope.ValueKind !=
                        JsonValueKind.String ||
                    !string.Equals(
                        assignedScope.GetString(),
                        scope,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                matches++;
            }

            next =
                page.NextLink;
        }

        if (matches != 1)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.reader_assignment_invalid",
                $"Exactly one direct Reader role assignment is required for the Arty runtime service principal at '{scope}'. Found {matches}.");
        }
    }

    private static Guid ResolveTokenPrincipal(
        string accessToken,
        Guid expectedClientId)
    {
        var parts =
            accessToken.Split(
                '.');

        if (parts.Length != 3)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.azure.enrollment.token_invalid",
                "Azure Resource Manager returned an invalid application token.");
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    DecodeBase64Url(
                        parts[1]));

            var root =
                document.RootElement;

            Guid tokenClientId =
                Guid.Empty;

            var hasClient =
                TryReadGuid(
                    root,
                    "appid",
                    out tokenClientId) ||
                TryReadGuid(
                    root,
                    "azp",
                    out tokenClientId);

            if (
                !hasClient ||
                tokenClientId !=
                    expectedClientId)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.enrollment.token_client_mismatch",
                    "The Azure Resource Manager token client does not match the governed ApplicationOAuth client.");
            }

            if (
                !TryReadGuid(
                    root,
                    "oid",
                    out var objectId))
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.enrollment.token_principal_missing",
                    "The Azure Resource Manager application token is missing its service-principal object identity.");
            }

            return objectId;
        }
        catch (
            ComplianceAzureConnectionEnrollmentException)
        {
            throw;
        }
        catch (
            Exception exception)
            when (
                exception is
                    JsonException ||
                exception is
                    FormatException ||
                exception is
                    ArgumentException)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.azure.enrollment.token_invalid",
                "The Azure Resource Manager token payload is invalid.");
        }
    }

    private static byte[] DecodeBase64Url(
        string value)
    {
        var normalized =
            value
                .Replace(
                    '-',
                    '+')
                .Replace(
                    '_',
                    '/');

        normalized +=
            (normalized.Length % 4) switch
            {
                0 => string.Empty,
                2 => "==",
                3 => "=",
                _ =>
                    throw new FormatException(
                        "Invalid base64url payload.")
            };

        return Convert.FromBase64String(
            normalized);
    }

    private static bool TryReadGuid(
        JsonElement element,
        string property,
        out Guid value)
    {
        value =
            Guid.Empty;

        return
            element.ValueKind ==
                JsonValueKind.Object &&
            element.TryGetProperty(
                property,
                out var item) &&
            item.ValueKind ==
                JsonValueKind.String &&
            Guid.TryParse(
                item.GetString(),
                out value) &&
            value !=
                Guid.Empty;
    }

    private static bool TryReadLastGuid(
        string? value,
        out Guid result)
    {
        result =
            Guid.Empty;

        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return false;
        }

        var segments =
            value
                .Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

        return
            segments.Length > 0 &&
            Guid.TryParse(
                segments[^1],
                out result) &&
            result !=
                Guid.Empty;
    }

    private static async Task<
        ComplianceAzureConnectionEnrollmentState>
        ActivateValidatedAsync(
            TenantDbContext db,
            ComplianceAzureConnectionEnrollment enrollment,
            ComplianceMicrosoftResolvedConnection sourceConnection,
            ComplianceAzureCloudProfile azureCloud,
            IReadOnlyList<string> actions,
            IReadOnlyList<Guid> subscriptions,
            ActivateComplianceAzureConnectionEnrollmentCommand command,
            CancellationToken cancellationToken)
    {
        var settingsService =
            new ComplianceOperationsSettingsTenantService(
                db);

        var currentDataSources =
            await settingsService.GetSectionAsync(
                command.TargetOrganizationId,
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
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.data_sources_invalid",
                "Compliance Operations Data Sources configuration could not be loaded.");

        var azureRules =
            configuration.Sources
                .Where(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Azure,
                            StringComparison.Ordinal))
                .ToArray();

        if (azureRules.Length != 1)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.azure_rule_invalid",
                "Compliance Operations must contain exactly one canonical Azure Data Source rule.");
        }

        var azureRule =
            azureRules[0];

        if (
            azureRule.ConnectionId.HasValue ||
            azureRule.ConnectionVersionId.HasValue)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.source_already_bound",
                "Microsoft Azure already has a canonical Data Source connection binding.");
        }

        if (
            await db.ArtimationConnections
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.Key ==
                            ComplianceAzureConnectionEnrollmentRules
                                .ConnectionKey,
                    cancellationToken))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.connection_exists",
                "The target Organization already contains the reserved Azure Artimation Connection.");
        }

        var expectedSettingsToken =
            currentDataSources.IsDefault
                ? null
                : currentDataSources.ConcurrencyToken;

        if (
            !currentDataSources.IsDefault &&
            !expectedSettingsToken.HasValue)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.settings_concurrency_missing",
                "Persisted Data Sources settings are missing their concurrency token.");
        }

        var artimationActor =
            new ArtimationActorContext(
                command.RequestedByUserId,
                command.ActorOrganizationId,
                command.TargetOrganizationId,
                command.AccessPath,
                command.Designation,
                command.AccessGrantId);

        var settingsActor =
            new ComplianceOperationsSettingsActor(
                command.RequestedByUserId,
                command.ActorOrganizationId,
                command.AccessPath,
                command.Designation,
                command.AccessGrantId);

        IDbContextTransaction? transaction =
            null;

        if (db.Database.IsRelational())
        {
            transaction =
                await db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var connectionService =
                new ArtimationConnectionTenantService(
                    db);

            var connection =
                await connectionService.CreateAsync(
                    new CreateArtimationConnectionCommand(
                        command.TargetOrganizationId,
                        ComplianceAzureConnectionEnrollmentRules
                            .ConnectionKey,
                        ComplianceAzureRuntimeRules
                            .ServiceType,
                        artimationActor),
                    cancellationToken);

            var metadataJson =
                JsonSerializer.Serialize(
                    new
                    {
                        directoryTenantId =
                            enrollment.DirectoryTenantId,

                        clientId =
                            enrollment.ClientId,

                        subscriptionIds =
                            subscriptions
                                .Select(
                                    value =>
                                        value.ToString("D"))
                                .ToArray()
                    },
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions);

            var hosts =
                new[]
                {
                    azureCloud.ApiRoot.Host,
                    azureCloud.TokenResourceRoot.Host,
                    azureCloud.AuthorityRoot.Host
                }
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var published =
                await connectionService
                    .PublishVersionAsync(
                        new
                            PublishArtimationConnectionVersionCommand(
                                connection.Id,
                                connection.ConcurrencyToken,
                                new
                                    ArtimationConnectionVersionDraft(
                                        azureCloud.CloudEnvironment,
                                        ArtimationAuthenticationModes
                                            .ApplicationOAuth,
                                        sourceConnection
                                            .CredentialReference,
                                        hosts,
                                        actions,
                                        Array.Empty<string>(),
                                        Array.Empty<string>(),
                                        metadataJson),
                                artimationActor),
                        cancellationToken);

            var resolved =
                await new
                    ComplianceAzureConnectionTenantService()
                    .ResolveAsync(
                        db,
                        command.TargetOrganizationId,
                        connection.Id,
                        published.ConnectionVersionId,
                        cancellationToken);

            if (
                resolved.TargetOrganizationId !=
                    command.TargetOrganizationId ||
                resolved.DirectoryTenantId !=
                    enrollment.DirectoryTenantId ||
                resolved.ClientId !=
                    enrollment.ClientId ||
                !string.Equals(
                    resolved.CredentialReference,
                    sourceConnection.CredentialReference,
                    StringComparison.Ordinal) ||
                actions.Any(
                    action =>
                        !resolved.ApprovedScopes.Contains(
                            action,
                            StringComparer.OrdinalIgnoreCase)) ||
                !resolved.SubscriptionIds
                    .OrderBy(
                        value =>
                            value)
                    .SequenceEqual(
                        subscriptions
                            .OrderBy(
                                value =>
                                    value)))
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.azure.enrollment.connection_resolution_invalid",
                    "The published Azure connection did not resolve to the independently validated tenant, client, credential authority, actions, and subscriptions.");
            }

            azureRule.ConnectionId =
                connection.Id;

            azureRule.ConnectionVersionId =
                published.ConnectionVersionId;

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
                    command.TargetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    "Data Sources",
                    normalized.ConfigurationJson,
                    expectedSettingsToken,
                    settingsActor,
                    cancellationToken);

            var persisted =
                await settingsService.GetSectionAsync(
                    command.TargetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    "Data Sources",
                    cancellationToken);

            var persistedConfiguration =
                persisted.Configuration
                    .Deserialize<
                        ComplianceDataSourcesConfiguration>(
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions)
                ??
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.azure.enrollment.source_binding_invalid",
                    "Persisted Azure Data Source configuration could not be resolved.");

            var persistedAzure =
                persistedConfiguration.Sources
                    .SingleOrDefault(
                        value =>
                            string.Equals(
                                value.SourceKey,
                                ComplianceOperationsSourceKeys
                                    .Azure,
                                StringComparison.Ordinal));

            if (
                persistedAzure is null ||
                persistedAzure.ConnectionId !=
                    connection.Id ||
                persistedAzure.ConnectionVersionId !=
                    published.ConnectionVersionId ||
                saved.IsDefault ||
                !saved.ConcurrencyToken.HasValue)
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.azure.enrollment.source_binding_invalid",
                    "The validated Azure connection was not persisted as the canonical Azure Data Source binding.");
            }

            enrollment.AzureConnectionId =
                connection.Id;

            enrollment.AzureConnectionVersionId =
                published.ConnectionVersionId;

            enrollment.Status =
                ComplianceAzureConnectionEnrollmentStatuses
                    .Activated;

            enrollment.IsCurrent =
                false;

            enrollment.ActivatedAtUtc =
                DateTime.UtcNow;

            enrollment.UpdatedAtUtc =
                DateTime.UtcNow;

            enrollment.ConcurrencyToken =
                Guid.NewGuid();

            AddAudit(
                db,
                enrollment,
                "artimation.connection.enrollment.activated",
                command,
                new
                {
                    enrollment.Id,
                    AzureConnectionId =
                        connection.Id,
                    AzureConnectionVersionId =
                        published.ConnectionVersionId,
                    published.VersionNumber,
                    published.Fingerprint,
                    SelectedSubscriptionIds =
                        subscriptions,
                    DataSourcesSettingsVersion =
                        saved.Version
                });

            await SaveAsync(
                db,
                cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return State(
                enrollment);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private static void ValidateSubmission(
        ComplianceAzureConnectionEnrollment enrollment,
        IReadOnlyCollection<string> actions,
        IReadOnlyCollection<Guid> subscriptions)
    {
        if (
            !enrollment.SubmittedAtUtc.HasValue ||
            !enrollment.ConsumedAtUtc.HasValue ||
            enrollment.ObservedDirectoryTenantId !=
                enrollment.DirectoryTenantId ||
            enrollment.ObservedClientId !=
                enrollment.ClientId ||
            enrollment.ObservedEnterpriseApplicationId !=
                enrollment.EnterpriseApplicationId ||
            !enrollment.ObservedServicePrincipalId.HasValue ||
            enrollment.ObservedServicePrincipalId ==
                Guid.Empty ||
            enrollment.ObservedReaderRoleDefinitionId !=
                Guid.Parse(
                    ComplianceAzureConnectionEnrollmentRules
                        .ReaderRoleDefinitionId) ||
            subscriptions.Count == 0 ||
            string.IsNullOrWhiteSpace(
                enrollment.CompletionFingerprint))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.submission_incomplete",
                "The Azure callback does not contain complete organization-bound runtime authorization observations.");
        }

        string[] observed;

        try
        {
            observed =
                JsonSerializer.Deserialize<string[]>(
                    enrollment.ObservedActionsJson ??
                        "[]",
                    JsonOptions)
                ??
                Array.Empty<string>();
        }
        catch (JsonException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.observed_actions_invalid",
                "The Azure callback action state is invalid.");
        }

        if (
            actions.Any(
                value =>
                    !observed.Contains(
                        value,
                        StringComparer.OrdinalIgnoreCase)))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.actions_not_submitted",
                "The Azure callback did not report all governed runtime actions.");
        }
    }

    private static IReadOnlyList<string>
        ResolveRequiredActions(
            ComplianceAzureConnectionEnrollment enrollment)
    {
        string[] values;

        try
        {
            values =
                JsonSerializer.Deserialize<string[]>(
                    enrollment.RequiredActionsJson,
                    JsonOptions)
                ??
                Array.Empty<string>();
        }
        catch (JsonException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.actions_invalid",
                "Persisted Azure action authority is invalid.");
        }

        var normalized =
            values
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

        var expected =
            ComplianceAzureConnectionEnrollmentRules
                .RequiredActions
                .OrderBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (
            normalized.Length !=
                expected.Length ||
            !expected.All(
                value =>
                    normalized.Contains(
                        value,
                        StringComparer.OrdinalIgnoreCase)))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.actions_invalid",
                "Persisted Azure actions differ from the canonical read-only action authority.");
        }

        return normalized;
    }

    private static IReadOnlyList<Guid>
        ResolveSubscriptions(
            ComplianceAzureConnectionEnrollment enrollment)
    {
        Guid[] values;

        try
        {
            values =
                JsonSerializer.Deserialize<Guid[]>(
                    enrollment.SelectedSubscriptionIdsJson,
                    JsonOptions)
                ??
                Array.Empty<Guid>();
        }
        catch (JsonException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.subscriptions_invalid",
                "Persisted Azure subscription selection is invalid.");
        }

        var normalized =
            values
                .Where(
                    value =>
                        value !=
                            Guid.Empty)
                .Distinct()
                .OrderBy(
                    value =>
                        value)
                .ToArray();

        if (
            normalized.Length == 0 ||
            normalized.Length >
                ComplianceAzureConnectionEnrollmentRules
                    .MaximumSubscriptions)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.subscriptions_invalid",
                "Azure onboarding must retain at least one governed subscription within the supported limit.");
        }

        return normalized;
    }

    private static void ValidateSourceConnection(
        ComplianceAzureConnectionEnrollment enrollment,
        ComplianceMicrosoftResolvedConnection source)
    {
        if (
            source.TargetOrganizationId !=
                enrollment.TargetOrganizationId ||
            source.ConnectionId !=
                enrollment.SourceConnectionId ||
            source.ConnectionVersionId !=
                enrollment.SourceConnectionVersionId ||
            source.DirectoryTenantId !=
                enrollment.DirectoryTenantId ||
            source.ClientId !=
                enrollment.ClientId ||
            !string.Equals(
                source.CloudEnvironment,
                enrollment.CloudEnvironment,
                StringComparison.Ordinal) ||
            !string.Equals(
                source.AuthenticationMode,
                ArtimationAuthenticationModes
                    .ApplicationOAuth,
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(
                source.CredentialReference) ||
            !source.CredentialReference.StartsWith(
                "secretref:",
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.credential_authority_changed",
                "The Microsoft Enterprise Application credential authority changed after Azure onboarding was issued.");
        }
    }

    private static void ValidateCommand(
        ActivateComplianceAzureConnectionEnrollmentCommand command)
    {
        if (
            command.TargetOrganizationId ==
                Guid.Empty ||
            command.EnrollmentId ==
                Guid.Empty ||
            command.RequestedByUserId ==
                Guid.Empty ||
            command.ActorOrganizationId ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                command.AccessPath))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.enrollment.activation_request_invalid",
                "Azure activation requires valid target, enrollment, user, actor, and access-path context.");
        }
    }

    private static void EnsureConcurrency(
        ComplianceAzureConnectionEnrollment enrollment,
        Guid expected)
    {
        if (
            expected ==
                Guid.Empty ||
            expected !=
                enrollment.ConcurrencyToken)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.concurrency",
                "The Microsoft Azure onboarding enrollment changed before activation was applied.");
        }
    }

    private static void AddAudit(
        TenantDbContext db,
        ComplianceAzureConnectionEnrollment enrollment,
        string eventType,
        ActivateComplianceAzureConnectionEnrollmentCommand command,
        object metadata)
    {
        db.Set<ArtimationAuditEvent>()
            .Add(
                new ArtimationAuditEvent
                {
                    EventType =
                        eventType,

                    ConnectionId =
                        enrollment.AzureConnectionId,

                    ConnectionVersionId =
                        enrollment.AzureConnectionVersionId,

                    UserId =
                        command.RequestedByUserId,

                    ActorOrganizationId =
                        command.ActorOrganizationId,

                    TargetOrganizationId =
                        enrollment.TargetOrganizationId,

                    AccessPath =
                        command.AccessPath.Trim(),

                    Designation =
                        string.IsNullOrWhiteSpace(
                            command.Designation)
                            ? null
                            : command.Designation.Trim(),

                    AccessGrantId =
                        command.AccessGrantId,

                    MetadataJson =
                        JsonSerializer.Serialize(
                            metadata,
                            JsonOptions),

                    OccurredAtUtc =
                        DateTime.UtcNow
                });
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.concurrency",
                "Microsoft Azure onboarding state changed concurrently.");
        }
        catch (DbUpdateException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.persistence_conflict",
                "Microsoft Azure onboarding state conflicts with existing governed state.");
        }
    }

    private static
        ComplianceAzureConnectionEnrollmentState
        State(
            ComplianceAzureConnectionEnrollment enrollment)
    {
        var actions =
            JsonSerializer.Deserialize<string[]>(
                enrollment.RequiredActionsJson,
                JsonOptions) ??
            Array.Empty<string>();

        var subscriptions =
            JsonSerializer.Deserialize<Guid[]>(
                enrollment.SelectedSubscriptionIdsJson,
                JsonOptions) ??
            Array.Empty<Guid>();

        return new(
            enrollment.Id,
            enrollment.TargetOrganizationId,
            enrollment.ArtyInstanceId,
            enrollment.ConnectorType,
            enrollment.Status,
            enrollment.IsCurrent,
            enrollment.IdentityProviderId,
            enrollment.EnterpriseApplicationId,
            enrollment.DirectoryTenantId,
            enrollment.ClientId,
            enrollment.ServicePrincipalId,
            enrollment.SourceConnectionId,
            enrollment.SourceConnectionVersionId,
            enrollment.CloudEnvironment,
            actions,
            subscriptions,
            enrollment.PackageFingerprint,
            enrollment.IssuedAtUtc,
            enrollment.ExpiresAtUtc,
            enrollment.SubmittedAtUtc,
            enrollment.ConsumedAtUtc,
            enrollment.RevokedAtUtc,
            enrollment.FailedCompletionAttempts,
            enrollment.ObservedServicePrincipalId,
            enrollment.ObservedReaderRoleDefinitionId,
            enrollment.AzureConnectionId,
            enrollment.AzureConnectionVersionId,
            enrollment.ConcurrencyToken);
    }

    private static
        ComplianceAzureConnectionEnrollmentException
        Failure(
            int statusCode,
            string code,
            string message) =>
        new(
            statusCode,
            code,
            message);
}