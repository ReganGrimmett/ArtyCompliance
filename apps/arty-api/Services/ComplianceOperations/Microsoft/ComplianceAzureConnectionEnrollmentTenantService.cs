using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class
    ComplianceAzureConnectionEnrollmentTenantService
{
    private const string MicrosoftGraphServiceType =
        "microsoft.graph";

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private readonly ArtyDbContext
        _controlDb;

    private readonly
        IComplianceConnectionBootstrapInstanceIdentity
        _instanceIdentity;

    private readonly
        IComplianceAzureConnectionEnrollmentSecurity
        _enrollmentSecurity;

    public ComplianceAzureConnectionEnrollmentTenantService(
        ArtyDbContext controlDb,
        IComplianceConnectionBootstrapInstanceIdentity
            instanceIdentity,
        IComplianceAzureConnectionEnrollmentSecurity
            enrollmentSecurity)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _instanceIdentity =
            instanceIdentity ??
            throw new ArgumentNullException(
                nameof(instanceIdentity));

        _enrollmentSecurity =
            enrollmentSecurity ??
            throw new ArgumentNullException(
                nameof(enrollmentSecurity));
    }

    public async Task<
        ComplianceAzureConnectionEnrollmentIssue>
        IssueAsync(
            TenantDbContext db,
            IssueComplianceAzureConnectionEnrollmentCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        ValidateIssuer(
            command);

        var instance =
            _instanceIdentity.Get();

        var microsoftIdentity =
            await ResolveMicrosoftIdentityAsync(
                db,
                command.TargetOrganizationId,
                command.MicrosoftSourceId,
                cancellationToken);

        var now =
            DateTime.UtcNow;

        var existing =
            await db
                .Set<
                    ComplianceAzureConnectionEnrollment>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ConnectorType ==
                            ComplianceAzureConnectionEnrollmentRules
                                .ConnectorType &&
                        value.IsCurrent,
                    cancellationToken);

        if (existing is not null)
        {
            if (
                string.Equals(
                    existing.Status,
                    ComplianceAzureConnectionEnrollmentStatuses
                        .Pending,
                    StringComparison.Ordinal) &&
                existing.ExpiresAtUtc <=
                    now)
            {
                existing.Status =
                    ComplianceAzureConnectionEnrollmentStatuses
                        .Expired;

                existing.IsCurrent =
                    false;

                existing.ConcurrencyToken =
                    Guid.NewGuid();

                AddAudit(
                    db,
                    existing,
                    "artimation.connection.enrollment.expired",
                    new
                    {
                        existing.Id,
                        existing.ConnectorType,
                        existing.ExpiresAtUtc
                    });
            }
            else
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.azure.enrollment.active",
                    "A current Microsoft Azure onboarding enrollment already exists for this organization.");
            }
        }

        var enrollmentId =
            Guid.NewGuid();

        var expiresAtUtc =
            NormalizePersistenceTimestamp(
                now.Add(
                    ComplianceAzureConnectionEnrollmentRules
                        .EnrollmentLifetime));

        var requiredActions =
            ComplianceAzureConnectionEnrollmentRules
                .RequiredActions
                .ToArray();

        var token =
            CreateEnrollmentToken();

        var completionUri =
            BuildCompletionUri(
                instance.PublicBaseUri,
                command.TargetOrganizationId,
                enrollmentId);

        var packageFingerprint =
            ComputeFingerprint(
                new
                {
                    instance.InstanceId,
                    command.TargetOrganizationId,
                    EnrollmentId =
                        enrollmentId,
                    ConnectorType =
                        ComplianceAzureConnectionEnrollmentRules
                            .ConnectorType,
                    microsoftIdentity.IdentityProviderId,
                    microsoftIdentity.EnterpriseApplicationId,
                    microsoftIdentity.DirectoryTenantId,
                    microsoftIdentity.ClientId,
                    microsoftIdentity.ServicePrincipalId,
                    microsoftIdentity.SourceConnectionId,
                    microsoftIdentity.SourceConnectionVersionId,
                    microsoftIdentity.CloudEnvironment,
                    RequiredActions =
                        requiredActions,
                    ExpiresAtUtc =
                        expiresAtUtc,
                    CompletionUri =
                        completionUri
                });

        var packageSignature =
            await _enrollmentSecurity
                .CreatePackageSignatureAsync(
                    instance.InstanceId,
                    command.TargetOrganizationId,
                    enrollmentId,
                    packageFingerprint,
                    expiresAtUtc,
                    cancellationToken);

        var enrollment =
            new ComplianceAzureConnectionEnrollment
            {
                Id =
                    enrollmentId,

                TargetOrganizationId =
                    command.TargetOrganizationId,

                ArtyInstanceId =
                    instance.InstanceId,

                ConnectorType =
                    ComplianceAzureConnectionEnrollmentRules
                        .ConnectorType,

                Status =
                    ComplianceAzureConnectionEnrollmentStatuses
                        .Pending,

                IsCurrent =
                    true,

                IdentityProviderId =
                    microsoftIdentity.IdentityProviderId,

                EnterpriseApplicationId =
                    microsoftIdentity.EnterpriseApplicationId,

                DirectoryTenantId =
                    microsoftIdentity.DirectoryTenantId,

                ClientId =
                    microsoftIdentity.ClientId,

                ServicePrincipalId =
                    microsoftIdentity.ServicePrincipalId,

                SourceConnectionId =
                    microsoftIdentity.SourceConnectionId,

                SourceConnectionVersionId =
                    microsoftIdentity.SourceConnectionVersionId,

                CloudEnvironment =
                    microsoftIdentity.CloudEnvironment,

                RequiredActionsJson =
                    JsonSerializer.Serialize(
                        requiredActions,
                        JsonOptions),

                EnrollmentTokenSha256 =
                    ComputeSha256(
                        token),

                PackageFingerprint =
                    packageFingerprint,

                IssuedByUserId =
                    command.RequestedByUserId,

                ActorOrganizationId =
                    command.ActorOrganizationId,

                AccessPath =
                    command.AccessPath.Trim(),

                Designation =
                    string.IsNullOrWhiteSpace(
                        command.Designation)
                        ? null
                        : command.Designation.Trim(),

                AccessGrantId =
                    command.AccessGrantId,

                IssuedAtUtc =
                    now,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now,

                ExpiresAtUtc =
                    expiresAtUtc,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<
                ComplianceAzureConnectionEnrollment>()
            .Add(
                enrollment);

        AddAudit(
            db,
            enrollment,
            "artimation.connection.enrollment.issued",
            new
            {
                enrollment.Id,
                enrollment.ArtyInstanceId,
                enrollment.ConnectorType,
                enrollment.IdentityProviderId,
                enrollment.EnterpriseApplicationId,
                enrollment.DirectoryTenantId,
                enrollment.ClientId,
                enrollment.ServicePrincipalId,
                enrollment.SourceConnectionId,
                enrollment.SourceConnectionVersionId,
                enrollment.CloudEnvironment,
                RequiredActions =
                    requiredActions,
                enrollment.PackageFingerprint,
                enrollment.ExpiresAtUtc
            });

        await SaveAsync(
            db,
            cancellationToken);

        return new(
            State(
                enrollment),
            token,
            packageSignature,
            completionUri);
    }

    public async Task<
        ComplianceAzureConnectionEnrollmentState?>
        GetCurrentAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            targetOrganizationId ==
                Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.enrollment.target_invalid",
                "A Target Organization is required to resolve Microsoft Azure onboarding state.");
        }

        var enrollment =
            await db
                .Set<
                    ComplianceAzureConnectionEnrollment>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ConnectorType ==
                            ComplianceAzureConnectionEnrollmentRules
                                .ConnectorType &&
                        value.IsCurrent,
                    cancellationToken);

        return enrollment is null
            ? null
            : State(
                enrollment);
    }

    public async Task<
        IReadOnlyList<
            ComplianceAzureMicrosoftSourceOption>>
        ListMicrosoftSourcesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            targetOrganizationId ==
                Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.enrollment.target_invalid",
                "A Target Organization is required to list Microsoft Azure onboarding sources.");
        }

        var sources =
            await _controlDb
                .Set<ApplicationUserSyncSource>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId)
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var options =
            new List<
                ComplianceAzureMicrosoftSourceOption>();

        foreach (var source in sources)
        {
            if (
                source.CurrentVersionNumber <
                    1)
            {
                continue;
            }

            var version =
                await _controlDb
                    .Set<
                        ApplicationUserSyncSourceVersion>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceId ==
                                source.Id &&
                            value.VersionNumber ==
                                source.CurrentVersionNumber,
                        cancellationToken);

            if (
                version is null ||
                !version.IsEnabled)
            {
                continue;
            }

            ResolvedMicrosoftIdentity
                resolved;

            try
            {
                /*
                 * Reuse the exact enrollment eligibility authority.
                 * The GUI source catalog must never expose a source that
                 * would bypass the same tenant/application/connection
                 * checks used when the package is actually issued.
                 */
                resolved =
                    await ResolveMicrosoftIdentityAsync(
                        db,
                        targetOrganizationId,
                        source.Id,
                        cancellationToken);
            }
            catch (
                ComplianceAzureConnectionEnrollmentException)
            {
                continue;
            }

            var applicationName =
                string.IsNullOrWhiteSpace(
                    version.ApplicationName)
                    ? "Arty Enterprise Application"
                    : version.ApplicationName.Trim();

            options.Add(
                new(
                    source.Id,
                    applicationName,
                    resolved.CloudEnvironment,
                    version.VersionNumber));
        }

        return options;
    }
    public async Task<
        ComplianceAzureConnectionEnrollmentState>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid enrollmentId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        var enrollment =
            await db
                .Set<
                    ComplianceAzureConnectionEnrollment>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            enrollmentId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (enrollment is null)
        {
            throw Failure(
                StatusCodes.Status404NotFound,
                "compliance.azure.enrollment.not_found",
                "Microsoft Azure onboarding enrollment was not found.");
        }

        return State(
            enrollment);
    }

    public async Task<
        ComplianceAzureConnectionEnrollmentState>
        CompleteAsync(
            TenantDbContext db,
            CompleteComplianceAzureConnectionEnrollmentCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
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
            throw NotFound();
        }

        /*
         * Verify the one-time token before returning any enrollment
         * state information. The stored value is only a SHA-256
         * digest and comparison is constant-time.
         */
        if (
            !TokenMatches(
                command.EnrollmentToken,
                enrollment.EnrollmentTokenSha256))
        {
            throw NotFound();
        }

        var instance =
            _instanceIdentity.Get();

        var now =
            DateTime.UtcNow;

        if (
            enrollment.ArtyInstanceId !=
                instance.InstanceId ||
            command.ArtyInstanceId !=
                enrollment.ArtyInstanceId)
        {
            await RecordValidatedTokenFailureAsync(
                db,
                enrollment,
                "compliance.azure.enrollment.instance_mismatch",
                now,
                cancellationToken);

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.instance_mismatch",
                "The onboarding package does not belong to this Arty instance.");
        }

        if (
            enrollment.ConsumedAtUtc.HasValue ||
            !string.Equals(
                enrollment.Status,
                ComplianceAzureConnectionEnrollmentStatuses
                    .Pending,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.already_consumed",
                "The Microsoft Azure onboarding enrollment has already been consumed.");
        }

        if (
            enrollment.ExpiresAtUtc <=
                now)
        {
            enrollment.Status =
                ComplianceAzureConnectionEnrollmentStatuses
                    .Expired;

            enrollment.IsCurrent =
                false;

            enrollment.ConcurrencyToken =
                Guid.NewGuid();

            AddAudit(
                db,
                enrollment,
                "artimation.connection.enrollment.expired",
                new
                {
                    enrollment.Id,
                    enrollment.ExpiresAtUtc
                });

            await SaveAsync(
                db,
                cancellationToken);

            throw Failure(
                StatusCodes.Status410Gone,
                "compliance.azure.enrollment.expired",
                "The Microsoft Azure onboarding enrollment has expired.");
        }

        if (
            !string.Equals(
                command.PackageFingerprint,
                enrollment.PackageFingerprint,
                StringComparison.OrdinalIgnoreCase) ||
            !MatchesPersistenceTimestamp(
                command.ExpiresAtUtc,
                enrollment.ExpiresAtUtc))
        {
            await RecordValidatedTokenFailureAsync(
                db,
                enrollment,
                "compliance.azure.enrollment.package_mismatch",
                DateTime.UtcNow,
                cancellationToken);

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.package_mismatch",
                "The signed Azure onboarding package does not match the persisted enrollment.");
        }

        var observedPermissions =
            NormalizeActions(
                command.GrantedActions);

        var observedCloudEnvironment =
            command.CloudEnvironment?
                .Trim() ??
            string.Empty;

        var selectedSubscriptionIds =
            NormalizeSubscriptionIds(
                command.SelectedSubscriptionIds);

        if (
            command.DirectoryTenantId !=
                enrollment.DirectoryTenantId ||
            command.ClientId !=
                enrollment.ClientId ||
            command.EnterpriseApplicationId !=
                enrollment.EnterpriseApplicationId ||
            command.ServicePrincipalId ==
                Guid.Empty ||
            !string.Equals(
                observedCloudEnvironment,
                enrollment.CloudEnvironment,
                StringComparison.Ordinal) ||
            (
                selectedSubscriptionIds.Length == 0 ||
                selectedSubscriptionIds.Length >
                    ComplianceAzureConnectionEnrollmentRules
                        .MaximumSubscriptions ||
                command.ObservedReaderRoleDefinitionId !=
                    Guid.Parse(
                        ComplianceAzureConnectionEnrollmentRules
                            .ReaderRoleDefinitionId) ||
                ComplianceAzureConnectionEnrollmentRules
                    .RequiredActions
                    .Any(
                        action =>
                            !observedPermissions.Contains(
                                action,
                                StringComparer.OrdinalIgnoreCase))
            ))
        {
            await RecordValidatedTokenFailureAsync(
                db,
                enrollment,
                "compliance.azure.enrollment.microsoft_identity_mismatch",
                now,
                cancellationToken);

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.microsoft_identity_mismatch",
                "The Microsoft tenant, application provenance, ApplicationOAuth client, observed runtime service principal, cloud, or Azure permission does not match the organization-bound onboarding package.");
        }

        var completionFingerprint =
            ComputeFingerprint(
                new
                {
                    enrollment.ArtyInstanceId,
                    enrollment.TargetOrganizationId,
                    enrollment.Id,
                    command.DirectoryTenantId,
                    command.ClientId,
                    command.EnterpriseApplicationId,
                    command.ServicePrincipalId,
                    command.ObservedReaderRoleDefinitionId,
                    SelectedSubscriptionIds =
                        selectedSubscriptionIds,
                    CloudEnvironment =
                        observedCloudEnvironment,
                    GrantedActions =
                        observedPermissions
                });

        enrollment.ObservedDirectoryTenantId =
            command.DirectoryTenantId;

        enrollment.ObservedClientId =
            command.ClientId;

        enrollment.ObservedEnterpriseApplicationId =
            command.EnterpriseApplicationId;

        enrollment.ObservedServicePrincipalId =
            command.ServicePrincipalId;

        enrollment.ObservedReaderRoleDefinitionId =
            command.ObservedReaderRoleDefinitionId;

        enrollment.SelectedSubscriptionIdsJson =
            JsonSerializer.Serialize(
                selectedSubscriptionIds,
                JsonOptions);

        enrollment.ObservedActionsJson =
            JsonSerializer.Serialize(
                observedPermissions,
                JsonOptions);

        enrollment.CompletionFingerprint =
            completionFingerprint;

        enrollment.SubmittedAtUtc =
            now;

        enrollment.ConsumedAtUtc =
            now;

        enrollment.Status =
            ComplianceAzureConnectionEnrollmentStatuses
                .Submitted;

        enrollment.UpdatedAtUtc =
            now;

        enrollment.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            db,
            enrollment,
            "artimation.connection.enrollment.submitted",
            new
            {
                enrollment.Id,
                enrollment.ArtyInstanceId,
                enrollment.DirectoryTenantId,
                enrollment.ClientId,
                enrollment.EnterpriseApplicationId,
                enrollment.ServicePrincipalId,
                enrollment.CloudEnvironment,
                GrantedActions =
                    observedPermissions,
                enrollment.CompletionFingerprint
            });

        await SaveAsync(
            db,
            cancellationToken);

        return State(
            enrollment);
    }

    public async Task<
        ComplianceAzureConnectionEnrollmentState>
        RevokeAsync(
            TenantDbContext db,
            RevokeComplianceAzureConnectionEnrollmentCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        ValidateRevoker(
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

        if (
            command.ExpectedConcurrencyToken ==
                Guid.Empty ||
            command.ExpectedConcurrencyToken !=
                enrollment.ConcurrencyToken)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.concurrency",
                "The Microsoft Azure onboarding enrollment changed before the revoke request was applied.");
        }

        if (
            string.Equals(
                enrollment.Status,
                ComplianceAzureConnectionEnrollmentStatuses
                    .Activated,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.activated",
                "An activated Microsoft Azure connection must be disabled through connection governance rather than revoking its completed enrollment.");
        }

        if (
            string.Equals(
                enrollment.Status,
                ComplianceAzureConnectionEnrollmentStatuses
                    .Revoked,
                StringComparison.Ordinal))
        {
            return State(
                enrollment);
        }

        enrollment.Status =
            ComplianceAzureConnectionEnrollmentStatuses
                .Revoked;

        enrollment.IsCurrent =
            false;

        enrollment.RevokedAtUtc =
            DateTime.UtcNow;

        enrollment.ConcurrencyToken =
            Guid.NewGuid();

        db.Set<ArtimationAuditEvent>()
            .Add(
                new ArtimationAuditEvent
                {
                    EventType =
                        "artimation.connection.enrollment.revoked",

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
                            new
                            {
                                enrollment.Id,
                                enrollment.ConnectorType,
                                enrollment.ArtyInstanceId
                            },
                            JsonOptions),

                    OccurredAtUtc =
                        DateTime.UtcNow
                });

        await SaveAsync(
            db,
            cancellationToken);

        return State(
            enrollment);
    }

    private async Task<ResolvedMicrosoftIdentity>
        ResolveMicrosoftIdentityAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid? requestedSourceId,
            CancellationToken cancellationToken)
    {
        var sources =
            await _controlDb
                .Set<ApplicationUserSyncSource>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        (
                            !requestedSourceId.HasValue ||
                            value.Id ==
                                requestedSourceId.Value
                        ))
                .OrderBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var candidates =
            new List<
                (
                    ApplicationUserSyncSource Source,
                    ApplicationUserSyncSourceVersion Version
                )>();

        foreach (
            var source in sources)
        {
            var version =
                await _controlDb
                    .Set<
                        ApplicationUserSyncSourceVersion>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceId ==
                                source.Id &&
                            value.VersionNumber ==
                                source.CurrentVersionNumber &&
                            value.IsEnabled,
                        cancellationToken);

            if (version is not null)
            {
                candidates.Add(
                    (
                        source,
                        version
                    ));
            }
        }

        if (candidates.Count == 0)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.microsoft_source_required",
                "An enabled organization-specific Microsoft Enterprise Application source must be approved before Microsoft Azure can be onboarded.");
        }

        if (candidates.Count > 1)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.microsoft_source_ambiguous",
                "Multiple approved Microsoft Enterprise Application sources exist for this organization. A specific Microsoft source must be selected.");
        }

        var selected =
            candidates[0];

        if (
            selected.Source.IdentityProviderId ==
                Guid.Empty ||
            selected.Source.EnterpriseApplicationId ==
                Guid.Empty ||
            selected.Version.DirectoryTenantId ==
                Guid.Empty ||
            selected.Version.ServicePrincipalId ==
                Guid.Empty ||
            selected.Version.ConnectionId ==
                Guid.Empty ||
            selected.Version.ConnectionVersionId ==
                Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.microsoft_identity_incomplete",
                "The approved Microsoft Enterprise Application source is missing required tenant, application, service-principal, or connection identity.");
        }

        var sourceConnectionVersion =
            await db
                .Set<ArtimationConnectionVersion>()
                .AsNoTracking()
                .Include(
                    value =>
                        value.Connection)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            selected.Version
                                .ConnectionVersionId &&
                        value.ArtimationConnectionId ==
                            selected.Version.ConnectionId,
                    cancellationToken);

        if (
            sourceConnectionVersion is null ||
            sourceConnectionVersion.Connection is null ||
            sourceConnectionVersion.Connection
                .TargetOrganizationId !=
                    targetOrganizationId ||
            !string.Equals(
                sourceConnectionVersion.Connection.Status,
                "Active",
                StringComparison.Ordinal) ||
            sourceConnectionVersion.Connection
                .CurrentPublishedVersionNumber !=
                    sourceConnectionVersion.VersionNumber ||
            !string.Equals(
                sourceConnectionVersion.Connection.ServiceType,
                MicrosoftGraphServiceType,
                StringComparison.Ordinal) ||
            !string.Equals(
                sourceConnectionVersion.AuthenticationMode,
                ComplianceMicrosoftRuntimeRules
                    .ApplicationOAuthAuthenticationMode,
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(
                sourceConnectionVersion
                    .CredentialReference) ||
            !sourceConnectionVersion
                .CredentialReference
                .Trim()
                .StartsWith(
                    "secretref:",
                    StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.microsoft_connection_invalid",
                "The existing organization-specific Microsoft connection is not current, active, app-only, or backed by an opaque credential reference.");
        }

        var metadata =
            ParseMicrosoftMetadata(
                sourceConnectionVersion
                    .MetadataJson);

        if (
            metadata.DirectoryTenantId ==
                Guid.Empty ||
            metadata.ClientId ==
                Guid.Empty ||
            metadata.DirectoryTenantId !=
                selected.Version.DirectoryTenantId)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.microsoft_metadata_mismatch",
                "The existing Microsoft Artimation connection does not match the approved organization-specific Microsoft tenant.");
        }

        string normalizedCloud;

        try
        {
            normalizedCloud =
                ComplianceMicrosoftRuntimeRules
                    .ResolveCloud(
                        sourceConnectionVersion
                            .CloudEnvironment)
                    .CloudEnvironment;
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.enrollment.cloud_unsupported",
                exception.Message);
        }

        return new(
            selected.Source.IdentityProviderId,
            selected.Source.EnterpriseApplicationId,
            selected.Version.DirectoryTenantId,
            metadata.ClientId,
            selected.Version.ServicePrincipalId,
            selected.Version.ConnectionId,
            selected.Version.ConnectionVersionId,
            normalizedCloud);
    }

    private static async Task
        RecordValidatedTokenFailureAsync(
            TenantDbContext db,
            ComplianceAzureConnectionEnrollment
                enrollment,
            string failureCode,
            DateTime now,
            CancellationToken cancellationToken)
    {
        enrollment.FailedCompletionAttempts =
            checked(
                enrollment.FailedCompletionAttempts +
                1);

        enrollment.LastFailureAtUtc =
            now;

        enrollment.LastFailureCode =
            failureCode;

        if (
            enrollment.FailedCompletionAttempts >=
                ComplianceAzureConnectionEnrollmentRules
                    .MaximumValidatedCompletionFailures)
        {
            enrollment.Status =
                ComplianceAzureConnectionEnrollmentStatuses
                    .Revoked;

            enrollment.IsCurrent =
                false;

            enrollment.RevokedAtUtc =
                now;
        }

        enrollment.ConcurrencyToken =
            Guid.NewGuid();

        db.Set<ArtimationAuditEvent>()
            .Add(
                new ArtimationAuditEvent
                {
                    EventType =
                        "artimation.connection.enrollment.completion_rejected",

                    UserId =
                        enrollment.IssuedByUserId,

                    ActorOrganizationId =
                        enrollment.ActorOrganizationId,

                    TargetOrganizationId =
                        enrollment.TargetOrganizationId,

                    AccessPath =
                        enrollment.AccessPath,

                    Designation =
                        enrollment.Designation,

                    AccessGrantId =
                        enrollment.AccessGrantId,

                    MetadataJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                enrollment.Id,
                                failureCode,
                                enrollment
                                    .FailedCompletionAttempts,
                                AutoRevoked =
                                    !enrollment.IsCurrent
                            },
                            JsonOptions),

                    OccurredAtUtc =
                        now
                });

        await SaveAsync(
            db,
            cancellationToken);
    }

    private static void AddAudit(
        TenantDbContext db,
        ComplianceAzureConnectionEnrollment
            enrollment,
        string eventType,
        object metadata)
    {
        db.Set<ArtimationAuditEvent>()
            .Add(
                new ArtimationAuditEvent
                {
                    EventType =
                        eventType,

                    UserId =
                        enrollment.IssuedByUserId,

                    ActorOrganizationId =
                        enrollment.ActorOrganizationId,

                    TargetOrganizationId =
                        enrollment.TargetOrganizationId,

                    AccessPath =
                        enrollment.AccessPath,

                    Designation =
                        enrollment.Designation,

                    AccessGrantId =
                        enrollment.AccessGrantId,

                    MetadataJson =
                        JsonSerializer.Serialize(
                            metadata,
                            JsonOptions),

                    OccurredAtUtc =
                        DateTime.UtcNow
                });
    }

    private static
        ComplianceAzureConnectionEnrollmentState
        State(
            ComplianceAzureConnectionEnrollment
                enrollment)
    {
        var actions =
            JsonSerializer.Deserialize<string[]>(
                enrollment.RequiredActionsJson,
                JsonOptions) ??
            [];

        var subscriptionIds =
            JsonSerializer.Deserialize<Guid[]>(
                enrollment.SelectedSubscriptionIdsJson,
                JsonOptions) ??
            [];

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
            subscriptionIds,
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

    /*
     * STEP240RE2R2_AZURE_SOURCE_CATALOG_FAIL_CLOSED
     *
     * The source catalog and package issuer share the same canonical
     * eligibility authority. Persisted connection metadata that cannot
     * be interpreted as Microsoft identity data is an ineligible source,
     * not an unhandled server failure. The catalog can therefore omit it
     * while direct package issuance returns the governed domain failure.
     */
    private static (
        Guid DirectoryTenantId,
        Guid ClientId)
        ParseMicrosoftMetadata(
            string metadataJson)
    {
        try
        {
            var metadata =
                ComplianceMicrosoftConnectionTenantService
                    .ParseMetadata(
                        metadataJson);

            return (
                metadata.DirectoryTenantId,
                metadata.ClientId);
        }
        catch (JsonException)
        {
            throw InvalidMicrosoftMetadata();
        }
        catch (FormatException)
        {
            throw InvalidMicrosoftMetadata();
        }
        catch (InvalidOperationException)
        {
            throw InvalidMicrosoftMetadata();
        }
        catch (ArgumentException)
        {
            throw InvalidMicrosoftMetadata();
        }
    }

    private static
        ComplianceAzureConnectionEnrollmentException
        InvalidMicrosoftMetadata() =>
            Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.enrollment.microsoft_metadata_invalid",
                "The existing Microsoft Artimation connection contains invalid Microsoft tenant or application identity metadata.");
    private static string[]
        NormalizeActions(
            IReadOnlyCollection<string>?
                permissions)
    {
        return (
            permissions ??
            Array.Empty<string>()
        )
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
    }

    private static Guid[]
        NormalizeSubscriptionIds(
            IReadOnlyCollection<Guid>?
                subscriptionIds)
    {
        var normalized =
            (
                subscriptionIds ??
                Array.Empty<Guid>()
            )
            .Where(
                value =>
                    value != Guid.Empty)
            .Distinct()
            .OrderBy(
                value =>
                    value)
            .ToArray();

        if (
            normalized.Length >
            ComplianceAzureConnectionEnrollmentRules
                .MaximumSubscriptions)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.enrollment.subscription_limit_exceeded",
                "The Azure onboarding enrollment exceeds the supported subscription limit.");
        }

        return normalized;
    }
    private static void ValidateIssuer(
        IssueComplianceAzureConnectionEnrollmentCommand
            command)
    {
        if (
            command.TargetOrganizationId ==
                Guid.Empty ||
            command.ActorOrganizationId ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                command.AccessPath))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.enrollment.issue_context_invalid",
                "Azure onboarding requires a valid Target Organization and actor security context.");
        }
    }

    private static void ValidateRevoker(
        RevokeComplianceAzureConnectionEnrollmentCommand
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
                "compliance.azure.enrollment.revoke_context_invalid",
                "Azure onboarding revoke requires a valid Target Organization, enrollment, and actor security context.");
        }
    }

    private static DateTime
        NormalizePersistenceTimestamp(
            DateTime value)
    {
        const long ticksPerMicrosecond =
            10;

        var utc =
            NormalizeUtc(
                value);

        return new DateTime(
            utc.Ticks -
                (utc.Ticks %
                    ticksPerMicrosecond),
            DateTimeKind.Utc);
    }

    private static bool
        MatchesPersistenceTimestamp(
            DateTime signedValue,
            DateTime persistedValue)
    {
        const long ticksPerMicrosecond =
            10;

        var signedUtc =
            NormalizeUtc(
                signedValue);

        var persistedUtc =
            NormalizeUtc(
                persistedValue);

        var deltaTicks =
            Math.Abs(
                signedUtc.Ticks -
                persistedUtc.Ticks);

        return deltaTicks <
            ticksPerMicrosecond;
    }

    private static DateTime
        NormalizeUtc(
            DateTime value)
    {
        return
            value.Kind switch
            {
                DateTimeKind.Utc =>
                    value,

                DateTimeKind.Local =>
                    value.ToUniversalTime(),

                _ =>
                    DateTime.SpecifyKind(
                        value,
                        DateTimeKind.Utc)
            };
    }

    private static string CreateEnrollmentToken()
    {
        var bytes =
            RandomNumberGenerator.GetBytes(
                32);

        return Convert
            .ToBase64String(
                bytes)
            .TrimEnd('=')
            .Replace(
                '+',
                '-')
            .Replace(
                '/',
                '_');
    }

    private static bool TokenMatches(
        string candidate,
        string expectedSha256)
    {
        if (
            string.IsNullOrWhiteSpace(
                candidate) ||
            candidate.Length >
                512 ||
            expectedSha256.Length !=
                64)
        {
            return false;
        }

        try
        {
            var expected =
                Convert.FromHexString(
                    expectedSha256);

            var actual =
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        candidate.Trim()));

            return CryptographicOperations
                .FixedTimeEquals(
                    expected,
                    actual);
        }
        catch (
            FormatException)
        {
            return false;
        }
    }

    private static string ComputeSha256(
        string value)
    {
        return Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        value)))
            .ToLowerInvariant();
    }

    private static string ComputeFingerprint(
        object value)
    {
        return ComputeSha256(
            JsonSerializer.Serialize(
                value,
                JsonOptions));
    }

    private static string BuildCompletionUri(
        Uri publicBaseUri,
        Guid organizationId,
        Guid enrollmentId)
    {
        var root =
            publicBaseUri
                .AbsoluteUri
                .TrimEnd('/');

        return
            $"{root}/api/organizations/{organizationId:D}/compliance-operations/connections/azure/enrollments/{enrollmentId:D}/complete";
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
            throw new
                ComplianceAzureConnectionEnrollmentException(
                    StatusCodes.Status409Conflict,
                    "compliance.azure.enrollment.concurrency",
                    "Microsoft Azure onboarding state changed concurrently.");
        }
        catch (
            DbUpdateException)
        {
            throw new
                ComplianceAzureConnectionEnrollmentException(
                    StatusCodes.Status409Conflict,
                    "compliance.azure.enrollment.persistence_conflict",
                    "Microsoft Azure onboarding state conflicts with an existing enrollment.");
        }
    }

    private static
        ComplianceAzureConnectionEnrollmentException
        NotFound() =>
            Failure(
                StatusCodes.Status404NotFound,
                "compliance.azure.enrollment.not_found",
                "Microsoft Azure onboarding enrollment was not found.");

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

    private sealed record ResolvedMicrosoftIdentity(
        Guid IdentityProviderId,
        Guid EnterpriseApplicationId,
        Guid DirectoryTenantId,
        Guid ClientId,
        Guid ServicePrincipalId,
        Guid SourceConnectionId,
        Guid SourceConnectionVersionId,
        string CloudEnvironment);
}