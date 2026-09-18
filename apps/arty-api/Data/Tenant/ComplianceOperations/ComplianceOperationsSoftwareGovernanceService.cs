using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record SetComplianceSoftwareProductGovernanceCommand(
    Guid TargetOrganizationId,
    Guid SoftwareProductId,
    Guid ExpectedConcurrencyToken,
    string GovernanceStatus,
    string? Reason);

public sealed record SetComplianceSoftwareVersionGovernanceCommand(
    Guid TargetOrganizationId,
    Guid SoftwareVersionId,
    Guid ExpectedConcurrencyToken,
    string GovernanceStatus,
    string? Reason);

public sealed record ComplianceSoftwareGovernanceResult(
    string GovernanceLevel,
    Guid SoftwareProductId,
    Guid? SoftwareVersionId,
    string GovernanceStatus,
    string? GovernanceReason,
    int Version,
    Guid ConcurrencyToken);

public sealed class ComplianceOperationsSoftwareGovernanceException
    : Exception
{
    public ComplianceOperationsSoftwareGovernanceException(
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

    public ComplianceOperationsSoftwareGovernanceException(
        int statusCode,
        string code,
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class ComplianceOperationsSoftwareGovernanceService
{
    private const int MaximumReasonLength =
        4000;

    private readonly ICurrentSecurityContext
        _securityContext;

    public ComplianceOperationsSoftwareGovernanceService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<ComplianceSoftwareGovernanceResult>
        SetProductGovernanceAsync(
            TenantDbContext db,
            SetComplianceSoftwareProductGovernanceCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        RequireIdentity(
            command.TargetOrganizationId,
            command.SoftwareProductId,
            "software.product.id.required",
            "A Software Product identifier is required.");

        var governanceStatus =
            NormalizeGovernanceStatus(
                command.GovernanceStatus);

        var permission =
            governanceStatus ==
            ComplianceOperationsSoftwareGovernanceStatuses
                .Unauthorized
                ? P.Software.MarkUnauthorized
                : P.Software.AuthorizeProduct;

        var current =
            await RequirePermissionAsync(
                command.TargetOrganizationId,
                permission,
                cancellationToken);

        var product =
            await db
                .Set<ComplianceSoftwareProduct>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.SoftwareProductId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken)
            ??
            throw NotFound(
                "software.product.not-found",
                "The Software Product was not found.");

        if (product.IsDeleted)
        {
            throw Conflict(
                "software.product.deleted",
                "Deleted Software Products cannot receive a new governance decision.");
        }

        RequireConcurrency(
            product.ConcurrencyToken,
            command.ExpectedConcurrencyToken,
            "software.product.concurrency.stale",
            "The Software Product changed since it was loaded. Reload before retrying.");

        var settings =
            await LoadSoftwareRulesAsync(
                db,
                command.TargetOrganizationId,
                cancellationToken);

        ValidateDecisionAgainstSettings(
            governanceStatus,
            isVersionLevel:
                false,
            settings);

        var reason =
            NormalizeReason(
                command.Reason,
                governanceStatus);

        if (
            string.Equals(
                product.GovernanceStatus,
                governanceStatus,
                StringComparison.Ordinal) &&
            string.Equals(
                product.GovernanceReason,
                reason,
                StringComparison.Ordinal))
        {
            return Project(
                product);
        }

        var previousStatus =
            product.GovernanceStatus;

        var previousReason =
            product.GovernanceReason;

        var now =
            DateTime.UtcNow;

        product.GovernanceStatus =
            governanceStatus;

        product.GovernanceReason =
            reason;

        product.Version =
            checked(
                product.Version + 1);

        product.ConcurrencyToken =
            Guid.NewGuid();

        var history =
            AddHistory(
                db,
                product.TargetOrganizationId,
                product.Id,
                softwareVersionId:
                    null,
                ComplianceOperationsSoftwareGovernanceLevels
                    .Product,
                previousStatus,
                governanceStatus,
                previousReason,
                reason,
                current,
                now);

        QueueAuthorizationChanged(
            db,
            history,
            ComplianceOperationsSourceObjectKinds
                .SoftwareProduct,
            product.Id,
            now);

        var unauthorizedAutomation =
            new ComplianceOperationsUnauthorizedSoftwareAutomationService();

        await unauthorizedAutomation
            .EvaluateProductWithConfigurationAsync(
                db,
                product.TargetOrganizationId,
                product.Id,
                settings,
                now,
                cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            product);
    }

    public async Task<ComplianceSoftwareGovernanceResult>
        SetVersionGovernanceAsync(
            TenantDbContext db,
            SetComplianceSoftwareVersionGovernanceCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        RequireIdentity(
            command.TargetOrganizationId,
            command.SoftwareVersionId,
            "software.version.id.required",
            "A Software Version identifier is required.");

        var governanceStatus =
            NormalizeGovernanceStatus(
                command.GovernanceStatus);

        var permission =
            governanceStatus ==
            ComplianceOperationsSoftwareGovernanceStatuses
                .Unauthorized
                ? P.Software.MarkUnauthorized
                : P.Software.AuthorizeVersion;

        var current =
            await RequirePermissionAsync(
                command.TargetOrganizationId,
                permission,
                cancellationToken);

        var version =
            await db
                .Set<ComplianceSoftwareVersion>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.SoftwareVersionId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken)
            ??
            throw NotFound(
                "software.version.not-found",
                "The Software Version was not found.");

        var product =
            await db
                .Set<ComplianceSoftwareProduct>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            version.ComplianceSoftwareProductId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken)
            ??
            throw Conflict(
                "software.version.product-invalid",
                "The Software Version does not reference a valid product in the target Organization.");

        if (
            version.IsDeleted ||
            product.IsDeleted)
        {
            throw Conflict(
                "software.version.deleted",
                "Deleted Software Versions or Versions of deleted Products cannot receive a new governance decision.");
        }

        RequireConcurrency(
            version.ConcurrencyToken,
            command.ExpectedConcurrencyToken,
            "software.version.concurrency.stale",
            "The Software Version changed since it was loaded. Reload before retrying.");

        var settings =
            await LoadSoftwareRulesAsync(
                db,
                command.TargetOrganizationId,
                cancellationToken);

        ValidateDecisionAgainstSettings(
            governanceStatus,
            isVersionLevel:
                true,
            settings);

        var reason =
            NormalizeReason(
                command.Reason,
                governanceStatus);

        if (
            string.Equals(
                version.GovernanceStatus,
                governanceStatus,
                StringComparison.Ordinal) &&
            string.Equals(
                version.GovernanceReason,
                reason,
                StringComparison.Ordinal))
        {
            return Project(
                version);
        }

        var previousStatus =
            version.GovernanceStatus;

        var previousReason =
            version.GovernanceReason;

        var now =
            DateTime.UtcNow;

        version.GovernanceStatus =
            governanceStatus;

        version.GovernanceReason =
            reason;

        version.Version =
            checked(
                version.Version + 1);

        version.ConcurrencyToken =
            Guid.NewGuid();

        var history =
            AddHistory(
                db,
                version.TargetOrganizationId,
                product.Id,
                version.Id,
                ComplianceOperationsSoftwareGovernanceLevels
                    .Version,
                previousStatus,
                governanceStatus,
                previousReason,
                reason,
                current,
                now);

        QueueAuthorizationChanged(
            db,
            history,
            ComplianceOperationsSourceObjectKinds
                .SoftwareVersion,
            version.Id,
            now);

        var unauthorizedAutomation =
            new ComplianceOperationsUnauthorizedSoftwareAutomationService();

        await unauthorizedAutomation
            .EvaluateVersionWithConfigurationAsync(
                db,
                version.TargetOrganizationId,
                version.Id,
                settings,
                now,
                cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            version);
    }

    private async Task<ActiveSecurityContext>
        RequirePermissionAsync(
            Guid targetOrganizationId,
            string permission,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        var target =
            new ComplianceOperationsTarget(
                ComplianceOperationsTarget.Organization,
                targetOrganizationId);

        if (
            current is null ||
            !ComplianceOperationsTargetPolicy.CanUse(
                current,
                target,
                current.Permissions))
        {
            throw Forbidden(
                "software.security.target-denied",
                "The active security context is not authorized for this Software governance operation.");
        }

        var definition =
            ComplianceOperationsPermissionCatalog.Find(
                permission);

        if (
            definition is null ||
            definition.RequiredPermissions.Any(
                required =>
                    !current.Permissions.Contains(
                        required)))
        {
            throw Forbidden(
                "software.security.permission-denied",
                "The active security context does not satisfy the required Software governance permissions.");
        }

        return current;
    }

    private static async Task<
        ComplianceSoftwareRulesConfiguration>
        LoadSoftwareRulesAsync(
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
                                .SoftwareRules,
                    cancellationToken);

        var configurationJson =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    ComplianceOperationsSettingsSectionKeys
                        .SoftwareRules);

        try
        {
            using var document =
                JsonDocument.Parse(
                    configurationJson);

            var normalized =
                ComplianceOperationsSettingsSchema
                    .Normalize(
                        ComplianceOperationsSettingsSectionKeys
                            .SoftwareRules,
                        document.RootElement);

            return JsonSerializer.Deserialize<
                       ComplianceSoftwareRulesConfiguration>(
                           normalized.ConfigurationJson,
                           ComplianceOperationsSettingsDefaults
                               .JsonOptions)
                   ??
                   throw new JsonException(
                       "Software Rules settings were empty.");
        }
        catch (
            Exception exception)
            when (
                exception is JsonException or
                ComplianceOperationsSettingsValidationException)
        {
            throw new
                ComplianceOperationsSoftwareGovernanceException(
                    StatusCodes.Status409Conflict,
                    "software.settings.invalid",
                    "Software governance cannot continue because the effective Software Rules settings are invalid.",
                    exception);
        }
    }

    private static void ValidateDecisionAgainstSettings(
        string governanceStatus,
        bool isVersionLevel,
        ComplianceSoftwareRulesConfiguration settings)
    {
        if (
            isVersionLevel &&
            !settings.VersionLevelApprovalEnabled)
        {
            throw Conflict(
                "software.version-approval.disabled",
                "Version-level Software governance is disabled by the effective Software Rules settings.");
        }

        if (
            governanceStatus ==
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Exception &&
            !settings.AllowExceptions)
        {
            throw Conflict(
                "software.exception.disabled",
                "Software exceptions are disabled by the effective Software Rules settings.");
        }
    }

    private static string NormalizeGovernanceStatus(
        string? value)
    {
        var normalized =
            value?.Trim();

        var supportedInteractiveStatuses =
            new[]
            {
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Authorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Exception
            };

        var canonical =
            supportedInteractiveStatuses
                .FirstOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            normalized,
                            StringComparison.OrdinalIgnoreCase));

        return canonical
            ??
            throw Validation(
                "software.governance.status-invalid",
                "Interactive Software governance must be Authorized, Unauthorized, or Exception.");
    }

    private static string? NormalizeReason(
        string? value,
        string governanceStatus)
    {
        var reason =
            string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();

        if (
            reason is not null &&
            reason.Length >
                MaximumReasonLength)
        {
            throw Validation(
                "software.governance.reason-too-long",
                $"Software governance reason cannot exceed {MaximumReasonLength} characters.");
        }

        if (
            governanceStatus is
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized or
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Exception &&
            reason is null)
        {
            throw Validation(
                "software.governance.reason-required",
                "Unauthorized and Exception Software governance decisions require a reason.");
        }

        return reason;
    }

    private static ComplianceSoftwareGovernanceHistory AddHistory(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid softwareProductId,
        Guid? softwareVersionId,
        string governanceLevel,
        string previousStatus,
        string governanceStatus,
        string? previousReason,
        string? governanceReason,
        ActiveSecurityContext current,
        DateTime occurredAtUtc)
    {
        var history =
            new ComplianceSoftwareGovernanceHistory
            {
                TargetOrganizationId =
                    targetOrganizationId,

                ComplianceSoftwareProductId =
                    softwareProductId,

                ComplianceSoftwareVersionId =
                    softwareVersionId,

                GovernanceLevel =
                    governanceLevel,

                PreviousGovernanceStatus =
                    previousStatus,

                GovernanceStatus =
                    governanceStatus,

                PreviousGovernanceReason =
                    previousReason,

                GovernanceReason =
                    governanceReason,

                ChangedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath
                        .ToString(),

                Designation =
                    current.Designation?
                        .ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                OccurredAtUtc =
                    occurredAtUtc
            };

        db.Set<ComplianceSoftwareGovernanceHistory>()
            .Add(
                history);

        return history;
    }

    private static void QueueAuthorizationChanged(
        TenantDbContext db,
        ComplianceSoftwareGovernanceHistory history,
        string subjectObjectKind,
        Guid subjectObjectId,
        DateTime detectedAtUtc)
    {
        const string changeType =
            "software.authorization-changed";

        var beforeSnapshotJson =
            JsonSerializer.Serialize(
                new
                {
                    history.GovernanceLevel,
                    history.ComplianceSoftwareProductId,
                    history.ComplianceSoftwareVersionId,
                    governanceStatus =
                        history.PreviousGovernanceStatus,
                    governanceReason =
                        history.PreviousGovernanceReason
                });

        var afterSnapshotJson =
            JsonSerializer.Serialize(
                new
                {
                    history.GovernanceLevel,
                    history.ComplianceSoftwareProductId,
                    history.ComplianceSoftwareVersionId,
                    governanceStatus =
                        history.GovernanceStatus,
                    governanceReason =
                        history.GovernanceReason
                });

        var idempotencyKey =
            ComplianceOperationsGovernanceChangeContracts
                .BuildIdempotencyKey(
                    history.Id,
                    changeType);

        if (
            db.Set<ComplianceNormalizedChange>()
                .Local
                .Any(
                    value =>
                        value.TargetOrganizationId ==
                            history.TargetOrganizationId &&
                        value.IdempotencyKey ==
                            idempotencyKey))
        {
            return;
        }

        db.Set<ComplianceNormalizedChange>()
            .Add(
                new ComplianceNormalizedChange
                {
                    TargetOrganizationId =
                        history.TargetOrganizationId,

                    IdempotencyKey =
                        idempotencyKey,

                    ChangeType =
                        changeType,

                    CategoryKey =
                        ComplianceOperationsChangeCategories
                            .Software,

                    SubjectObjectKind =
                        subjectObjectKind,

                    SubjectObjectId =
                        subjectObjectId,

                    AutomationConditionId =
                        null,

                    SoftwareGovernanceHistoryId =
                        history.Id,

                    SourceKey =
                        ComplianceOperationsGovernanceChangeContracts
                            .SourceKey,

                    SourceAuthorityKey =
                        ComplianceOperationsGovernanceChangeContracts
                            .SourceAuthorityKey,

                    SourceBindingId =
                        null,

                    BeforeObservationId =
                        null,

                    TriggerObservationId =
                        null,

                    BeforeSnapshotJson =
                        beforeSnapshotJson,

                    AfterSnapshotJson =
                        afterSnapshotJson,

                    TransitionFingerprint =
                        ComplianceOperationsGovernanceChangeContracts
                            .ComputeTransitionFingerprint(
                                history.Id,
                                subjectObjectId,
                                changeType,
                                beforeSnapshotJson,
                                afterSnapshotJson),

                    DetectedAtUtc =
                        detectedAtUtc,

                    ProcessingState =
                        ComplianceOperationsNormalizedChangeStates
                            .Pending,

                    ProcessingFailureCode =
                        null,

                    ProcessedAtUtc =
                        null,

                    ConcurrencyToken =
                        Guid.NewGuid(),

                    CreatedAtUtc =
                        detectedAtUtc
                });
    }

    private static void RequireIdentity(
        Guid targetOrganizationId,
        Guid objectId,
        string objectCode,
        string objectMessage)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "software.target.required",
                "A target Organization is required.");
        }

        if (objectId == Guid.Empty)
        {
            throw Validation(
                objectCode,
                objectMessage);
        }
    }

    private static void RequireConcurrency(
        Guid actualConcurrencyToken,
        Guid expectedConcurrencyToken,
        string code,
        string message)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            actualConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                code,
                message);
        }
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
            DbUpdateConcurrencyException
                exception)
        {
            throw new
                ComplianceOperationsSoftwareGovernanceException(
                    StatusCodes.Status409Conflict,
                    "software.concurrency.conflict",
                    "The Software governance record changed during the operation. Reload before retrying.",
                    exception);
        }
    }

    private static ComplianceSoftwareGovernanceResult Project(
        ComplianceSoftwareProduct product) =>
        new(
            ComplianceOperationsSoftwareGovernanceLevels
                .Product,
            product.Id,
            null,
            product.GovernanceStatus,
            product.GovernanceReason,
            product.Version,
            product.ConcurrencyToken);

    private static ComplianceSoftwareGovernanceResult Project(
        ComplianceSoftwareVersion version) =>
        new(
            ComplianceOperationsSoftwareGovernanceLevels
                .Version,
            version.ComplianceSoftwareProductId,
            version.Id,
            version.GovernanceStatus,
            version.GovernanceReason,
            version.Version,
            version.ConcurrencyToken);

    private static
        ComplianceOperationsSoftwareGovernanceException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        ComplianceOperationsSoftwareGovernanceException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static
        ComplianceOperationsSoftwareGovernanceException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private static
        ComplianceOperationsSoftwareGovernanceException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);
}