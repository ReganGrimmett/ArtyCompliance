using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record ComplianceEntraDeepIntegrityLiveValidationState(
    Guid OrganizationId,
    bool Configured,
    bool PostgreSqlProvider,
    bool IsolationClean,
    bool HealthHealthy,
    bool RunGroupFound,
    int CorrelatedRunCount,
    bool CursorValid,
    int UserBindingCount,
    int GroupBindingCount,
    int PrivilegedBindingCount,
    bool CanonicalReferencesValid,
    int UserObservationCount,
    bool UserObservationFlagsValid,
    int ServiceAccountSignalUserCount,
    int ActiveAutomaticServiceAccountCandidateCount,
    bool ServiceAccountConsistencyValid,
    bool CapabilityPersistenceObserved,
    bool CapabilityBackfillRequired,
    bool CoreIntegrityPassed,
    bool Passed,
    string? FailureCode,
    string? FailureMessage);

public sealed class
    ComplianceEntraDeepIntegrityLiveValidationMaintenanceService
{
    private const string UsersCursorKind =
        "MicrosoftGraphUsersDeltaLinkV2";

    private const string PimLicenseLimitationCode =
        "compliance.entra.pim.license_required";

    private readonly ArtyDbContext
        _controlDb;

    private readonly TenantDbContextResolver
        _tenantResolver;

    public
        ComplianceEntraDeepIntegrityLiveValidationMaintenanceService(
            ArtyDbContext controlDb,
            TenantDbContextResolver tenantResolver)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _tenantResolver =
            tenantResolver ??
            throw new ArgumentNullException(
                nameof(tenantResolver));
    }

    public async Task<
        IReadOnlyList<
            ComplianceEntraDeepIntegrityLiveValidationState>>
        ValidateAllAsync(
            CancellationToken cancellationToken = default)
    {
        var organizationIds =
            await _controlDb
                .TenantDatabases
                .AsNoTracking()
                .Where(
                    value =>
                        value.ProvisioningStatus ==
                            TenantProvisioningStatuses
                                .Provisioned)
                .Select(
                    value =>
                        value.OrganizationId)
                .Distinct()
                .OrderBy(
                    value =>
                        value)
                .ToArrayAsync(
                    cancellationToken);

        var states =
            new List<
                ComplianceEntraDeepIntegrityLiveValidationState>(
                    organizationIds.Length);

        foreach (var organizationId in organizationIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await using var db =
                    await _tenantResolver
                        .CreateForTrustedMaintenanceAsync(
                            organizationId,
                            cancellationToken);

                states.Add(
                    await ValidateTenantAsync(
                        db,
                        organizationId,
                        cancellationToken));
            }
            catch (Exception exception)
            {
                states.Add(
                    Failure(
                        organizationId,
                        "compliance.entra.deep_integrity.validation_exception",
                        exception.GetType().Name));
            }
        }

        return states;
    }

    private static async Task<
        ComplianceEntraDeepIntegrityLiveValidationState>
        ValidateTenantAsync(
            TenantDbContext db,
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var postgreSqlProvider =
            string.Equals(
                db.Database.ProviderName,
                "Npgsql.EntityFrameworkCore.PostgreSQL",
                StringComparison.Ordinal);

        if (!postgreSqlProvider)
        {
            return Failure(
                organizationId,
                "compliance.entra.deep_integrity.provider_invalid",
                "Authoritative tenant provider is not PostgreSQL.");
        }

        var healthRows =
            await db
                .Set<ComplianceSourceHealth>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra)
                .OrderByDescending(
                    value =>
                        value.UpdatedAtUtc)
                .ToArrayAsync(
                    cancellationToken);

        var entraRunCount =
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra,
                    cancellationToken);

        var entraBindingCount =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra,
                    cancellationToken);

        var entraObservationCount =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra,
                    cancellationToken);

        var entraCursorCount =
            await db
                .Set<ComplianceSourceSyncCursor>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra,
                    cancellationToken);

        var configuredHealth =
            healthRows
                .FirstOrDefault(
                    value =>
                        value.ConnectionId.HasValue &&
                        value.ConnectionVersionId.HasValue);

        if (configuredHealth is null)
        {
            var unconfiguredIsolationClean =
                entraRunCount == 0 &&
                entraBindingCount == 0 &&
                entraObservationCount == 0 &&
                entraCursorCount == 0;

            return new(
                organizationId,
                Configured: false,
                PostgreSqlProvider: true,
                IsolationClean:
                    unconfiguredIsolationClean,
                HealthHealthy: false,
                RunGroupFound: false,
                CorrelatedRunCount: 0,
                CursorValid: false,
                UserBindingCount: 0,
                GroupBindingCount: 0,
                PrivilegedBindingCount: 0,
                CanonicalReferencesValid:
                    unconfiguredIsolationClean,
                UserObservationCount: 0,
                UserObservationFlagsValid:
                    unconfiguredIsolationClean,
                ServiceAccountSignalUserCount: 0,
                ActiveAutomaticServiceAccountCandidateCount: 0,
                ServiceAccountConsistencyValid:
                    unconfiguredIsolationClean,
                CapabilityPersistenceObserved: false,
                CapabilityBackfillRequired: false,
                CoreIntegrityPassed:
                    unconfiguredIsolationClean,
                Passed:
                    unconfiguredIsolationClean,
                FailureCode:
                    unconfiguredIsolationClean
                        ? null
                        : "compliance.entra.deep_integrity.unconfigured_data_present",
                FailureMessage:
                    unconfiguredIsolationClean
                        ? null
                        : "Unconfigured tenant contains persisted Entra synchronization state.");
        }

        var sourceAuthorityKey =
            configuredHealth.SourceAuthorityKey;

        var connectionId =
            configuredHealth.ConnectionId!.Value;

        var connectionVersionId =
            configuredHealth.ConnectionVersionId!.Value;

        /*
         * A dedicated tenant database must never contain Entra rows
         * attributed to another target Organization.
         */
        var foreignRunCount =
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.TargetOrganizationId !=
                            organizationId,
                    cancellationToken);

        var foreignBindingCount =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.TargetOrganizationId !=
                            organizationId,
                    cancellationToken);

        var foreignObservationCount =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.TargetOrganizationId !=
                            organizationId,
                    cancellationToken);

        var foreignCursorCount =
            await db
                .Set<ComplianceSourceSyncCursor>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.TargetOrganizationId !=
                            organizationId,
                    cancellationToken);

        var isolationClean =
            foreignRunCount == 0 &&
            foreignBindingCount == 0 &&
            foreignObservationCount == 0 &&
            foreignCursorCount == 0;

        var healthHealthy =
            string.Equals(
                configuredHealth.Status,
                ComplianceOperationsSourceHealthStatuses
                    .Healthy,
                StringComparison.Ordinal) &&
            !configuredHealth.ActiveSyncRunId.HasValue &&
            configuredHealth.LastSuccessfulSyncAtUtc.HasValue &&
            configuredHealth.ConsecutiveFailures == 0;

        var successfulManualRuns =
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.ConnectionId ==
                            connectionId &&
                        value.ConnectionVersionId ==
                            connectionVersionId &&
                        value.Status ==
                            ComplianceOperationsSyncRunStatuses
                                .Succeeded &&
                        value.Mode ==
                            ComplianceOperationsSyncModes
                                .Manual &&
                        value.CompletedAtUtc.HasValue)
                .OrderByDescending(
                    value =>
                        value.StartedAtUtc)
                .ToArrayAsync(
                    cancellationToken);

        var correlatedGroups =
            successfulManualRuns
                .Select(
                    value =>
                        new
                        {
                            Run =
                                value,

                            Suffix =
                                value.ScopeKey switch
                                {
                                    ComplianceOperationsSyncScopes.Users =>
                                        ":users",

                                    ComplianceOperationsSyncScopes.Groups =>
                                        ":groups",

                                    ComplianceOperationsSyncScopes.PrivilegedAccess =>
                                        ":privileged",

                                    _ =>
                                        null
                                }
                        })
                .Where(
                    value =>
                        value.Suffix is not null &&
                        value.Run.IdempotencyKey.EndsWith(
                            value.Suffix,
                            StringComparison.Ordinal))
                .Select(
                    value =>
                        new
                        {
                            value.Run,

                            Prefix =
                                value.Run.IdempotencyKey[
                                    ..^value.Suffix!.Length]
                        })
                .GroupBy(
                    value =>
                        value.Prefix,
                    StringComparer.Ordinal)
                .Select(
                    group =>
                        new
                        {
                            Prefix =
                                group.Key,

                            Runs =
                                group
                                    .Select(
                                        value =>
                                            value.Run)
                                    .ToArray()
                        })
                .Where(
                    group =>
                        group.Runs.Length == 3 &&
                        group.Runs.Count(
                            value =>
                                value.ScopeKey ==
                                    ComplianceOperationsSyncScopes
                                        .Users) == 1 &&
                        group.Runs.Count(
                            value =>
                                value.ScopeKey ==
                                    ComplianceOperationsSyncScopes
                                        .Groups) == 1 &&
                        group.Runs.Count(
                            value =>
                                value.ScopeKey ==
                                    ComplianceOperationsSyncScopes
                                        .PrivilegedAccess) == 1)
                .OrderByDescending(
                    group =>
                        group.Runs.Max(
                            value =>
                                value.StartedAtUtc))
                .ToArray();

        var runGroup =
            correlatedGroups.FirstOrDefault();

        if (runGroup is null)
        {
            return new(
                organizationId,
                Configured: true,
                PostgreSqlProvider: true,
                IsolationClean:
                    isolationClean,
                HealthHealthy:
                    healthHealthy,
                RunGroupFound: false,
                CorrelatedRunCount: 0,
                CursorValid: false,
                UserBindingCount: 0,
                GroupBindingCount: 0,
                PrivilegedBindingCount: 0,
                CanonicalReferencesValid: false,
                UserObservationCount: 0,
                UserObservationFlagsValid: false,
                ServiceAccountSignalUserCount: 0,
                ActiveAutomaticServiceAccountCandidateCount: 0,
                ServiceAccountConsistencyValid: false,
                CapabilityPersistenceObserved: false,
                CapabilityBackfillRequired: false,
                CoreIntegrityPassed: false,
                Passed: false,
                FailureCode:
                    "compliance.entra.deep_integrity.run_group_missing",
                FailureMessage:
                    "A correlated successful three-scope Entra Manual run group was not found.");
        }

        var usersRun =
            runGroup.Runs.Single(
                value =>
                    value.ScopeKey ==
                        ComplianceOperationsSyncScopes
                            .Users);

        var privilegedRun =
            runGroup.Runs.Single(
                value =>
                    value.ScopeKey ==
                        ComplianceOperationsSyncScopes
                            .PrivilegedAccess);

        var cursor =
            await db
                .Set<ComplianceSourceSyncCursor>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.ScopeKey ==
                            ComplianceOperationsSyncScopes
                                .Users &&
                        value.ConnectionId ==
                            connectionId &&
                        value.ConnectionVersionId ==
                            connectionVersionId)
                .OrderByDescending(
                    value =>
                        value.UpdatedAtUtc)
                .FirstOrDefaultAsync(
                    cancellationToken);

        /*
         * CursorValue is intentionally not projected or emitted.
         * The non-secret fingerprint is sufficient for this proof.
         */
        var cursorValid =
            cursor is not null &&
            string.Equals(
                cursor.CursorKind,
                UsersCursorKind,
                StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(
                cursor.CursorFingerprint);

        var bindings =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.BindingState ==
                            ComplianceOperationsSourceBindingStates
                                .Bound &&
                        value.CanonicalObjectId.HasValue)
                .ToArrayAsync(
                    cancellationToken);

        var userBindings =
            bindings
                .Where(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .User)
                .ToArray();

        var groupBindings =
            bindings
                .Where(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .Group)
                .ToArray();

        var privilegedBindings =
            bindings
                .Where(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .PrivilegedAssignment)
                .ToArray();

        var userCanonicalIds =
            userBindings
                .Select(
                    value =>
                        value.CanonicalObjectId!.Value)
                .Distinct()
                .ToArray();

        var groupCanonicalIds =
            groupBindings
                .Select(
                    value =>
                        value.CanonicalObjectId!.Value)
                .Distinct()
                .ToArray();

        var privilegedCanonicalIds =
            privilegedBindings
                .Select(
                    value =>
                        value.CanonicalObjectId!.Value)
                .Distinct()
                .ToArray();

        var validUserCanonicalCount =
            userCanonicalIds.Length == 0
                ? 0
                : await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            userCanonicalIds.Contains(
                                value.Id),
                        cancellationToken);

        var validGroupCanonicalCount =
            groupCanonicalIds.Length == 0
                ? 0
                : await db
                    .Set<ComplianceGroup>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            groupCanonicalIds.Contains(
                                value.Id),
                        cancellationToken);

        var validPrivilegedCanonicalCount =
            privilegedCanonicalIds.Length == 0
                ? 0
                : await db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            privilegedCanonicalIds.Contains(
                                value.Id),
                        cancellationToken);

        var canonicalReferencesValid =
            userCanonicalIds.Length > 0 &&
            groupCanonicalIds.Length > 0 &&
            privilegedCanonicalIds.Length > 0 &&
            validUserCanonicalCount ==
                userCanonicalIds.Length &&
            validGroupCanonicalCount ==
                groupCanonicalIds.Length &&
            validPrivilegedCanonicalCount ==
                privilegedCanonicalIds.Length;

        var userObservations =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.SyncRunId ==
                            usersRun.Id &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .User)
                .ToArrayAsync(
                    cancellationToken);

        var userPayloads =
            new List<
                (
                    ComplianceSourceObservation Observation,
                    ComplianceUserObservationPayload Payload
                )>(
                    userObservations.Length);

        var userObservationFlagsValid =
            userObservations.Length > 0;

        foreach (var observation in userObservations)
        {
            ComplianceUserObservationPayload? payload;

            try
            {
                payload =
                    JsonSerializer.Deserialize<
                        ComplianceUserObservationPayload>(
                            observation.NormalizedPayloadJson);
            }
            catch (JsonException)
            {
                payload =
                    null;
            }

            if (
                payload is null ||
                !payload.SignInActivityObserved ||
                !payload.ServiceAccountSignalsObserved)
            {
                userObservationFlagsValid =
                    false;

                continue;
            }

            userPayloads.Add(
                (
                    observation,
                    payload
                ));
        }

        var bindingById =
            userBindings
                .ToDictionary(
                    value =>
                        value.Id);

        var signalUserIds =
            userPayloads
                .Where(
                    value =>
                        value.Payload.ServiceAccountSignals.Count > 0 &&
                        bindingById.ContainsKey(
                            value.Observation.SourceBindingId))
                .Select(
                    value =>
                        bindingById[
                            value.Observation.SourceBindingId]
                            .CanonicalObjectId!.Value)
                .Distinct()
                .ToHashSet();

        var serviceAccountProfiles =
            await db
                .Set<ComplianceServiceAccountProfile>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId)
                .ToArrayAsync(
                    cancellationToken);

        var activeAutomaticCandidates =
            serviceAccountProfiles
                .Where(
                    value =>
                        value.IsActive &&
                        (
                            value.DetectionStatus ==
                                ComplianceOperationsServiceAccountDetectionStatuses
                                    .Possible ||
                            value.DetectionStatus ==
                                ComplianceOperationsServiceAccountDetectionStatuses
                                    .Likely
                        ))
                .ToArray();

        /*
         * CandidateSignalsJson is the canonical persisted output of
         * ComplianceOperationsServiceAccountDetectionService.
         *
         * The User collector contributes supplied signals, but it is not the
         * sole signal authority. The evaluator also derives signals from
         * current canonical relationships such as privileged assignments and
         * configured name-pattern detection.
         */
        var supportedServiceAccountSignalKeys =
            ComplianceOperationsSettingsDefaults
                .ServiceAccountSignalKeys
                .ToHashSet(
                    StringComparer.Ordinal);

        var currentPrivilegedUserIds =
            await db
                .Set<CompliancePrivilegedAssignment>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.IsCurrent)
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .ToArrayAsync(
                    cancellationToken);

        var currentPrivilegedUserIdSet =
            currentPrivilegedUserIds
                .ToHashSet();

        var canonicalUserIdSet =
            userCanonicalIds
                .ToHashSet();

        var serviceAccountConsistencyValid =
            true;

        foreach (var profile in activeAutomaticCandidates)
        {
            string[]? candidateSignals;

            try
            {
                candidateSignals =
                    JsonSerializer.Deserialize<string[]>(
                        profile.CandidateSignalsJson);
            }
            catch (JsonException)
            {
                candidateSignals =
                    null;
            }

            if (
                candidateSignals is null ||
                candidateSignals.Length == 0 ||
                candidateSignals.Any(
                    string.IsNullOrWhiteSpace) ||
                candidateSignals
                    .Distinct(
                        StringComparer.Ordinal)
                    .Count() !=
                        candidateSignals.Length ||
                candidateSignals.Any(
                    signal =>
                        !supportedServiceAccountSignalKeys
                            .Contains(
                                signal)) ||
                !canonicalUserIdSet.Contains(
                    profile.ComplianceUserId))
            {
                serviceAccountConsistencyValid =
                    false;

                continue;
            }

            /*
             * Privileged-assignment is derived independently of the current
             * User observation payload. If persisted as an active candidate
             * signal, require a current canonical privileged assignment.
             */
            if (
                candidateSignals.Contains(
                    "privileged-assignment",
                    StringComparer.Ordinal) &&
                !currentPrivilegedUserIdSet.Contains(
                    profile.ComplianceUserId))
            {
                serviceAccountConsistencyValid =
                    false;
            }
        }
        var capabilityPersistenceObserved =
            string.Equals(
                privilegedRun.CapabilityLimitationCode,
                PimLicenseLimitationCode,
                StringComparison.Ordinal);

        var capabilityBackfillRequired =
            string.IsNullOrWhiteSpace(
                privilegedRun.CapabilityLimitationCode);

        var capabilityStateValid =
            capabilityPersistenceObserved ||
            capabilityBackfillRequired;

        var coreIntegrityPassed =
            isolationClean &&
            healthHealthy &&
            runGroup.Runs.Length == 3 &&
            cursorValid &&
            canonicalReferencesValid &&
            userObservationFlagsValid &&
            serviceAccountConsistencyValid &&
            capabilityStateValid;

        return new(
            organizationId,
            Configured: true,
            PostgreSqlProvider: true,
            IsolationClean:
                isolationClean,
            HealthHealthy:
                healthHealthy,
            RunGroupFound: true,
            CorrelatedRunCount:
                runGroup.Runs.Length,
            CursorValid:
                cursorValid,
            UserBindingCount:
                userBindings.Length,
            GroupBindingCount:
                groupBindings.Length,
            PrivilegedBindingCount:
                privilegedBindings.Length,
            CanonicalReferencesValid:
                canonicalReferencesValid,
            UserObservationCount:
                userObservations.Length,
            UserObservationFlagsValid:
                userObservationFlagsValid,
            ServiceAccountSignalUserCount:
                signalUserIds.Count,
            ActiveAutomaticServiceAccountCandidateCount:
                activeAutomaticCandidates.Length,
            ServiceAccountConsistencyValid:
                serviceAccountConsistencyValid,
            CapabilityPersistenceObserved:
                capabilityPersistenceObserved,
            CapabilityBackfillRequired:
                capabilityBackfillRequired,
            CoreIntegrityPassed:
                coreIntegrityPassed,
            Passed:
                coreIntegrityPassed,
            FailureCode:
                coreIntegrityPassed
                    ? null
                    : "compliance.entra.deep_integrity.failed",
            FailureMessage:
                coreIntegrityPassed
                    ? null
                    : "One or more persisted Entra deep-integrity boundaries failed.");
    }

    private static
        ComplianceEntraDeepIntegrityLiveValidationState
        Failure(
            Guid organizationId,
            string code,
            string message) =>
        new(
            organizationId,
            Configured: false,
            PostgreSqlProvider: false,
            IsolationClean: false,
            HealthHealthy: false,
            RunGroupFound: false,
            CorrelatedRunCount: 0,
            CursorValid: false,
            UserBindingCount: 0,
            GroupBindingCount: 0,
            PrivilegedBindingCount: 0,
            CanonicalReferencesValid: false,
            UserObservationCount: 0,
            UserObservationFlagsValid: false,
            ServiceAccountSignalUserCount: 0,
            ActiveAutomaticServiceAccountCandidateCount: 0,
            ServiceAccountConsistencyValid: false,
            CapabilityPersistenceObserved: false,
            CapabilityBackfillRequired: false,
            CoreIntegrityPassed: false,
            Passed: false,
            FailureCode:
                code,
            FailureMessage:
                message);
}