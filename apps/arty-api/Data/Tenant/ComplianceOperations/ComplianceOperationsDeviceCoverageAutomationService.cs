using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceOperationsDeviceCoverageStatuses
{
    public const string Present =
        "Present";

    public const string Missing =
        "Missing";

    public const string NotExpected =
        "NotExpected";
}

public sealed record ComplianceOperationsDeviceCoverageSourceState(
    string SourceKey,
    bool Expected,
    bool Observed,
    string Status);

public sealed record ComplianceOperationsDeviceCoverageEvaluation(
    bool IsExpected,
    IReadOnlyList<string> RequiredSourceKeys,
    IReadOnlyList<string> ObservedSourceKeys,
    IReadOnlyList<string> MissingRequiredSourceKeys,
    IReadOnlyList<string> NotExpectedObservedSourceKeys,
    IReadOnlyList<ComplianceOperationsDeviceCoverageSourceState>
        SourceStates,
    string EvidenceFingerprint)
{
    public bool HasMissingRequiredCoverage =>
        MissingRequiredSourceKeys.Count > 0;
}

public static class ComplianceOperationsDeviceCoverageRules
{
    public const string ChangeType =
        "devices.missing-required-coverage";

    private const string ConditionPrefix =
        "device.missing-required-coverage:";

    public static string BuildConditionKey(
        Guid deviceId)
    {
        if (deviceId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deviceId));
        }

        return
            ConditionPrefix +
            deviceId.ToString("N");
    }

    public static ComplianceOperationsDeviceCoverageEvaluation
        Evaluate(
            IEnumerable<string> requiredSourceKeys,
            IEnumerable<string> observedSourceKeys,
            bool isExpected = true)
    {
        ArgumentNullException.ThrowIfNull(
            requiredSourceKeys);

        ArgumentNullException.ThrowIfNull(
            observedSourceKeys);

        var required =
            Normalize(
                requiredSourceKeys);

        var observed =
            Normalize(
                observedSourceKeys);

        var requiredSet =
            required.ToHashSet(
                StringComparer.Ordinal);

        var observedSet =
            observed.ToHashSet(
                StringComparer.Ordinal);

        var missing =
            isExpected
                ? required
                    .Where(
                        source =>
                            !observedSet.Contains(
                                source))
                    .ToArray()
                : Array.Empty<string>();

        var notExpectedObserved =
            observed
                .Where(
                    source =>
                        !requiredSet.Contains(
                            source))
                .ToArray();

        var allSources =
            required
                .Concat(
                    observed)
                .Distinct(
                    StringComparer.Ordinal)
                .OrderBy(
                    source =>
                        source,
                    StringComparer.Ordinal)
                .ToArray();

        var sourceStates =
            allSources
                .Select(
                    source =>
                    {
                        var expected =
                            isExpected &&
                            requiredSet.Contains(
                                source);

                        var wasObserved =
                            observedSet.Contains(
                                source);

                        var status =
                            !expected
                                ? ComplianceOperationsDeviceCoverageStatuses
                                    .NotExpected
                                : wasObserved
                                    ? ComplianceOperationsDeviceCoverageStatuses
                                        .Present
                                    : ComplianceOperationsDeviceCoverageStatuses
                                        .Missing;

                        return new
                            ComplianceOperationsDeviceCoverageSourceState(
                                source,
                                expected,
                                wasObserved,
                                status);
                    })
                .ToArray();

        var fingerprint =
            BuildEvidenceFingerprint(
                isExpected,
                required,
                observed);

        return new(
            isExpected,
            required,
            observed,
            missing,
            notExpectedObserved,
            sourceStates,
            fingerprint);
    }

    private static string[] Normalize(
        IEnumerable<string> sourceKeys) =>
        sourceKeys
            .Where(
                value =>
                    !string.IsNullOrWhiteSpace(
                        value))
            .Select(
                value =>
                    value.Trim())
            .Distinct(
                StringComparer.Ordinal)
            .OrderBy(
                value =>
                    value,
                StringComparer.Ordinal)
            .ToArray();

    private static string BuildEvidenceFingerprint(
        bool isExpected,
        IReadOnlyList<string> required,
        IReadOnlyList<string> observed)
    {
        var material =
            string.Join(
                "\u001e",
                "expected=" +
                isExpected.ToString(),
                "required=" +
                string.Join(
                    "\u001f",
                    required),
                "observed=" +
                string.Join(
                    "\u001f",
                    observed));

        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        material)))
            .ToLowerInvariant();
    }
}

public sealed record ComplianceOperationsDeviceCoverageAutomationResult(
    int Evaluated,
    int Activated,
    int Updated,
    int Resolved,
    int Unchanged);

public sealed class
    ComplianceOperationsDeviceCoverageAutomationService
{
    public async Task<
        ComplianceOperationsDeviceCoverageAutomationResult>
        EvaluateDeviceAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid deviceId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        RequireTarget(
            targetOrganizationId);

        if (deviceId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deviceId));
        }

        var coverage =
            await LoadCoverageAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        var device =
            await db
                .Set<ComplianceDevice>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            deviceId,
                    cancellationToken);

        var conditionKey =
            ComplianceOperationsDeviceCoverageRules
                .BuildConditionKey(
                    deviceId);

        var condition =
            await db
                .Set<ComplianceAutomationCondition>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ConditionKey ==
                            conditionKey,
                    cancellationToken);

        if (device is null)
        {
            var evaluation =
                ComplianceOperationsDeviceCoverageRules
                    .Evaluate(
                        coverage.RequiredSourceKeys,
                        [],
                        isExpected: false);

            var transition =
                ApplyEvaluation(
                    db,
                    targetOrganizationId,
                    deviceId,
                    subjectExists: false,
                    deviceDeleted: true,
                    condition,
                    evaluation,
                    evaluatedAtUtc);

            return ProjectSingle(
                transition);
        }

        var bindings =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .Device &&
                        value.CanonicalObjectId ==
                            deviceId)
                .ToArrayAsync(
                    cancellationToken);

        var observed =
            await ResolveObservedSourceKeysAsync(
                db,
                targetOrganizationId,
                bindings,
                cancellationToken);

        var currentEvaluation =
            ComplianceOperationsDeviceCoverageRules
                .Evaluate(
                    coverage.RequiredSourceKeys,
                    observed,
                    isExpected:
                        !device.IsDeleted);

        var currentTransition =
            ApplyEvaluation(
                db,
                targetOrganizationId,
                deviceId,
                subjectExists: true,
                deviceDeleted:
                    device.IsDeleted,
                condition,
                currentEvaluation,
                evaluatedAtUtc);

        return ProjectSingle(
            currentTransition);
    }

    public async Task<
        ComplianceOperationsDeviceCoverageAutomationResult>
        EvaluateTargetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        RequireTarget(
            targetOrganizationId);

        var coverage =
            await LoadCoverageAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateTargetWithRequiredSourcesAsync(
            db,
            targetOrganizationId,
            coverage.RequiredSourceKeys,
            evaluatedAtUtc,
            cancellationToken);
    }

    // STEP240GCHB_DEVICE_COVERAGE_SETTINGS_REEVALUATION
    internal async Task<
        ComplianceOperationsDeviceCoverageAutomationResult>
        EvaluateTargetWithRequiredSourcesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyList<string> requiredSourceKeys,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            requiredSourceKeys);

        RequireTarget(
            targetOrganizationId);

        var devices =
            await db
                .Set<ComplianceDevice>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId)
                .OrderBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var deviceIds =
            devices
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var bindings =
            deviceIds.Length == 0
                ? Array.Empty<ComplianceSourceBinding>()
                : await db
                    .Set<ComplianceSourceBinding>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .Device &&
                            value.CanonicalObjectId.HasValue &&
                            deviceIds.Contains(
                                value.CanonicalObjectId.Value))
                    .ToArrayAsync(
                        cancellationToken);

        var observedByDevice =
            await ResolveObservedSourceKeysByDeviceAsync(
                db,
                targetOrganizationId,
                bindings,
                cancellationToken);

        var conditions =
            await db
                .Set<ComplianceAutomationCondition>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.RuleKey ==
                            ComplianceOperationsAutomationRuleKeys
                                .DeviceMissingRequiredCoverage)
                .ToArrayAsync(
                    cancellationToken);

        var conditionsByKey =
            conditions.ToDictionary(
                value =>
                    value.ConditionKey,
                StringComparer.Ordinal);

        var processedConditionIds =
            new HashSet<Guid>();

        var activated =
            0;

        var updated =
            0;

        var resolved =
            0;

        var unchanged =
            0;

        foreach (var device in devices)
        {
            var conditionKey =
                ComplianceOperationsDeviceCoverageRules
                    .BuildConditionKey(
                        device.Id);

            conditionsByKey.TryGetValue(
                conditionKey,
                out var condition);

            if (condition is not null)
            {
                processedConditionIds.Add(
                    condition.Id);
            }

            observedByDevice.TryGetValue(
                device.Id,
                out var observed);

            var evaluation =
                ComplianceOperationsDeviceCoverageRules
                    .Evaluate(
                        requiredSourceKeys,
                        observed ??
                            Array.Empty<string>(),
                        isExpected:
                            !device.IsDeleted);

            var transition =
                ApplyEvaluation(
                    db,
                    targetOrganizationId,
                    device.Id,
                    subjectExists: true,
                    deviceDeleted:
                        device.IsDeleted,
                    condition,
                    evaluation,
                    evaluatedAtUtc);

            Accumulate(
                transition,
                ref activated,
                ref updated,
                ref resolved,
                ref unchanged);
        }

        /*
         * A condition whose canonical Device row no longer exists is not
         * allowed to remain active indefinitely. Resolve it without
         * manufacturing a Finding or synthetic replacement Device.
         */
        foreach (
            var condition in
            conditions.Where(
                value =>
                    !processedConditionIds.Contains(
                        value.Id)))
        {
            ValidateExistingCondition(
                targetOrganizationId,
                condition.SubjectObjectId,
                condition);

            var evaluation =
                ComplianceOperationsDeviceCoverageRules
                    .Evaluate(
                        requiredSourceKeys,
                        [],
                        isExpected: false);

            var transition =
                ApplyEvaluation(
                    db,
                    targetOrganizationId,
                    condition.SubjectObjectId,
                    subjectExists: false,
                    deviceDeleted: true,
                    condition,
                    evaluation,
                    evaluatedAtUtc);

            Accumulate(
                transition,
                ref activated,
                ref updated,
                ref resolved,
                ref unchanged);
        }

        return new(
            devices.Length,
            activated,
            updated,
            resolved,
            unchanged);
    }

    private static AutomationTransition ApplyEvaluation(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid deviceId,
        bool subjectExists,
        bool deviceDeleted,
        ComplianceAutomationCondition? condition,
        ComplianceOperationsDeviceCoverageEvaluation evaluation,
        DateTime evaluatedAtUtc)
    {
        var nowUtc =
            EnsureUtc(
                evaluatedAtUtc);

        if (condition is not null)
        {
            ValidateExistingCondition(
                targetOrganizationId,
                deviceId,
                condition);
        }

        var detailsJson =
            BuildDetailsJson(
                deviceId,
                subjectExists,
                deviceDeleted,
                evaluation,
                nowUtc);

        if (!evaluation.HasMissingRequiredCoverage)
        {
            if (
                condition is null ||
                string.Equals(
                    condition.State,
                    ComplianceOperationsAutomationConditionStates
                        .Resolved,
                    StringComparison.Ordinal))
            {
                return AutomationTransition.Unchanged;
            }

            condition.State =
                ComplianceOperationsAutomationConditionStates
                    .Resolved;

            condition.ResolvedAtUtc =
                nowUtc;

            condition.LastEvidenceFingerprint =
                evaluation.EvidenceFingerprint;

            condition.LastDetailsJson =
                detailsJson;

            Touch(
                condition,
                nowUtc);

            AppendEvent(
                db,
                condition,
                ComplianceOperationsAutomationConditionEventTypes
                    .Resolved,
                detailsJson,
                nowUtc);

            return AutomationTransition.Resolved;
        }

        if (condition is null)
        {
            condition =
                new ComplianceAutomationCondition
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    ConditionKey =
                        ComplianceOperationsDeviceCoverageRules
                            .BuildConditionKey(
                                deviceId),

                    RuleKey =
                        ComplianceOperationsAutomationRuleKeys
                            .DeviceMissingRequiredCoverage,

                    SubjectKind =
                        ComplianceOperationsAutomationSubjectKinds
                            .Device,

                    SubjectObjectId =
                        deviceId,

                    State =
                        ComplianceOperationsAutomationConditionStates
                            .Active,

                    LastEvidenceFingerprint =
                        evaluation.EvidenceFingerprint,

                    LastDetailsJson =
                        detailsJson,

                    FirstDetectedAtUtc =
                        nowUtc,

                    LastDetectedAtUtc =
                        nowUtc,

                    ResolvedAtUtc =
                        null,

                    CreatedAtUtc =
                        nowUtc,

                    UpdatedAtUtc =
                        nowUtc
                };

            db.Set<ComplianceAutomationCondition>()
                .Add(
                    condition);

            AppendEvent(
                db,
                condition,
                ComplianceOperationsAutomationConditionEventTypes
                    .Detected,
                detailsJson,
                nowUtc);

            QueueCoverageChange(
                db,
                condition,
                detailsJson,
                nowUtc);

            return AutomationTransition.Activated;
        }

        if (
            string.Equals(
                condition.State,
                ComplianceOperationsAutomationConditionStates
                    .Resolved,
                StringComparison.Ordinal))
        {
            condition.State =
                ComplianceOperationsAutomationConditionStates
                    .Active;

            condition.ResolvedAtUtc =
                null;

            condition.LastDetectedAtUtc =
                nowUtc;

            condition.LastEvidenceFingerprint =
                evaluation.EvidenceFingerprint;

            condition.LastDetailsJson =
                detailsJson;

            Touch(
                condition,
                nowUtc);

            AppendEvent(
                db,
                condition,
                ComplianceOperationsAutomationConditionEventTypes
                    .Detected,
                detailsJson,
                nowUtc);

            QueueCoverageChange(
                db,
                condition,
                detailsJson,
                nowUtc);

            return AutomationTransition.Activated;
        }

        if (
            string.Equals(
                condition.LastEvidenceFingerprint,
                evaluation.EvidenceFingerprint,
                StringComparison.Ordinal))
        {
            return AutomationTransition.Unchanged;
        }

        condition.LastDetectedAtUtc =
            nowUtc;

        condition.LastEvidenceFingerprint =
            evaluation.EvidenceFingerprint;

        condition.LastDetailsJson =
            detailsJson;

        Touch(
            condition,
            nowUtc);

        AppendEvent(
            db,
            condition,
            ComplianceOperationsAutomationConditionEventTypes
                .EvidenceUpdated,
            detailsJson,
            nowUtc);

        return AutomationTransition.Updated;
    }

    private static void QueueCoverageChange(
        TenantDbContext db,
        ComplianceAutomationCondition condition,
        string detailsJson,
        DateTime detectedAtUtc)
    {
        var idempotencyKey =
            ComplianceOperationsAutomationChangeContracts
                .BuildIdempotencyKey(
                    condition.Id,
                    condition.Version,
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType);

        var tracked =
            db.Set<ComplianceNormalizedChange>()
                .Local
                .Any(
                    value =>
                        value.TargetOrganizationId ==
                            condition.TargetOrganizationId &&
                        string.Equals(
                            value.IdempotencyKey,
                            idempotencyKey,
                            StringComparison.Ordinal));

        if (tracked)
        {
            return;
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
                        ComplianceOperationsDeviceCoverageRules
                            .ChangeType,

                    CategoryKey =
                        ComplianceOperationsChangeCategories.Devices,

                    SubjectObjectKind =
                        ComplianceOperationsAutomationSubjectKinds.Device,

                    SubjectObjectId =
                        condition.SubjectObjectId,

                    AutomationConditionId =
                        condition.Id,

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
                        detailsJson,

                    TransitionFingerprint =
                        ComplianceOperationsAutomationChangeContracts
                            .ComputeTransitionFingerprint(
                                condition.Id,
                                condition.Version,
                                condition.SubjectObjectId,
                                ComplianceOperationsDeviceCoverageRules
                                    .ChangeType,
                                detailsJson),

                    DetectedAtUtc =
                        detectedAtUtc,

                    ProcessingState =
                        ComplianceOperationsNormalizedChangeStates.Pending,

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
    private static void ValidateExistingCondition(
        Guid targetOrganizationId,
        Guid deviceId,
        ComplianceAutomationCondition condition)
    {
        var expectedKey =
            ComplianceOperationsDeviceCoverageRules
                .BuildConditionKey(
                    deviceId);

        if (
            condition.TargetOrganizationId !=
                targetOrganizationId ||
            !string.Equals(
                condition.ConditionKey,
                expectedKey,
                StringComparison.Ordinal) ||
            !string.Equals(
                condition.RuleKey,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceMissingRequiredCoverage,
                StringComparison.Ordinal) ||
            !string.Equals(
                condition.SubjectKind,
                ComplianceOperationsAutomationSubjectKinds
                    .Device,
                StringComparison.Ordinal) ||
            condition.SubjectObjectId !=
                deviceId)
        {
            throw new InvalidOperationException(
                "Device coverage automation condition lineage is invalid.");
        }
    }

    private static void AppendEvent(
        TenantDbContext db,
        ComplianceAutomationCondition condition,
        string eventType,
        string detailsJson,
        DateTime nowUtc)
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
                        nowUtc
                });
    }

    private static void Touch(
        ComplianceAutomationCondition condition,
        DateTime nowUtc)
    {
        condition.Version++;

        condition.ConcurrencyToken =
            Guid.NewGuid();

        condition.UpdatedAtUtc =
            nowUtc;
    }

    private static string BuildDetailsJson(
        Guid deviceId,
        bool subjectExists,
        bool deviceDeleted,
        ComplianceOperationsDeviceCoverageEvaluation evaluation,
        DateTime evaluatedAtUtc) =>
        JsonSerializer.Serialize(
            new
            {
                changeType =
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType,

                ruleKey =
                    ComplianceOperationsAutomationRuleKeys
                        .DeviceMissingRequiredCoverage,

                deviceId,
                subjectExists,
                deviceDeleted,
                evaluation.IsExpected,
                evaluation.RequiredSourceKeys,
                evaluation.ObservedSourceKeys,
                evaluation.MissingRequiredSourceKeys,
                evaluation.NotExpectedObservedSourceKeys,

                sourceCoverage =
                    evaluation.SourceStates
                        .Select(
                            value =>
                                new
                                {
                                    value.SourceKey,
                                    value.Expected,
                                    value.Observed,
                                    value.Status
                                })
                        .ToArray(),

                evaluation.EvidenceFingerprint,
                evaluatedAtUtc
            });

    private static async Task<
        IReadOnlyList<string>>
        ResolveObservedSourceKeysAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyList<ComplianceSourceBinding> bindings,
            CancellationToken cancellationToken)
    {
        if (bindings.Count == 0)
        {
            return Array.Empty<string>();
        }

        var observedByDevice =
            await ResolveObservedSourceKeysByDeviceAsync(
                db,
                targetOrganizationId,
                bindings,
                cancellationToken);

        var deviceId =
            bindings
                .Where(
                    value =>
                        value.CanonicalObjectId.HasValue)
                .Select(
                    value =>
                        value.CanonicalObjectId!.Value)
                .Distinct()
                .SingleOrDefault();

        return
            deviceId != Guid.Empty &&
            observedByDevice.TryGetValue(
                deviceId,
                out var sources)
                ? sources
                : Array.Empty<string>();
    }

    internal static async Task<
        IReadOnlyDictionary<Guid, IReadOnlyList<string>>>
        ResolveObservedSourceKeysByDeviceAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyList<ComplianceSourceBinding> bindings,
            CancellationToken cancellationToken)
    {
        var bindingIds =
            bindings
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        if (bindingIds.Length == 0)
        {
            return new Dictionary<
                Guid,
                IReadOnlyList<string>>();
        }

        /*
         * Coverage is based on the current source state, not merely the
         * existence of a historical binding. The newest immutable
         * observation for each binding determines whether that source
         * currently observes the Device.
         */
        var latest =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .Device &&
                        bindingIds.Contains(
                            value.SourceBindingId))
                .GroupBy(
                    value =>
                        value.SourceBindingId)
                .Select(
                    group =>
                        group
                            .OrderByDescending(
                                value =>
                                    value.IngestedAtUtc)
                            .ThenByDescending(
                                value =>
                                    value.ObservedAtUtc)
                            .ThenByDescending(
                                value =>
                                    value.Id)
                            .Select(
                                value =>
                                    new
                                    {
                                        value.SourceBindingId,
                                        value.IsDeleted
                                    })
                            .First())
                .ToArrayAsync(
                    cancellationToken);

        var latestByBinding =
            latest.ToDictionary(
                value =>
                    value.SourceBindingId,
                value =>
                    value.IsDeleted);

        return bindings
            .Where(
                binding =>
                    binding.BindingState ==
                        ComplianceOperationsSourceBindingStates
                            .Bound &&
                    binding.CanonicalObjectId.HasValue &&
                    latestByBinding.TryGetValue(
                        binding.Id,
                        out var isDeleted) &&
                    !isDeleted)
            .GroupBy(
                binding =>
                    binding.CanonicalObjectId!.Value)
            .ToDictionary(
                group =>
                    group.Key,
                group =>
                    (IReadOnlyList<string>)
                    group
                        .Select(
                            binding =>
                                binding.SourceKey)
                        .Distinct(
                            StringComparer.Ordinal)
                        .OrderBy(
                            source =>
                                source,
                            StringComparer.Ordinal)
                        .ToArray());
    }

    private static async Task<
        ComplianceDeviceCoverageRulesConfiguration>
        LoadCoverageAsync(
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
                                .DeviceCoverageRules,
                    cancellationToken);

        var configurationJson =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    ComplianceOperationsSettingsSectionKeys
                        .DeviceCoverageRules);

        using var document =
            JsonDocument.Parse(
                configurationJson);

        var normalized =
            ComplianceOperationsSettingsSchema
                .Normalize(
                    ComplianceOperationsSettingsSectionKeys
                        .DeviceCoverageRules,
                    document.RootElement);

        return JsonSerializer.Deserialize<
                   ComplianceDeviceCoverageRulesConfiguration>(
                       normalized.ConfigurationJson,
                       ComplianceOperationsSettingsDefaults
                           .JsonOptions)
               ??
               throw new InvalidOperationException(
                   "Device Coverage Rules configuration could not be loaded.");
    }

    private static
        ComplianceOperationsDeviceCoverageAutomationResult
        ProjectSingle(
            AutomationTransition transition)
    {
        var activated =
            0;

        var updated =
            0;

        var resolved =
            0;

        var unchanged =
            0;

        Accumulate(
            transition,
            ref activated,
            ref updated,
            ref resolved,
            ref unchanged);

        return new(
            1,
            activated,
            updated,
            resolved,
            unchanged);
    }

    private static void Accumulate(
        AutomationTransition transition,
        ref int activated,
        ref int updated,
        ref int resolved,
        ref int unchanged)
    {
        switch (transition)
        {
            case AutomationTransition.Activated:
                activated++;
                break;

            case AutomationTransition.Updated:
                updated++;
                break;

            case AutomationTransition.Resolved:
                resolved++;
                break;

            default:
                unchanged++;
                break;
        }
    }

    private static DateTime EnsureUtc(
        DateTime value) =>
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

    private static void RequireTarget(
        Guid targetOrganizationId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }
    }

    private enum AutomationTransition
    {
        Unchanged = 0,
        Activated = 1,
        Updated = 2,
        Resolved = 3
    }
}