using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

/*
 * Canonical Service Account detection evaluator.
 *
 * Connectors contribute source facts. Tenant-configured rules decide
 * whether those facts represent a Possible/Likely Service Account.
 *
 * Human Confirmed/NotServiceAccount decisions are sticky and are never
 * silently reversed by automated detection.
 */
public sealed class ComplianceOperationsServiceAccountDetectionService
{
    private const string NamePatternSignal =
        "name-pattern";

    private const string NamingConventionDeviationSignal =
        ComplianceServiceAccountNamingConventionRules.SignalKey;

    private const string PrivilegedAssignmentSignal =
        "privileged-assignment";

    public async Task<bool> EvaluateTargetAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        ComplianceServiceAccountRulesConfiguration rules,
        DateTime evaluatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(rules);

        EnsureTarget(
            targetOrganizationId);

        EnsureUtc(
            evaluatedAtUtc);

        /*
         * Pattern changes can make a User a candidate even when the User
         * never previously had a Service Account profile. Therefore a
         * settings reevaluation intentionally evaluates every canonical
         * User in the target.
         */
        var userIds =
            await db.Set<ComplianceUser>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var changed =
            false;

        foreach (var userId in userIds)
        {
            changed |=
                await EvaluateUserAsync(
                    db,
                    targetOrganizationId,
                    userId,
                    rules,
                    suppliedSignals:
                        null,
                    replacingUserBindingId:
                        null,
                    evaluatedAtUtc,
                    cancellationToken);
        }

        return changed;
    }

    public async Task<bool> EvaluateUserAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid complianceUserId,
        ComplianceServiceAccountRulesConfiguration rules,
        IEnumerable<string>? suppliedSignals,
        Guid? replacingUserBindingId,
        DateTime evaluatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(rules);

        EnsureTarget(
            targetOrganizationId);

        if (complianceUserId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(complianceUserId));
        }

        EnsureUtc(
            evaluatedAtUtc);

        var user =
            db.Set<ComplianceUser>()
                .Local
                .SingleOrDefault(
                    value =>
                        value.Id ==
                            complianceUserId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId)
            ??
            await db.Set<ComplianceUser>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            complianceUserId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (user is null)
        {
            return false;
        }

        var signals =
            await ResolveCurrentSignalsAsync(
                db,
                targetOrganizationId,
                user,
                rules,
                suppliedSignals,
                replacingUserBindingId,
                cancellationToken);

        foreach (var signal in signals)
        {
            if (
                !ComplianceOperationsSettingsDefaults
                    .ServiceAccountSignalKeys
                    .Contains(
                        signal,
                        StringComparer.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Unsupported Service Account signal '{signal}'.");
            }
        }

        var enabledSignals =
            signals
                .Where(
                    signal =>
                        rules.EnabledSignalKeys.Contains(
                            signal,
                            StringComparer.Ordinal))
                .OrderBy(
                    signal =>
                        signal,
                    StringComparer.Ordinal)
                .ToArray();

        var excluded =
            rules.ExcludedCanonicalUserIds.Contains(
                complianceUserId);

        var profile =
            db.Set<ComplianceServiceAccountProfile>()
                .Local
                .SingleOrDefault(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceUserId ==
                            complianceUserId)
            ??
            await db.Set<ComplianceServiceAccountProfile>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceUserId ==
                            complianceUserId,
                    cancellationToken);

        if (profile is null)
        {
            if (
                user.IsDeleted ||
                excluded ||
                enabledSignals.Length == 0)
            {
                return false;
            }

            profile =
                new ComplianceServiceAccountProfile
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    ComplianceUserId =
                        complianceUserId,

                    DetectionStatus =
                        ComplianceOperationsServiceAccountDetectionRules
                            .ResolveAutomaticStatus(
                                enabledSignals.Length,
                                rules.CandidateThreshold),

                    CandidateSignalsJson =
                        JsonSerializer.Serialize(
                            enabledSignals),

                    IsActive =
                        true,

                    CreatedAtUtc =
                        evaluatedAtUtc,

                    UpdatedAtUtc =
                        evaluatedAtUtc,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            db.Set<ComplianceServiceAccountProfile>()
                .Add(
                    profile);

            return true;
        }

        var normalizedCurrentStatus =
            ComplianceOperationsServiceAccountDetectionStatuses
                .Normalize(
                    profile.DetectionStatus);

        // STEP240OBR33B_STICKY_DECISION_ACTIVITY
        var confirmedDecision =
            string.Equals(
                normalizedCurrentStatus,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed,
                StringComparison.Ordinal);

        var notServiceAccountDecision =
            string.Equals(
                normalizedCurrentStatus,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .NotServiceAccount,
                StringComparison.Ordinal);

        var isHumanDecision =
            confirmedDecision ||
            notServiceAccountDecision;

        var signalsJson =
            JsonSerializer.Serialize(
                enabledSignals);

        var changed =
            false;

        if (
            !string.Equals(
                profile.CandidateSignalsJson,
                signalsJson,
                StringComparison.Ordinal))
        {
            profile.CandidateSignalsJson =
                signalsJson;

            changed =
                true;
        }

        if (
            string.Equals(
                profile.DetectionStatus,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .LegacyExcluded,
                StringComparison.Ordinal))
        {
            profile.DetectionStatus =
                ComplianceOperationsServiceAccountDetectionStatuses
                    .NotServiceAccount;

            profile.Subtype =
                null;

            normalizedCurrentStatus =
                ComplianceOperationsServiceAccountDetectionStatuses
                    .NotServiceAccount;

            confirmedDecision =
                false;

            notServiceAccountDecision =
                true;

            isHumanDecision =
                true;

            changed =
                true;
        }

        /*
         * Confirmed is active governed Service Account inventory.
         * NotServiceAccount remains a sticky human decision and durable
         * profile, but it is intentionally not active Service Account
         * inventory. Automatic candidates require current evidence.
         */
        var shouldBeActive =
            !user.IsDeleted &&
            !notServiceAccountDecision &&
            (
                confirmedDecision ||
                (
                    !excluded &&
                    enabledSignals.Length > 0
                )
            );

        if (profile.IsActive != shouldBeActive)
        {
            profile.IsActive =
                shouldBeActive;

            changed =
                true;
        }

        if (!isHumanDecision)
        {
            profile.Subtype =
                null;

            if (shouldBeActive)
            {
                var automaticStatus =
                    ComplianceOperationsServiceAccountDetectionRules
                        .ResolveAutomaticStatus(
                            enabledSignals.Length,
                            rules.CandidateThreshold);

                if (
                    !string.Equals(
                        normalizedCurrentStatus,
                        automaticStatus,
                        StringComparison.Ordinal) ||
                    string.Equals(
                        profile.DetectionStatus,
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .LegacyCandidate,
                        StringComparison.Ordinal))
                {
                    profile.DetectionStatus =
                        automaticStatus;

                    changed =
                        true;
                }
            }

            /*
             * If effective evidence reaches zero or the User becomes
             * excluded/deleted, retain the durable profile row and its
             * previous automatic status for history, but remove it from
             * active inventory.
             */
        }

        if (!changed)
        {
            return false;
        }

        profile.UpdatedAtUtc =
            evaluatedAtUtc;

        profile.ConcurrencyToken =
            Guid.NewGuid();

        return true;
    }

    private static async Task<IReadOnlyList<string>>
        ResolveCurrentSignalsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceUser user,
            ComplianceServiceAccountRulesConfiguration rules,
            IEnumerable<string>? suppliedSignals,
            Guid? replacingUserBindingId,
            CancellationToken cancellationToken)
    {
        var signals =
            new HashSet<string>(
                StringComparer.Ordinal);

        /*
         * Keep source-backed non-name signals. Historical connectors may
         * contain name-pattern, but that signal is deliberately ignored
         * here because name matching is now configuration-driven.
         */
        var bindingIds =
            await db.Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds.User &&
                        value.CanonicalObjectId ==
                            user.Id &&
                        (
                            !replacingUserBindingId.HasValue ||
                            value.Id !=
                                replacingUserBindingId.Value
                        ))
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (bindingIds.Length > 0)
        {
            var observations =
                await db.Set<ComplianceSourceObservation>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds.User &&
                            bindingIds.Contains(
                                value.SourceBindingId))
                    .OrderByDescending(
                        value =>
                            value.IngestedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.ObservedAtUtc)
                    .ToArrayAsync(
                        cancellationToken);

            foreach (var bindingId in bindingIds)
            {
                var latest =
                    observations.FirstOrDefault(
                        value =>
                            value.SourceBindingId ==
                                bindingId);

                if (
                    latest is null ||
                    latest.IsDeleted)
                {
                    continue;
                }

                var payload =
                    JsonSerializer.Deserialize<
                        ComplianceUserObservationPayload>(
                            latest.NormalizedPayloadJson,
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions);

                foreach (
                    var signal
                    in payload?.ServiceAccountSignals ??
                        [])
                {
                    if (
                        !string.IsNullOrWhiteSpace(
                            signal) &&
                        !string.Equals(
                            signal.Trim(),
                            NamePatternSignal,
                            StringComparison.Ordinal))
                    {
                        signals.Add(
                            signal.Trim());
                    }
                }
            }
        }

        /*
         * suppliedSignals represents the currently projecting source
         * observation/relationship, which may not have been committed
         * yet. Retain it for transactional projection compatibility.
         */
        foreach (
            var signal
            in suppliedSignals ??
                [])
        {
            if (!string.IsNullOrWhiteSpace(signal))
            {
                signals.Add(
                    signal.Trim());
            }
        }

        var localPrivileged =
            db.Set<CompliancePrivilegedAssignment>()
                .Local
                .Any(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceUserId ==
                            user.Id &&
                        value.IsCurrent);

        var persistedPrivileged =
            await db.Set<CompliancePrivilegedAssignment>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceUserId ==
                            user.Id &&
                        value.IsCurrent,
                    cancellationToken);

        if (
            localPrivileged ||
            persistedPrivileged)
        {
            signals.Add(
                PrivilegedAssignmentSignal);
        }

        if (
            rules.EnabledSignalKeys.Contains(
                NamePatternSignal,
                StringComparer.Ordinal) &&
            MatchesConfiguredNamePattern(
                user.DisplayName,
                user.UserPrincipalName,
                rules.NamePatterns))
        {
            signals.Add(
                NamePatternSignal);
        }
        else
        {
            /*
             * A historical/supplied name-pattern must not bypass current
             * tenant configuration.
             */
            signals.Remove(
                NamePatternSignal);
        }

        // STEP240OBR33CR2B2LR1_NAMING_CONVENTION_DETECTION
        if (
            rules.EnabledSignalKeys.Contains(
                NamingConventionDeviationSignal,
                StringComparer.Ordinal) &&
            ComplianceServiceAccountNamingConventionRules.IsDeviation(
                user.UserPrincipalName,
                rules.NamingConventionPatterns))
        {
            signals.Add(
                NamingConventionDeviationSignal);
        }
        else
        {
            /*
             * Missing UPN, a matching approved naming pattern, or a disabled
             * signal must never create deviation evidence. Account-specific
             * exceptions are handled by Governed Exclusions.
             */
            signals.Remove(
                NamingConventionDeviationSignal);
        }

        return signals
            .OrderBy(
                value =>
                    value,
                StringComparer.Ordinal)
            .ToArray();
    }

    internal static bool MatchesConfiguredNamePattern(
        string? displayName,
        string? userPrincipalName,
        IReadOnlyList<string>? patterns)
    {
        if (
            patterns is null ||
            patterns.Count == 0)
        {
            return false;
        }

        var candidate =
            string.Join(
                " ",
                new[]
                {
                    displayName ??
                        string.Empty,

                    userPrincipalName ??
                        string.Empty
                });

        foreach (var pattern in patterns)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                continue;
            }

            var regex =
                new Regex(
                    pattern,
                    RegexOptions.IgnoreCase |
                    RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(
                        100));

            if (regex.IsMatch(candidate))
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureTarget(
        Guid targetOrganizationId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }
    }

    private static void EnsureUtc(
        DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Service Account evaluation timestamps must be UTC.",
                nameof(value));
        }
    }
}
