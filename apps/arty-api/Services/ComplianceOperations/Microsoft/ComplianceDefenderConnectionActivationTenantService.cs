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

public sealed record
    ActivateComplianceDefenderConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        Guid ExpectedConcurrencyToken,
        Guid RequestedByUserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed class
    ComplianceDefenderConnectionActivationTenantService
{
    private const string DefenderConnectionKey =
        "compliance.defender.endpoint";

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyList<string>
        DefenderPermissions =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceDefenderRuntimeRules
                        .ApplicationPermissionMachineRead
                });

    private readonly ComplianceDefenderApiClient _api;

    public ComplianceDefenderConnectionActivationTenantService(
        ComplianceDefenderApiClient api)
    {
        _api =
            api ??
            throw new ArgumentNullException(
                nameof(api));
    }

    public async Task<
        ComplianceDefenderConnectionEnrollmentState>
        ActivateAsync(
            TenantDbContext db,
            ActivateComplianceDefenderConnectionEnrollmentCommand
                command,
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
                    ComplianceDefenderConnectionEnrollment>()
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
                "compliance.defender.enrollment.not_found",
                "Microsoft Defender onboarding enrollment was not found.");
        }

        EnsureConcurrency(
            enrollment,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                enrollment.Status,
                ComplianceDefenderConnectionEnrollmentStatuses
                    .Activated,
                StringComparison.Ordinal))
        {
            if (
                enrollment.DefenderConnectionId.HasValue &&
                enrollment.DefenderConnectionVersionId
                    .HasValue)
            {
                return State(
                    enrollment);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.activation_incomplete",
                "The Defender enrollment is marked Activated but does not retain its canonical connection identity.");
        }

        if (
            !string.Equals(
                enrollment.Status,
                ComplianceDefenderConnectionEnrollmentStatuses
                    .Submitted,
                StringComparison.Ordinal) &&
            !string.Equals(
                enrollment.Status,
                ComplianceDefenderConnectionEnrollmentStatuses
                    .Validated,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.activation_state_invalid",
                "Microsoft Defender activation requires a Submitted or Validated enrollment.");
        }

        if (!enrollment.IsCurrent)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.not_current",
                "Microsoft Defender activation requires the current enrollment.");
        }

        ValidateSubmittedIdentity(
            enrollment);

        var requiredPermissions =
            ResolveRequiredPermissions(
                enrollment);

        ComplianceMicrosoftResolvedConnection
            sourceConnection;

        ComplianceDefenderCloudProfile
            defenderCloud;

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

            defenderCloud =
                ComplianceDefenderRuntimeRules
                    .ResolveCloud(
                        enrollment.CloudEnvironment);

            ValidateSourceConnection(
                enrollment,
                sourceConnection);

            var approvedHosts =
                new[]
                {
                    defenderCloud.ApiRoot.Host,
                    defenderCloud.TokenResourceRoot.Host,
                    defenderCloud.AuthorityRoot.Host
                }
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            /*
             * The probe is intentionally ephemeral.
             *
             * It reuses only the opaque credential reference from
             * the existing organization-specific Microsoft
             * Enterprise Application connection. No secret value
             * is copied into Defender enrollment persistence.
             *
             * The source connection/version identity is retained on
             * the probe so credential-use auditing points back to the
             * canonical credential authority that actually supplied
             * the application credential.
             */
            var probeConnection =
                new ComplianceDefenderResolvedConnection(
                    sourceConnection.ConnectionId,
                    sourceConnection.ConnectionVersionId,
                    command.TargetOrganizationId,
                    sourceConnection.VersionNumber,
                    defenderCloud.CloudEnvironment,
                    ArtimationAuthenticationModes
                        .ApplicationOAuth,
                    sourceConnection.ConnectionFingerprint,
                    defenderCloud.ApiRoot,
                    defenderCloud.TokenResourceRoot,
                    defenderCloud.AuthorityRoot,
                    enrollment.DirectoryTenantId,
                    enrollment.ClientId,
                    sourceConnection.CredentialReference,
                    approvedHosts,
                    requiredPermissions);

            var execution =
                new ComplianceMicrosoftExecutionContext(
                    command.TargetOrganizationId,
                    command.RequestedByUserId,
                    command.ActorOrganizationId,
                    command.AccessPath,
                    command.Designation,
                    command.AccessGrantId);

            /*
             * A successful token acquisition alone is insufficient.
             * Arty also proves that the token can execute an actual
             * least-data Defender request through the guarded API
             * client before creating any Defender connection.
             */
            var probeUri =
                new Uri(
                    defenderCloud.ApiRoot.AbsoluteUri
                        .TrimEnd('/') +
                    "/api/machines?$top=1",
                    UriKind.Absolute);

            _ =
                await _api.GetPageAsync(
                    probeConnection,
                    requiredPermissions,
                    execution,
                    probeUri,
                    cancellationToken);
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
                    enrollment.SourceConnectionId,
                    enrollment.SourceConnectionVersionId,
                    RuntimeCode =
                        exception.Code
                });

            await SaveAsync(
                db,
                cancellationToken);

            throw Failure(
                exception.StatusCode,
                "compliance.defender.enrollment.validation_failed",
                $"Arty could not independently validate Microsoft Defender application access. {exception.Message}");
        }

        if (
            string.Equals(
                enrollment.Status,
                ComplianceDefenderConnectionEnrollmentStatuses
                    .Submitted,
                StringComparison.Ordinal))
        {
            enrollment.Status =
                ComplianceDefenderConnectionEnrollmentStatuses
                    .Validated;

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
                    enrollment.SourceConnectionId,
                    enrollment.SourceConnectionVersionId,
                    RequiredPermissions =
                        requiredPermissions
                });

            /*
             * Persist Validated independently of local activation.
             * If the later canonical connection/settings transaction
             * conflicts, the independently verified state is retained
             * and can be retried without accepting administrator
             * callback claims as proof.
             */
            await SaveAsync(
                db,
                cancellationToken);
        }

        return await ActivateValidatedAsync(
            db,
            enrollment,
            sourceConnection,
            defenderCloud,
            requiredPermissions,
            command,
            cancellationToken);
    }

    private static async Task<
        ComplianceDefenderConnectionEnrollmentState>
        ActivateValidatedAsync(
            TenantDbContext db,
            ComplianceDefenderConnectionEnrollment
                enrollment,
            ComplianceMicrosoftResolvedConnection
                sourceConnection,
            ComplianceDefenderCloudProfile defenderCloud,
            IReadOnlyList<string> requiredPermissions,
            ActivateComplianceDefenderConnectionEnrollmentCommand
                command,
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
                "compliance.defender.enrollment.data_sources_invalid",
                "Compliance Operations Data Sources configuration could not be loaded.");

        var defenderRules =
            configuration.Sources
                .Where(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Defender,
                            StringComparison.Ordinal))
                .ToArray();

        if (defenderRules.Length != 1)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.defender_rule_invalid",
                "Compliance Operations must contain exactly one canonical Defender data-source rule.");
        }

        var defenderRule =
            defenderRules[0];

        if (
            defenderRule.ConnectionId.HasValue ||
            defenderRule.ConnectionVersionId.HasValue)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.source_already_bound",
                "Microsoft Defender already has a canonical Compliance Operations connection binding.");
        }

        var existingDefenderConnection =
            await db.ArtimationConnections
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        (
                            value.ServiceType ==
                                ComplianceDefenderRuntimeRules
                                    .ServiceType ||
                            value.Key ==
                                DefenderConnectionKey
                        ),
                    cancellationToken);

        if (existingDefenderConnection)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.connection_exists",
                "The target Organization already contains a Microsoft Defender Artimation Connection or the reserved Compliance Defender connection key.");
        }

        var expectedSettingsConcurrencyToken =
            currentDataSources.IsDefault
                ? null
                : currentDataSources.ConcurrencyToken;

        if (
            !currentDataSources.IsDefault &&
            !expectedSettingsConcurrencyToken.HasValue)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.settings_concurrency_missing",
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
                        DefenderConnectionKey,
                        ComplianceDefenderRuntimeRules
                            .ServiceType,
                        artimationActor),
                    cancellationToken);

            /*
             * Defender receives an immutable Artimation connection
             * version that references the same secretref: authority as
             * the existing Microsoft Enterprise Application source.
             * Secret bytes never enter enrollment or connection
             * metadata.
             */
            var metadataJson =
                JsonSerializer.Serialize(
                    new ComplianceMicrosoftConnectionMetadata(
                        enrollment.DirectoryTenantId,
                        enrollment.ClientId),
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions);

            var approvedHosts =
                new[]
                {
                    defenderCloud.ApiRoot.Host,
                    defenderCloud.TokenResourceRoot.Host,
                    defenderCloud.AuthorityRoot.Host
                }
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var publishedVersion =
                await connectionService
                    .PublishVersionAsync(
                        new
                            PublishArtimationConnectionVersionCommand(
                                connection.Id,
                                connection.ConcurrencyToken,
                                new
                                    ArtimationConnectionVersionDraft(
                                        defenderCloud
                                            .CloudEnvironment,
                                        ArtimationAuthenticationModes
                                            .ApplicationOAuth,
                                        sourceConnection
                                            .CredentialReference,
                                        approvedHosts,
                                        requiredPermissions,
                                        Array.Empty<string>(),
                                        Array.Empty<string>(),
                                        metadataJson),
                                artimationActor),
                        cancellationToken);

            var resolvedDefender =
                await new
                    ComplianceDefenderConnectionTenantService()
                    .ResolveAsync(
                        db,
                        command.TargetOrganizationId,
                        connection.Id,
                        publishedVersion
                            .ConnectionVersionId,
                        cancellationToken);

            var connectionResolved =
                resolvedDefender.TargetOrganizationId ==
                    command.TargetOrganizationId &&
                resolvedDefender.DirectoryTenantId ==
                    enrollment.DirectoryTenantId &&
                resolvedDefender.ClientId ==
                    enrollment.ClientId &&
                string.Equals(
                    resolvedDefender.CredentialReference,
                    sourceConnection.CredentialReference,
                    StringComparison.Ordinal) &&
                requiredPermissions.All(
                    permission =>
                        resolvedDefender.ApprovedScopes
                            .Contains(
                                permission,
                                StringComparer.OrdinalIgnoreCase));

            if (!connectionResolved)
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.defender.enrollment.connection_resolution_invalid",
                    "The published Defender Artimation Connection did not resolve to the validated tenant, client, credential reference, and approved permission.");
            }

            defenderRule.ConnectionId =
                connection.Id;

            defenderRule.ConnectionVersionId =
                publishedVersion
                    .ConnectionVersionId;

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
                    expectedSettingsConcurrencyToken,
                    settingsActor,
                    cancellationToken);

            var persistedDataSources =
                await settingsService.GetSectionAsync(
                    command.TargetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    "Data Sources",
                    cancellationToken);

            var persistedConfiguration =
                persistedDataSources.Configuration
                    .Deserialize<
                        ComplianceDataSourcesConfiguration>(
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions)
                ??
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.defender.enrollment.source_binding_invalid",
                    "Persisted Defender Data Source configuration could not be resolved.");

            var persistedDefenderRule =
                persistedConfiguration.Sources
                    .SingleOrDefault(
                        value =>
                            string.Equals(
                                value.SourceKey,
                                ComplianceOperationsSourceKeys
                                    .Defender,
                                StringComparison.Ordinal));

            if (
                persistedDefenderRule is null ||
                persistedDefenderRule.ConnectionId !=
                    connection.Id ||
                persistedDefenderRule.ConnectionVersionId !=
                    publishedVersion.ConnectionVersionId ||
                saved.IsDefault ||
                !saved.ConcurrencyToken.HasValue)
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.defender.enrollment.source_binding_invalid",
                    "The validated Defender connection was not persisted as the canonical Compliance Operations Defender Data Source binding.");
            }

            enrollment.DefenderConnectionId =
                connection.Id;

            enrollment.DefenderConnectionVersionId =
                publishedVersion.ConnectionVersionId;

            enrollment.Status =
                ComplianceDefenderConnectionEnrollmentStatuses
                    .Activated;

            enrollment.IsCurrent =
                false;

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
                    DefenderConnectionId =
                        connection.Id,
                    DefenderConnectionVersionId =
                        publishedVersion
                            .ConnectionVersionId,
                    publishedVersion.VersionNumber,
                    publishedVersion.Fingerprint,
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
        catch (
            ComplianceDefenderConnectionEnrollmentException)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw;
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw Failure(
                exception.StatusCode,
                "compliance.defender.enrollment.connection_validation_failed",
                $"The canonical Defender Artimation Connection failed validation. {exception.Message}");
        }
        catch (
            ArtimationPolicyException exception)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                exception.Code,
                exception.Message);
        }
        catch (
            ArtimationConcurrencyException exception)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.artimation_concurrency",
                exception.Message);
        }
        catch (
            DbUpdateConcurrencyException)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.concurrency",
                "Microsoft Defender onboarding state changed concurrently.");
        }
        catch (
            DbUpdateException)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.persistence_conflict",
                "Microsoft Defender activation conflicted with existing governed connection state.");
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private static void ValidateCommand(
        ActivateComplianceDefenderConnectionEnrollmentCommand
            command)
    {
        if (
            command.TargetOrganizationId ==
                Guid.Empty ||
            command.EnrollmentId ==
                Guid.Empty ||
            command.ActorOrganizationId ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                command.AccessPath))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.defender.enrollment.activation_request_invalid",
                "Defender activation requires valid target, enrollment, actor, and access-path context.");
        }
    }

    private static void EnsureConcurrency(
        ComplianceDefenderConnectionEnrollment enrollment,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            expectedConcurrencyToken !=
                enrollment.ConcurrencyToken)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.concurrency",
                "The Microsoft Defender onboarding enrollment changed before activation was applied.");
        }
    }

    private static void ValidateSubmittedIdentity(
        ComplianceDefenderConnectionEnrollment enrollment)
    {
        if (
            !enrollment.SubmittedAtUtc.HasValue ||
            !enrollment.ConsumedAtUtc.HasValue ||
            !enrollment.ObservedDirectoryTenantId.HasValue ||
            enrollment.ObservedDirectoryTenantId.Value !=
                enrollment.DirectoryTenantId ||
            !enrollment.ObservedClientId.HasValue ||
            enrollment.ObservedClientId.Value !=
                enrollment.ClientId ||
            !enrollment.ObservedEnterpriseApplicationId
                .HasValue ||
            enrollment.ObservedEnterpriseApplicationId
                .Value !=
                enrollment.EnterpriseApplicationId ||
            !enrollment.ObservedServicePrincipalId
                .HasValue ||
            enrollment.ObservedServicePrincipalId
                .Value ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                enrollment.CompletionFingerprint))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.submission_incomplete",
                "The Defender onboarding callback does not contain a complete organization-bound Microsoft identity submission.");
        }

        IReadOnlyList<string> observedPermissions;

        try
        {
            observedPermissions =
                JsonSerializer.Deserialize<string[]>(
                    enrollment.ObservedPermissionsJson ??
                        "[]",
                    JsonOptions)
                ??
                Array.Empty<string>();
        }
        catch (JsonException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.observed_permissions_invalid",
                "The Defender onboarding callback permission state is invalid.");
        }

        if (
            !observedPermissions.Contains(
                ComplianceDefenderRuntimeRules
                    .ApplicationPermissionMachineRead,
                StringComparer.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.permission_not_submitted",
                "The Defender onboarding callback did not report the required Machine.Read.All application permission.");
        }
    }

    private static IReadOnlyList<string>
        ResolveRequiredPermissions(
            ComplianceDefenderConnectionEnrollment enrollment)
    {
        string[] required;

        try
        {
            required =
                JsonSerializer.Deserialize<string[]>(
                    enrollment.RequiredPermissionsJson,
                    JsonOptions)
                ??
                Array.Empty<string>();
        }
        catch (JsonException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.permissions_invalid",
                "Persisted Defender enrollment permissions are invalid.");
        }

        var normalized =
            required
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .Select(
                    value =>
                        value.Trim())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (
            normalized.Length != 1 ||
            !string.Equals(
                normalized[0],
                ComplianceDefenderRuntimeRules
                    .ApplicationPermissionMachineRead,
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.permissions_invalid",
                "Defender onboarding must retain exactly the Machine.Read.All application permission.");
        }

        return normalized;
    }

    private static void ValidateSourceConnection(
        ComplianceDefenderConnectionEnrollment enrollment,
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
            !source.CredentialReference
                .StartsWith(
                    "secretref:",
                    StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.credential_authority_changed",
                "The Microsoft Enterprise Application credential authority changed after Defender onboarding was issued. Generate a new onboarding package.");
        }
    }

    private static void AddAudit(
        TenantDbContext db,
        ComplianceDefenderConnectionEnrollment enrollment,
        string eventType,
        ActivateComplianceDefenderConnectionEnrollmentCommand
            command,
        object metadata)
    {
        db.Set<ArtimationAuditEvent>()
            .Add(
                new ArtimationAuditEvent
                {
                    EventType =
                        eventType,

                    ConnectionId =
                        enrollment.DefenderConnectionId,

                    ConnectionVersionId =
                        enrollment
                            .DefenderConnectionVersionId,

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
        catch (
            DbUpdateConcurrencyException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.concurrency",
                "Microsoft Defender onboarding state changed concurrently.");
        }
        catch (
            DbUpdateException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.enrollment.persistence_conflict",
                "Microsoft Defender onboarding state conflicts with existing governed connection state.");
        }
    }

    private static
        ComplianceDefenderConnectionEnrollmentState
        State(
            ComplianceDefenderConnectionEnrollment enrollment)
    {
        IReadOnlyList<string> requiredPermissions;

        try
        {
            requiredPermissions =
                JsonSerializer.Deserialize<string[]>(
                    enrollment.RequiredPermissionsJson,
                    JsonOptions)
                ??
                Array.Empty<string>();
        }
        catch (JsonException)
        {
            requiredPermissions =
                Array.Empty<string>();
        }

        return
            new ComplianceDefenderConnectionEnrollmentState(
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
                requiredPermissions,
                enrollment.PackageFingerprint,
                enrollment.IssuedAtUtc,
                enrollment.ExpiresAtUtc,
                enrollment.SubmittedAtUtc,
                enrollment.ConsumedAtUtc,
                enrollment.RevokedAtUtc,
                enrollment.FailedCompletionAttempts,
                enrollment.DefenderConnectionId,
                enrollment.DefenderConnectionVersionId,
                enrollment.ConcurrencyToken);
    }

    private static
        ComplianceDefenderConnectionEnrollmentException
        Failure(
            int statusCode,
            string code,
            string message) =>
            new(
                statusCode,
                code,
                message);
}