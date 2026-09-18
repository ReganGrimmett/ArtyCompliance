using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Findings;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    ComplianceOperationsUnauthorizedSoftwareAutomationResult(
        int Examined,
        int Activated,
        int EvidenceUpdated,
        int Resolved,
        int FindingsCreated,
        int FindingLinksCreated,
        int AssignmentsUpdated,
        int ChangesQueued)
{
    public static
        ComplianceOperationsUnauthorizedSoftwareAutomationResult
        Empty { get; } =
        new(
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0);

    public ComplianceOperationsUnauthorizedSoftwareAutomationResult
        Add(
            ComplianceOperationsUnauthorizedSoftwareAutomationResult
                other) =>
        new(
            Examined + other.Examined,
            Activated + other.Activated,
            EvidenceUpdated + other.EvidenceUpdated,
            Resolved + other.Resolved,
            FindingsCreated + other.FindingsCreated,
            FindingLinksCreated + other.FindingLinksCreated,
            AssignmentsUpdated + other.AssignmentsUpdated,
            ChangesQueued + other.ChangesQueued);
}

public static class
    ComplianceOperationsUnauthorizedSoftwareRules
{
    public const string ChangeType =
        "software.unauthorized-detected";

    private const string ConditionPrefix =
        "software.unauthorized-installation:";

    public static string BuildConditionKey(
        Guid softwareInstallationId)
    {
        if (softwareInstallationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(softwareInstallationId));
        }

        return
            ConditionPrefix +
            softwareInstallationId.ToString("N");
    }

    public static string ComputeEvidenceFingerprint(
        string detailsJson)
    {
        ArgumentNullException.ThrowIfNull(
            detailsJson);

        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        detailsJson)))
            .ToLowerInvariant();
    }
}

public sealed class
    ComplianceOperationsUnauthorizedSoftwareAutomationService
{
    private const string SoftwareRulesDisplayName =
        "Software Rules";

    private const string ResponsibilitiesDisplayName =
        "Responsibilities";

    private readonly
        ComplianceOperationsAutomationFindingService
        _findingService;

    public ComplianceOperationsUnauthorizedSoftwareAutomationService(
        ComplianceOperationsAutomationFindingService?
            findingService = null)
    {
        _findingService =
            findingService ??
            new ComplianceOperationsAutomationFindingService();
    }

    public async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateTargetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        var configuration =
            await LoadSoftwareRulesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        var responsibilities =
            await LoadResponsibilitiesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateTargetWithConfigurationAsync(
            db,
            targetOrganizationId,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    public async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateInstallationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid softwareInstallationId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        var configuration =
            await LoadSoftwareRulesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        var responsibilities =
            await LoadResponsibilitiesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateInstallationWithConfigurationAsync(
            db,
            targetOrganizationId,
            softwareInstallationId,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    public async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateDeviceAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid deviceId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        var configuration =
            await LoadSoftwareRulesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        var responsibilities =
            await LoadResponsibilitiesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateDeviceWithConfigurationAsync(
            db,
            targetOrganizationId,
            deviceId,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    public async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateProductAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid softwareProductId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        var configuration =
            await LoadSoftwareRulesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        var responsibilities =
            await LoadResponsibilitiesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateProductWithConfigurationAsync(
            db,
            targetOrganizationId,
            softwareProductId,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    public async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateVersionAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid softwareVersionId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        var configuration =
            await LoadSoftwareRulesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        var responsibilities =
            await LoadResponsibilitiesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateVersionWithConfigurationAsync(
            db,
            targetOrganizationId,
            softwareVersionId,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateTargetWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceSoftwareRulesConfiguration configuration,
            ComplianceResponsibilitiesConfiguration responsibilities,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ValidateCommon(
            db,
            targetOrganizationId,
            configuration,
            responsibilities,
            evaluatedAtUtc);

        var installationIds =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        return await EvaluateSetAsync(
            db,
            targetOrganizationId,
            installationIds,
            resolveOrphans:
                true,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateInstallationWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid softwareInstallationId,
            ComplianceSoftwareRulesConfiguration configuration,
            ComplianceResponsibilitiesConfiguration responsibilities,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            softwareInstallationId,
            nameof(softwareInstallationId));

        return await EvaluateSetAsync(
            db,
            targetOrganizationId,
            [softwareInstallationId],
            resolveOrphans:
                false,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateDeviceWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid deviceId,
            ComplianceSoftwareRulesConfiguration configuration,
            ComplianceResponsibilitiesConfiguration responsibilities,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            deviceId,
            nameof(deviceId));

        var installationIds =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceDeviceId ==
                            deviceId)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        return await EvaluateSetAsync(
            db,
            targetOrganizationId,
            installationIds,
            resolveOrphans:
                false,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateProductWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid softwareProductId,
            ComplianceSoftwareRulesConfiguration configuration,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        var responsibilities =
            await LoadResponsibilitiesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateProductWithConfigurationAsync(
            db,
            targetOrganizationId,
            softwareProductId,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateProductWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid softwareProductId,
            ComplianceSoftwareRulesConfiguration configuration,
            ComplianceResponsibilitiesConfiguration responsibilities,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            softwareProductId,
            nameof(softwareProductId));

        var installationIds =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceSoftwareProductId ==
                            softwareProductId)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        return await EvaluateSetAsync(
            db,
            targetOrganizationId,
            installationIds,
            resolveOrphans:
                false,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateVersionWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid softwareVersionId,
            ComplianceSoftwareRulesConfiguration configuration,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        var responsibilities =
            await LoadResponsibilitiesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateVersionWithConfigurationAsync(
            db,
            targetOrganizationId,
            softwareVersionId,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateVersionWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid softwareVersionId,
            ComplianceSoftwareRulesConfiguration configuration,
            ComplianceResponsibilitiesConfiguration responsibilities,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            softwareVersionId,
            nameof(softwareVersionId));

        var installationIds =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceSoftwareVersionId ==
                            softwareVersionId)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        return await EvaluateSetAsync(
            db,
            targetOrganizationId,
            installationIds,
            resolveOrphans:
                false,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    private async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateSetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyCollection<Guid> requestedInstallationIds,
            bool resolveOrphans,
            ComplianceSoftwareRulesConfiguration configuration,
            ComplianceResponsibilitiesConfiguration responsibilities,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        ValidateCommon(
            db,
            targetOrganizationId,
            configuration,
            responsibilities,
            evaluatedAtUtc);

        var requestedIds =
            requestedInstallationIds
                .Where(
                    value =>
                        value != Guid.Empty)
                .Distinct()
                .ToArray();

        var installations =
            requestedIds.Length == 0
                ? Array.Empty<ComplianceSoftwareInstallation>()
                : await db
                    .Set<ComplianceSoftwareInstallation>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            requestedIds.Contains(
                                value.Id))
                    .OrderBy(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

        var requestedKeys =
            requestedIds
                .Select(
                    ComplianceOperationsUnauthorizedSoftwareRules
                        .BuildConditionKey)
                .ToArray();

        var conditionQuery =
            db.Set<ComplianceAutomationCondition>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.RuleKey ==
                            ComplianceOperationsAutomationRuleKeys
                                .SoftwareUnauthorizedInstallation &&
                        value.SubjectKind ==
                            ComplianceOperationsAutomationSubjectKinds
                                .SoftwareInstallation);

        var conditions =
            resolveOrphans
                ? await conditionQuery
                    .ToListAsync(
                        cancellationToken)
                : requestedKeys.Length == 0
                    ? []
                    : await conditionQuery
                        .Where(
                            value =>
                                requestedKeys.Contains(
                                    value.ConditionKey))
                        .ToListAsync(
                            cancellationToken);

        var result =
            ComplianceOperationsUnauthorizedSoftwareAutomationResult
                .Empty;

        var installationIds =
            installations
                .Select(
                    value =>
                        value.Id)
                .ToHashSet();

        foreach (
            var condition
            in conditions.Where(
                value =>
                    IsActive(
                        value) &&
                    !installationIds.Contains(
                        value.SubjectObjectId)))
        {
            ResolveCondition(
                db,
                condition,
                "CanonicalSoftwareInstallationNoLongerExists",
                condition.LastEvidenceFingerprint,
                condition.LastDetailsJson,
                evaluatedAtUtc);

            result =
                result.Add(
                    new(
                        0,
                        0,
                        0,
                        1,
                        0,
                        0,
                        0,
                        0));
        }

        if (installations.Length == 0)
        {
            return result;
        }

        var deviceIds =
            installations
                .Select(
                    value =>
                        value.ComplianceDeviceId)
                .Distinct()
                .ToArray();

        var productIds =
            installations
                .Select(
                    value =>
                        value.ComplianceSoftwareProductId)
                .Distinct()
                .ToArray();

        var versionIds =
            installations
                .Where(
                    value =>
                        value.ComplianceSoftwareVersionId
                            .HasValue)
                .Select(
                    value =>
                        value.ComplianceSoftwareVersionId!
                            .Value)
                .Distinct()
                .ToArray();

        var devices =
            await db
                .Set<ComplianceDevice>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        deviceIds.Contains(
                            value.Id))
                .ToDictionaryAsync(
                    value =>
                        value.Id,
                    cancellationToken);

        var products =
            await db
                .Set<ComplianceSoftwareProduct>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        productIds.Contains(
                            value.Id))
                .ToDictionaryAsync(
                    value =>
                        value.Id,
                    cancellationToken);

        var versions =
            versionIds.Length == 0
                ? new Dictionary<
                    Guid,
                    ComplianceSoftwareVersion>()
                : await db
                    .Set<ComplianceSoftwareVersion>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            versionIds.Contains(
                                value.Id))
                    .ToDictionaryAsync(
                        value =>
                            value.Id,
                        cancellationToken);

        var conditionsByKey =
            conditions.ToDictionary(
                value =>
                    value.ConditionKey,
                StringComparer.Ordinal);

        foreach (var installation in installations)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            devices.TryGetValue(
                installation.ComplianceDeviceId,
                out var device);

            products.TryGetValue(
                installation.ComplianceSoftwareProductId,
                out var product);

            ComplianceSoftwareVersion? version =
                null;

            if (
                installation.ComplianceSoftwareVersionId
                    .HasValue)
            {
                versions.TryGetValue(
                    installation
                        .ComplianceSoftwareVersionId
                        .Value,
                    out version);
            }

            if (installation.IsCurrent)
            {
                if (device is null)
                {
                    throw new InvalidOperationException(
                        $"Current Software Installation '{installation.Id:D}' references a missing target-scoped Device.");
                }

                if (product is null)
                {
                    throw new InvalidOperationException(
                        $"Current Software Installation '{installation.Id:D}' references a missing target-scoped Software Product.");
                }

                if (
                    installation.ComplianceSoftwareVersionId
                        .HasValue &&
                    version is null)
                {
                    throw new InvalidOperationException(
                        $"Current Software Installation '{installation.Id:D}' references a missing target-scoped Software Version.");
                }

                if (
                    version is not null &&
                    version.ComplianceSoftwareProductId !=
                        product.Id)
                {
                    throw new InvalidOperationException(
                        $"Current Software Installation '{installation.Id:D}' has mismatched Product/Version lineage.");
                }
            }

            var conditionKey =
                ComplianceOperationsUnauthorizedSoftwareRules
                    .BuildConditionKey(
                        installation.Id);

            conditionsByKey.TryGetValue(
                conditionKey,
                out var condition);

            result =
                result.Add(
                    await EvaluateLoadedInstallationAsync(
                        db,
                        targetOrganizationId,
                        installation,
                        device,
                        product,
                        version,
                        condition,
                        configuration,
                        responsibilities,
                        evaluatedAtUtc,
                        cancellationToken));
        }

        return result;
    }

    private async Task<
        ComplianceOperationsUnauthorizedSoftwareAutomationResult>
        EvaluateLoadedInstallationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceSoftwareInstallation installation,
            ComplianceDevice? device,
            ComplianceSoftwareProduct? product,
            ComplianceSoftwareVersion? version,
            ComplianceAutomationCondition? condition,
            ComplianceSoftwareRulesConfiguration configuration,
            ComplianceResponsibilitiesConfiguration responsibilities,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        var productUnauthorized =
            installation.IsCurrent &&
            device is not null &&
            !device.IsDeleted &&
            product is not null &&
            !product.IsDeleted &&
            string.Equals(
                product.GovernanceStatus,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                StringComparison.Ordinal);

        var versionUnauthorized =
            installation.IsCurrent &&
            device is not null &&
            !device.IsDeleted &&
            product is not null &&
            !product.IsDeleted &&
            configuration.VersionLevelApprovalEnabled &&
            version is not null &&
            !version.IsDeleted &&
            string.Equals(
                version.GovernanceStatus,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                StringComparison.Ordinal);

        var effectiveUnauthorized =
            productUnauthorized ||
            versionUnauthorized;

        var basis =
            productUnauthorized &&
            versionUnauthorized
                ? "ProductAndVersion"
                : productUnauthorized
                    ? "Product"
                    : versionUnauthorized
                        ? "Version"
                        : "None";

        var detailsJson =
            JsonSerializer.Serialize(
                new
                {
                    installationId =
                        installation.Id,

                    installation.IsCurrent,

                    installation.ComplianceDeviceId,

                    deviceDisplayName =
                        device?.DisplayName,

                    deviceDeleted =
                        device?.IsDeleted,

                    installation.ComplianceSoftwareProductId,

                    productDisplayName =
                        product?.DisplayName,

                    productGovernanceStatus =
                        product?.GovernanceStatus,

                    productGovernanceReason =
                        product?.GovernanceReason,

                    productDeleted =
                        product?.IsDeleted,

                    softwareVersionId =
                        installation.ComplianceSoftwareVersionId,

                    versionDisplay =
                        version?.DisplayVersion,

                    versionGovernanceStatus =
                        version?.GovernanceStatus,

                    versionGovernanceReason =
                        version?.GovernanceReason,

                    versionDeleted =
                        version?.IsDeleted,

                    configuration.VersionLevelApprovalEnabled,

                    effectiveUnauthorized,

                    unauthorizedBasis =
                        basis
                },
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        var fingerprint =
            ComplianceOperationsUnauthorizedSoftwareRules
                .ComputeEvidenceFingerprint(
                    detailsJson);

        if (!effectiveUnauthorized)
        {
            if (
                condition is not null &&
                IsActive(
                    condition))
            {
                ResolveCondition(
                    db,
                    condition,
                    ResolveReason(
                        installation,
                        device,
                        product,
                        version,
                        configuration),
                    fingerprint,
                    detailsJson,
                    evaluatedAtUtc);

                return new(
                    1,
                    0,
                    0,
                    1,
                    0,
                    0,
                    0,
                    0);
            }

            return new(
                1,
                0,
                0,
                0,
                0,
                0,
                0,
                0);
        }

        if (
            device is null ||
            product is null)
        {
            throw new InvalidOperationException(
                "Effective Unauthorized Software state requires canonical Device and Product lineage.");
        }

        var activated =
            0;

        var evidenceUpdated =
            0;

        int? activationVersion =
            null;

        if (condition is null)
        {
            condition =
                new ComplianceAutomationCondition
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    ConditionKey =
                        ComplianceOperationsUnauthorizedSoftwareRules
                            .BuildConditionKey(
                                installation.Id),

                    RuleKey =
                        ComplianceOperationsAutomationRuleKeys
                            .SoftwareUnauthorizedInstallation,

                    SubjectKind =
                        ComplianceOperationsAutomationSubjectKinds
                            .SoftwareInstallation,

                    SubjectObjectId =
                        installation.Id,

                    RelatedObjectKind =
                        ComplianceOperationsAutomationSubjectKinds
                            .Device,

                    RelatedObjectId =
                        device.Id,

                    State =
                        ComplianceOperationsAutomationConditionStates
                            .Active,

                    FindingId =
                        null,

                    LastEvidenceFingerprint =
                        fingerprint,

                    LastDetailsJson =
                        detailsJson,

                    FirstDetectedAtUtc =
                        evaluatedAtUtc,

                    LastDetectedAtUtc =
                        evaluatedAtUtc,

                    ResolvedAtUtc =
                        null,

                    Version =
                        1,

                    ConcurrencyToken =
                        Guid.NewGuid(),

                    CreatedAtUtc =
                        evaluatedAtUtc,

                    UpdatedAtUtc =
                        evaluatedAtUtc
                };

            db.Set<ComplianceAutomationCondition>()
                .Add(
                    condition);

            AddConditionEvent(
                db,
                condition,
                ComplianceOperationsAutomationConditionEventTypes
                    .Detected,
                detailsJson,
                evaluatedAtUtc);

            activationVersion =
                condition.Version;

            activated =
                1;
        }
        else if (!IsActive(condition))
        {
            var previousFindingId =
                condition.FindingId;

            condition.State =
                ComplianceOperationsAutomationConditionStates
                    .Active;

            condition.FindingId =
                null;

            condition.RelatedObjectKind =
                ComplianceOperationsAutomationSubjectKinds
                    .Device;

            condition.RelatedObjectId =
                device.Id;

            condition.ResolvedAtUtc =
                null;

            condition.LastDetectedAtUtc =
                evaluatedAtUtc;

            condition.LastEvidenceFingerprint =
                fingerprint;

            condition.LastDetailsJson =
                detailsJson;

            TouchCondition(
                condition,
                evaluatedAtUtc);

            AddConditionEvent(
                db,
                condition,
                ComplianceOperationsAutomationConditionEventTypes
                    .Detected,
                JsonSerializer.Serialize(
                    new
                    {
                        reason =
                            "UnauthorizedSoftwareBreachReactivated",

                        previousFindingId,

                        evidence =
                            JsonSerializer.Deserialize<
                                JsonElement>(
                                    detailsJson)
                    },
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions),
                evaluatedAtUtc);

            activationVersion =
                condition.Version;

            activated =
                1;
        }
        else if (
            !string.Equals(
                condition.LastEvidenceFingerprint,
                fingerprint,
                StringComparison.Ordinal))
        {
            condition.LastDetectedAtUtc =
                evaluatedAtUtc;

            condition.LastEvidenceFingerprint =
                fingerprint;

            condition.LastDetailsJson =
                detailsJson;

            condition.RelatedObjectKind =
                ComplianceOperationsAutomationSubjectKinds
                    .Device;

            condition.RelatedObjectId =
                device.Id;

            TouchCondition(
                condition,
                evaluatedAtUtc);

            AddConditionEvent(
                db,
                condition,
                ComplianceOperationsAutomationConditionEventTypes
                    .EvidenceUpdated,
                detailsJson,
                evaluatedAtUtc);

            evidenceUpdated =
                1;
        }

        var hadFinding =
            condition.FindingId.HasValue;

        var finding =
            await _findingService
                .PrepareFindingAsync(
                    db,
                    targetOrganizationId,
                    condition,
                    $"Unauthorized software detected: {product.DisplayName}",
                    $"Software '{product.DisplayName}' is currently installed on device '{device.DisplayName}' and is effectively Unauthorized by {basis} governance.",
                    "Unauthorized software may create security, licensing, supportability, privacy, or compliance exposure.",
                    "Validate business need, remove or remediate unauthorized software, or record an approved governed exception.",
                    null,
                    evaluatedAtUtc,
                    cancellationToken);

        var findingsCreated =
            hadFinding
                ? 0
                : 1;

        var assignmentsUpdated =
            ApplyConfiguredAssignment(
                db,
                finding,
                ResolveConfiguredResponsibility(
                    responsibilities),
                targetOrganizationId,
                evaluatedAtUtc)
                ? 1
                : 0;

        var linksCreated =
            0;

        if (
            await EnsureFindingLinkAsync(
                db,
                finding,
                ComplianceOperationsAutomationFindingContracts
                    .SoftwareInstallationLinkType,
                installation.Id,
                "Linked automatically to the canonical Software Installation that triggered the unauthorized-software rule.",
                "AutomationSoftwareInstallationLinked",
                targetOrganizationId,
                evaluatedAtUtc,
                cancellationToken))
        {
            linksCreated++;
        }

        if (
            await EnsureFindingLinkAsync(
                db,
                finding,
                ComplianceOperationsAutomationFindingContracts
                    .DeviceLinkType,
                device.Id,
                "Linked automatically to the Device on which unauthorized software is installed.",
                "AutomationDeviceLinked",
                targetOrganizationId,
                evaluatedAtUtc,
                cancellationToken))
        {
            linksCreated++;
        }

        if (
            await EnsureFindingLinkAsync(
                db,
                finding,
                ComplianceOperationsAutomationFindingContracts
                    .SoftwareProductLinkType,
                product.Id,
                "Linked automatically to the governed Software Product.",
                "AutomationSoftwareProductLinked",
                targetOrganizationId,
                evaluatedAtUtc,
                cancellationToken))
        {
            linksCreated++;
        }

        if (
            version is not null &&
            await EnsureFindingLinkAsync(
                db,
                finding,
                ComplianceOperationsAutomationFindingContracts
                    .SoftwareVersionLinkType,
                version.Id,
                "Linked automatically to the governed Software Version.",
                "AutomationSoftwareVersionLinked",
                targetOrganizationId,
                evaluatedAtUtc,
                cancellationToken))
        {
            linksCreated++;
        }

        var changesQueued =
            0;

        if (
            activationVersion.HasValue &&
            QueueUnauthorizedDetectedChange(
                db,
                condition,
                activationVersion.Value,
                detailsJson,
                evaluatedAtUtc))
        {
            changesQueued =
                1;
        }

        return new(
            1,
            activated,
            evidenceUpdated,
            0,
            findingsCreated,
            linksCreated,
            assignmentsUpdated,
            changesQueued);
    }

    private static bool QueueUnauthorizedDetectedChange(
        TenantDbContext db,
        ComplianceAutomationCondition condition,
        int activationVersion,
        string afterSnapshotJson,
        DateTime detectedAtUtc)
    {
        var idempotencyKey =
            ComplianceOperationsAutomationChangeContracts
                .BuildIdempotencyKey(
                    condition.Id,
                    activationVersion,
                    ComplianceOperationsUnauthorizedSoftwareRules
                        .ChangeType);

        if (
            db.Set<ComplianceNormalizedChange>()
                .Local
                .Any(
                    value =>
                        value.TargetOrganizationId ==
                            condition.TargetOrganizationId &&
                        string.Equals(
                            value.IdempotencyKey,
                            idempotencyKey,
                            StringComparison.Ordinal)))
        {
            return false;
        }

        db.Set<ComplianceNormalizedChange>()
            .Add(
                new ComplianceNormalizedChange
                {
                    TargetOrganizationId =
                        condition.TargetOrganizationId,

                    IdempotencyKey =
                        idempotencyKey,

                    ChangeType =
                        ComplianceOperationsUnauthorizedSoftwareRules
                            .ChangeType,

                    CategoryKey =
                        ComplianceOperationsChangeCategories
                            .Software,

                    SubjectObjectKind =
                        ComplianceOperationsAutomationSubjectKinds
                            .SoftwareInstallation,

                    SubjectObjectId =
                        condition.SubjectObjectId,

                    AutomationConditionId =
                        condition.Id,

                    SoftwareGovernanceHistoryId =
                        null,

                    SourceKey =
                        ComplianceOperationsAutomationChangeContracts
                            .SourceKey,

                    SourceAuthorityKey =
                        ComplianceOperationsAutomationChangeContracts
                            .SourceAuthorityKey,

                    SourceBindingId =
                        null,

                    BeforeObservationId =
                        null,

                    TriggerObservationId =
                        null,

                    BeforeSnapshotJson =
                        null,

                    AfterSnapshotJson =
                        afterSnapshotJson,

                    TransitionFingerprint =
                        ComplianceOperationsAutomationChangeContracts
                            .ComputeTransitionFingerprint(
                                condition.Id,
                                activationVersion,
                                condition.SubjectObjectId,
                                ComplianceOperationsUnauthorizedSoftwareRules
                                    .ChangeType,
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

        return true;
    }

    private static bool ApplyConfiguredAssignment(
        TenantDbContext db,
        AssessmentFinding finding,
        ComplianceSettingsPrincipalReference?
            principal,
        Guid targetOrganizationId,
        DateTime nowUtc)
    {
        var nextKind =
            principal?.Kind;

        var nextOrganizationId =
            principal?.OrganizationId;

        var nextPrincipalId =
            principal?.Id;

        if (principal is not null)
        {
            if (
                principal.OrganizationId ==
                    Guid.Empty ||
                principal.Id ==
                    Guid.Empty ||
                (
                    !string.Equals(
                        principal.Kind,
                        ComplianceSettingsPrincipalKinds
                            .User,
                        StringComparison.Ordinal) &&
                    !string.Equals(
                        principal.Kind,
                        ComplianceSettingsPrincipalKinds
                            .Role,
                        StringComparison.Ordinal)
                ))
            {
                throw new InvalidOperationException(
                    "Configured Software responsibility principal is invalid.");
            }
        }

        if (
            string.Equals(
                finding.AssignedPrincipalKind,
                nextKind,
                StringComparison.Ordinal) &&
            finding.AssignedPrincipalOrganizationId ==
                nextOrganizationId &&
            finding.AssignedPrincipalId ==
                nextPrincipalId)
        {
            return false;
        }

        var before =
            new
            {
                finding.AssignedPrincipalKind,
                finding.AssignedPrincipalOrganizationId,
                finding.AssignedPrincipalId
            };

        finding.AssignedPrincipalKind =
            nextKind;

        finding.AssignedPrincipalOrganizationId =
            nextOrganizationId;

        finding.AssignedPrincipalId =
            nextPrincipalId;

        finding.UpdatedByUserId =
            null;

        finding.UpdatedAtUtc =
            nowUtc;

        finding.ConcurrencyToken =
            Guid.NewGuid();

        AddFindingHistory(
            db,
            finding,
            targetOrganizationId,
            "AutomationResponsibilityUpdated",
            new
            {
                before,
                after =
                    new
                    {
                        finding.AssignedPrincipalKind,
                        finding.AssignedPrincipalOrganizationId,
                        finding.AssignedPrincipalId
                    }
            },
            nowUtc);

        return true;
    }

    private static async Task<bool>
        EnsureFindingLinkAsync(
            TenantDbContext db,
            AssessmentFinding finding,
            string linkType,
            Guid targetId,
            string notes,
            string historyAction,
            Guid targetOrganizationId,
            DateTime nowUtc,
            CancellationToken cancellationToken)
    {
        var localExists =
            db.Set<AssessmentFindingLink>()
                .Local
                .Any(
                    value =>
                        value.FindingId ==
                            finding.Id &&
                        value.LinkType ==
                            linkType &&
                        value.TargetId ==
                            targetId);

        if (localExists)
        {
            return false;
        }

        var persistedExists =
            await db
                .Set<AssessmentFindingLink>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.FindingId ==
                            finding.Id &&
                        value.LinkType ==
                            linkType &&
                        value.TargetId ==
                            targetId,
                    cancellationToken);

        if (persistedExists)
        {
            return false;
        }

        db.Set<AssessmentFindingLink>()
            .Add(
                new AssessmentFindingLink
                {
                    FindingId =
                        finding.Id,

                    LinkType =
                        linkType,

                    TargetId =
                        targetId,

                    TargetVersionId =
                        null,

                    TargetStableKey =
                        targetId.ToString("N"),

                    RelationshipType =
                        FindingRelationshipTypes
                            .RelatesTo,

                    Notes =
                        notes,

                    SortOrder =
                        0,

                    CreatedByUserId =
                        null,

                    CreatedAtUtc =
                        nowUtc
                });

        AddFindingHistory(
            db,
            finding,
            targetOrganizationId,
            historyAction,
            new
            {
                linkType,
                targetId
            },
            nowUtc);

        return true;
    }

    private static
        ComplianceSettingsPrincipalReference?
        ResolveConfiguredResponsibility(
            ComplianceResponsibilitiesConfiguration
                responsibilities)
    {
        var area =
            responsibilities.Areas
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.OperationalArea,
                            ComplianceOperationsAutomationFindingContracts
                                .SoftwareResponsibilityArea,
                            StringComparison.Ordinal));

        if (area is null)
        {
            return null;
        }

        if (area.PrimaryReviewer is not null)
        {
            return area.PrimaryReviewer;
        }

        if (area.BackupReviewer is not null)
        {
            return area.BackupReviewer;
        }

        return area.ReviewerRoles
            .OrderBy(
                value =>
                    value.OrganizationId)
            .ThenBy(
                value =>
                    value.Id)
            .FirstOrDefault();
    }

    private static void ResolveCondition(
        TenantDbContext db,
        ComplianceAutomationCondition condition,
        string reason,
        string evidenceFingerprint,
        string detailsJson,
        DateTime nowUtc)
    {
        if (!IsActive(condition))
        {
            return;
        }

        condition.State =
            ComplianceOperationsAutomationConditionStates
                .Resolved;

        condition.ResolvedAtUtc =
            nowUtc;

        condition.LastEvidenceFingerprint =
            evidenceFingerprint;

        condition.LastDetailsJson =
            detailsJson;

        TouchCondition(
            condition,
            nowUtc);

        AddConditionEvent(
            db,
            condition,
            ComplianceOperationsAutomationConditionEventTypes
                .Resolved,
            JsonSerializer.Serialize(
                new
                {
                    reason,
                    evidenceFingerprint,
                    condition.FindingId
                },
                ComplianceOperationsSettingsDefaults
                    .JsonOptions),
            nowUtc);
    }

    private static string ResolveReason(
        ComplianceSoftwareInstallation installation,
        ComplianceDevice? device,
        ComplianceSoftwareProduct? product,
        ComplianceSoftwareVersion? version,
        ComplianceSoftwareRulesConfiguration configuration)
    {
        if (!installation.IsCurrent)
        {
            return "SoftwareInstallationNoLongerCurrent";
        }

        if (device?.IsDeleted == true)
        {
            return "DeviceDeleted";
        }

        if (product?.IsDeleted == true)
        {
            return "SoftwareProductDeleted";
        }

        if (
            !configuration.VersionLevelApprovalEnabled &&
            string.Equals(
                version?.GovernanceStatus,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                StringComparison.Ordinal))
        {
            return "VersionLevelGovernanceDisabled";
        }

        if (
            version?.IsDeleted == true &&
            !string.Equals(
                product?.GovernanceStatus,
                ComplianceOperationsSoftwareGovernanceStatuses
                    .Unauthorized,
                StringComparison.Ordinal))
        {
            return "SoftwareVersionDeleted";
        }

        return "SoftwareGovernanceNoLongerUnauthorized";
    }

    private static void TouchCondition(
        ComplianceAutomationCondition condition,
        DateTime nowUtc)
    {
        condition.Version =
            checked(
                condition.Version + 1);

        condition.ConcurrencyToken =
            Guid.NewGuid();

        condition.UpdatedAtUtc =
            nowUtc;
    }

    private static bool IsActive(
        ComplianceAutomationCondition condition) =>
        string.Equals(
            condition.State,
            ComplianceOperationsAutomationConditionStates
                .Active,
            StringComparison.Ordinal);

    private static void AddConditionEvent(
        TenantDbContext db,
        ComplianceAutomationCondition condition,
        string eventType,
        string detailsJson,
        DateTime occurredAtUtc)
    {
        db.Set<ComplianceAutomationConditionEvent>()
            .Add(
                new ComplianceAutomationConditionEvent
                {
                    TargetOrganizationId =
                        condition.TargetOrganizationId,

                    AutomationConditionId =
                        condition.Id,

                    EventType =
                        eventType,

                    RuleKey =
                        condition.RuleKey,

                    SubjectKind =
                        condition.SubjectKind,

                    SubjectObjectId =
                        condition.SubjectObjectId,

                    RelatedObjectKind =
                        condition.RelatedObjectKind,

                    RelatedObjectId =
                        condition.RelatedObjectId,

                    FindingId =
                        condition.FindingId,

                    DetailsJson =
                        detailsJson,

                    OccurredAtUtc =
                        occurredAtUtc
                });
    }

    private static void AddFindingHistory(
        TenantDbContext db,
        AssessmentFinding finding,
        Guid targetOrganizationId,
        string action,
        object details,
        DateTime nowUtc)
    {
        db.Set<AssessmentFindingHistory>()
            .Add(
                new AssessmentFindingHistory
                {
                    FindingId =
                        finding.Id,

                    Action =
                        action,

                    FromState =
                        finding.LifecycleState,

                    ToState =
                        finding.LifecycleState,

                    SnapshotJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                finding.Id,
                                finding.AssessmentId,
                                finding.ReferenceCode,
                                finding.LifecycleState,
                                finding.SourceType,
                                finding.SourceReference,
                                finding.AssignedPrincipalKind,
                                finding.AssignedPrincipalOrganizationId,
                                finding.AssignedPrincipalId,
                                finding.ConcurrencyToken
                            }),

                    DetailJson =
                        JsonSerializer.Serialize(
                            details),

                    ActorUserId =
                        null,

                    ActorOrganizationId =
                        null,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        "System",

                    Designation =
                        null,

                    AccessGrantId =
                        null,

                    CreatedAtUtc =
                        nowUtc
                });
    }

    private static async Task<
        ComplianceSoftwareRulesConfiguration>
        LoadSoftwareRulesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var settings =
            new ComplianceOperationsSettingsTenantService(
                db);

        var section =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .SoftwareRules,
                SoftwareRulesDisplayName,
                cancellationToken);

        return section.Configuration
                   .Deserialize<
                       ComplianceSoftwareRulesConfiguration>(
                           ComplianceOperationsSettingsDefaults
                               .JsonOptions)
               ??
               throw new InvalidOperationException(
                   "Compliance Operations Software Rules settings could not be deserialized.");
    }

    private static async Task<
        ComplianceResponsibilitiesConfiguration>
        LoadResponsibilitiesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var settings =
            new ComplianceOperationsSettingsTenantService(
                db);

        var section =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .Responsibilities,
                ResponsibilitiesDisplayName,
                cancellationToken);

        return section.Configuration
                   .Deserialize<
                       ComplianceResponsibilitiesConfiguration>(
                           ComplianceOperationsSettingsDefaults
                               .JsonOptions)
               ??
               throw new InvalidOperationException(
                   "Compliance Operations Responsibilities settings could not be deserialized.");
    }

    private static void ValidateCommon(
        TenantDbContext db,
        Guid targetOrganizationId,
        ComplianceSoftwareRulesConfiguration configuration,
        ComplianceResponsibilitiesConfiguration responsibilities,
        DateTime evaluatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            configuration);

        ArgumentNullException.ThrowIfNull(
            responsibilities);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (evaluatedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Unauthorized Software evaluation time must be UTC.",
                nameof(evaluatedAtUtc));
        }
    }

    private static void RequireIdentifier(
        Guid value,
        string parameterName)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                parameterName);
        }
    }
}