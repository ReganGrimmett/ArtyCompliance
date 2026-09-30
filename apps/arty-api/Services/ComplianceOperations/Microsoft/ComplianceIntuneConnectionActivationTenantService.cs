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
 * STEP240QC2_INTUNE_CANONICAL_ACTIVATION
 *
 * Independently validates the organization-bound Intune enrollment
 * against Microsoft Graph, publishes an immutable governed
 * microsoft.graph Artimation connection using the existing opaque
 * credential authority, binds it to the canonical Intune Data Source,
 * and only then transitions the enrollment to Activated.
 */

public sealed record
    ActivateComplianceIntuneConnectionEnrollmentCommand(
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        Guid ExpectedConcurrencyToken,
        Guid RequestedByUserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed class
    ComplianceIntuneConnectionActivationTenantService
{
    private const string IntuneConnectionKey =
        "compliance.intune.graph";

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyList<string>
        IntunePermissions =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceIntuneConnectionEnrollmentRules.RequiredManagedDevicesPermission
                });

    private readonly ComplianceMicrosoftGraphClient _graph;

    public ComplianceIntuneConnectionActivationTenantService(
        ComplianceMicrosoftGraphClient graph)
    {
        _graph =
            graph ??
            throw new ArgumentNullException(
                nameof(graph));
    }

    public async Task<
        ComplianceIntuneConnectionEnrollmentState>
        ActivateAsync(
            TenantDbContext db,
            ActivateComplianceIntuneConnectionEnrollmentCommand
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
                    ComplianceIntuneConnectionEnrollment>()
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
                "compliance.intune.enrollment.not_found",
                "Microsoft Intune onboarding enrollment was not found.");
        }

        EnsureConcurrency(
            enrollment,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                enrollment.Status,
                ComplianceIntuneConnectionEnrollmentStatuses
                    .Activated,
                StringComparison.Ordinal))
        {
            if (
                enrollment.IntuneConnectionId.HasValue &&
                enrollment.IntuneConnectionVersionId
                    .HasValue)
            {
                return State(
                    enrollment);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.activation_incomplete",
                "The Intune enrollment is marked Activated but does not retain its canonical connection identity.");
        }

        if (
            !string.Equals(
                enrollment.Status,
                ComplianceIntuneConnectionEnrollmentStatuses
                    .Submitted,
                StringComparison.Ordinal) &&
            !string.Equals(
                enrollment.Status,
                ComplianceIntuneConnectionEnrollmentStatuses
                    .Validated,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.activation_state_invalid",
                "Microsoft Intune activation requires a Submitted or Validated enrollment.");
        }

        if (!enrollment.IsCurrent)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.not_current",
                "Microsoft Intune activation requires the current enrollment.");
        }

        ValidateSubmittedIdentity(
            enrollment);

        var requiredPermissions =
            ResolveRequiredPermissions(
                enrollment);

        ComplianceMicrosoftResolvedConnection
            sourceConnection;

        ComplianceMicrosoftCloudProfile
            microsoftCloud;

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

            microsoftCloud =
                ComplianceMicrosoftRuntimeRules
                    .ResolveCloud(
                        enrollment.CloudEnvironment);

            ValidateSourceConnection(
                enrollment,
                sourceConnection);

            var approvedHosts =
                new[]
                {
                    microsoftCloud.GraphRoot.Host,
                    microsoftCloud.AuthorityRoot.Host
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
             * is copied into Intune enrollment persistence.
             *
             * The source connection/version identity is retained on
             * the probe so credential-use auditing points back to the
             * canonical credential authority that actually supplied
             * the application credential.
             */
            var probeConnection =
                new ComplianceMicrosoftResolvedConnection(
                    sourceConnection.ConnectionId,
                    sourceConnection.ConnectionVersionId,
                    command.TargetOrganizationId,
                    sourceConnection.VersionNumber,
                    microsoftCloud.CloudEnvironment,
                    ArtimationAuthenticationModes
                        .ApplicationOAuth,
                    sourceConnection.ConnectionFingerprint,
                    microsoftCloud.GraphRoot,
                    microsoftCloud.AuthorityRoot,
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
             * least-data Intune request through the guarded API
             * client before creating any Intune connection.
             */
            var probeUri =
                new Uri(
                    microsoftCloud.GraphRoot.AbsoluteUri
                        .TrimEnd('/') +
                    "/v1.0/deviceManagement/managedDevices?$top=1&$select=id",
                    UriKind.Absolute);

            _ =
                await _graph.GetPageAsync(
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
                "compliance.intune.enrollment.validation_failed",
                $"Arty could not independently validate Microsoft Intune application access. {exception.Message}");
        }

        if (
            string.Equals(
                enrollment.Status,
                ComplianceIntuneConnectionEnrollmentStatuses
                    .Submitted,
                StringComparison.Ordinal))
        {
            enrollment.Status =
                ComplianceIntuneConnectionEnrollmentStatuses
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
            microsoftCloud,
            requiredPermissions,
            command,
            cancellationToken);
    }

    private static async Task<
        ComplianceIntuneConnectionEnrollmentState>
        ActivateValidatedAsync(
            TenantDbContext db,
            ComplianceIntuneConnectionEnrollment
                enrollment,
            ComplianceMicrosoftResolvedConnection
                sourceConnection,
            ComplianceMicrosoftCloudProfile microsoftCloud,
            IReadOnlyList<string> requiredPermissions,
            ActivateComplianceIntuneConnectionEnrollmentCommand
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
                "compliance.intune.enrollment.data_sources_invalid",
                "Compliance Operations Data Sources configuration could not be loaded.");

        var intuneRules =
            configuration.Sources
                .Where(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Intune,
                            StringComparison.Ordinal))
                .ToArray();

        if (intuneRules.Length != 1)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.intune_rule_invalid",
                "Compliance Operations must contain exactly one canonical Intune data-source rule.");
        }

        var intuneRule =
            intuneRules[0];

        if (
            intuneRule.ConnectionId.HasValue ||
            intuneRule.ConnectionVersionId.HasValue)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.source_already_bound",
                "Microsoft Intune already has a canonical Compliance Operations connection binding.");
        }

        var existingIntuneConnection =
            await db.ArtimationConnections
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.Key ==
                            IntuneConnectionKey,
                    cancellationToken);

        if (existingIntuneConnection)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.connection_exists",
                "The target Organization already contains a Microsoft Intune Artimation Connection or the reserved Compliance Intune connection key.");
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
                "compliance.intune.enrollment.settings_concurrency_missing",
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
                        IntuneConnectionKey,
                        ComplianceMicrosoftRuntimeRules
                            .MicrosoftGraphServiceType,
                        artimationActor),
                    cancellationToken);

            /*
             * Intune receives an immutable Artimation connection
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
                    microsoftCloud.GraphRoot.Host,
                    microsoftCloud.AuthorityRoot.Host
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
                                        microsoftCloud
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

            var resolvedIntune =
                await new
                    ComplianceMicrosoftConnectionTenantService()
                    .ResolveAsync(
                        db,
                        command.TargetOrganizationId,
                        connection.Id,
                        publishedVersion
                            .ConnectionVersionId,
                        cancellationToken);

            var connectionResolved =
                resolvedIntune.TargetOrganizationId ==
                    command.TargetOrganizationId &&
                resolvedIntune.DirectoryTenantId ==
                    enrollment.DirectoryTenantId &&
                resolvedIntune.ClientId ==
                    enrollment.ClientId &&
                string.Equals(
                    resolvedIntune.CredentialReference,
                    sourceConnection.CredentialReference,
                    StringComparison.Ordinal) &&
                requiredPermissions.All(
                    permission =>
                        resolvedIntune.ApprovedScopes
                            .Contains(
                                permission,
                                StringComparer.OrdinalIgnoreCase));

            if (!connectionResolved)
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.intune.enrollment.connection_resolution_invalid",
                    "The published Intune Artimation Connection did not resolve to the validated tenant, client, credential reference, and approved permission.");
            }

            intuneRule.ConnectionId =
                connection.Id;

            intuneRule.ConnectionVersionId =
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
                    "compliance.intune.enrollment.source_binding_invalid",
                    "Persisted Intune Data Source configuration could not be resolved.");

            var persistedIntuneRule =
                persistedConfiguration.Sources
                    .SingleOrDefault(
                        value =>
                            string.Equals(
                                value.SourceKey,
                                ComplianceOperationsSourceKeys
                                    .Intune,
                                StringComparison.Ordinal));

            if (
                persistedIntuneRule is null ||
                persistedIntuneRule.ConnectionId !=
                    connection.Id ||
                persistedIntuneRule.ConnectionVersionId !=
                    publishedVersion.ConnectionVersionId ||
                saved.IsDefault ||
                !saved.ConcurrencyToken.HasValue)
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.intune.enrollment.source_binding_invalid",
                    "The validated Intune connection was not persisted as the canonical Compliance Operations Intune Data Source binding.");
            }

            enrollment.IntuneConnectionId =
                connection.Id;

            enrollment.IntuneConnectionVersionId =
                publishedVersion.ConnectionVersionId;

            enrollment.Status =
                ComplianceIntuneConnectionEnrollmentStatuses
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
                    IntuneConnectionId =
                        connection.Id,
                    IntuneConnectionVersionId =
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
            ComplianceIntuneConnectionEnrollmentException)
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
                "compliance.intune.enrollment.connection_validation_failed",
                $"The canonical Intune Artimation Connection failed validation. {exception.Message}");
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
                "compliance.intune.enrollment.artimation_concurrency",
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
                "compliance.intune.enrollment.concurrency",
                "Microsoft Intune onboarding state changed concurrently.");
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
                "compliance.intune.enrollment.persistence_conflict",
                "Microsoft Intune activation conflicted with existing governed connection state.");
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
        ActivateComplianceIntuneConnectionEnrollmentCommand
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
                "compliance.intune.enrollment.activation_request_invalid",
                "Intune activation requires valid target, enrollment, actor, and access-path context.");
        }
    }

    private static void EnsureConcurrency(
        ComplianceIntuneConnectionEnrollment enrollment,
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
                "compliance.intune.enrollment.concurrency",
                "The Microsoft Intune onboarding enrollment changed before activation was applied.");
        }
    }

    private static void ValidateSubmittedIdentity(
        ComplianceIntuneConnectionEnrollment enrollment)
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
                "compliance.intune.enrollment.submission_incomplete",
                "The Intune onboarding callback does not contain a complete organization-bound Microsoft identity submission.");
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
                "compliance.intune.enrollment.observed_permissions_invalid",
                "The Intune onboarding callback permission state is invalid.");
        }

        if (
            !observedPermissions.Contains(
                ComplianceIntuneConnectionEnrollmentRules.RequiredManagedDevicesPermission,
                StringComparer.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.permission_not_submitted",
                "The Intune onboarding callback did not report the required DeviceManagementManagedDevices.Read.All application permission.");
        }
    }

    private static IReadOnlyList<string>
        ResolveRequiredPermissions(
            ComplianceIntuneConnectionEnrollment enrollment)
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
                "compliance.intune.enrollment.permissions_invalid",
                "Persisted Intune enrollment permissions are invalid.");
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
                ComplianceIntuneConnectionEnrollmentRules.RequiredManagedDevicesPermission,
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.permissions_invalid",
                "Intune onboarding must retain exactly the DeviceManagementManagedDevices.Read.All application permission.");
        }

        return normalized;
    }

    private static void ValidateSourceConnection(
        ComplianceIntuneConnectionEnrollment enrollment,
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
                "compliance.intune.enrollment.credential_authority_changed",
                "The Microsoft Enterprise Application credential authority changed after Intune onboarding was issued. Generate a new onboarding package.");
        }
    }

    private static void AddAudit(
        TenantDbContext db,
        ComplianceIntuneConnectionEnrollment enrollment,
        string eventType,
        ActivateComplianceIntuneConnectionEnrollmentCommand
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
                        enrollment.IntuneConnectionId,

                    ConnectionVersionId =
                        enrollment
                            .IntuneConnectionVersionId,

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
                "compliance.intune.enrollment.concurrency",
                "Microsoft Intune onboarding state changed concurrently.");
        }
        catch (
            DbUpdateException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.intune.enrollment.persistence_conflict",
                "Microsoft Intune onboarding state conflicts with existing governed connection state.");
        }
    }

    private static
        ComplianceIntuneConnectionEnrollmentState
        State(
            ComplianceIntuneConnectionEnrollment enrollment)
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
            new ComplianceIntuneConnectionEnrollmentState(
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
                enrollment.IntuneConnectionId,
                enrollment.IntuneConnectionVersionId,
                enrollment.ConcurrencyToken);
    }

    private static
        ComplianceIntuneConnectionEnrollmentException
        Failure(
            int statusCode,
            string code,
            string message) =>
            new(
                statusCode,
                code,
                message);
}