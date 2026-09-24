using System.Data;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceChangeReviewMaterializationResult(
    int Examined,
    int Materialized,
    int Suppressed,
    int NotificationsCreated);

public sealed record ComplianceChangeReviewRecipientSelection(
    IReadOnlyList<ComplianceSettingsPrincipalReference> Principals,
    string ResolutionSource);

public static class ComplianceChangeReviewMaterializationRules
{
    public static ComplianceChangeReviewRecipientSelection
        SelectRecipients(
            ComplianceNormalizedChange change,
            ComplianceAlertRulesConfiguration alertRules,
            ComplianceResponsibilitiesConfiguration responsibilities)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(alertRules);
        ArgumentNullException.ThrowIfNull(responsibilities);

        var alertRule =
            alertRules.Rules
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.ChangeType,
                            change.ChangeType,
                            StringComparison.Ordinal));

        if (alertRule is null)
        {
            throw new InvalidOperationException(
                $"Alert rule '{change.ChangeType}' was not found in the canonical Compliance Operations alert-rule set.");
        }

        if (!alertRule.IsEnabled)
        {
            return new ComplianceChangeReviewRecipientSelection(
                [],
                ComplianceOperationsChangeReviewRecipientSources
                    .AlertRule);
        }

        if (alertRule.Recipients.Count > 0)
        {
            return new ComplianceChangeReviewRecipientSelection(
                Distinct(
                    alertRule.Recipients),
                ComplianceOperationsChangeReviewRecipientSources
                    .AlertRule);
        }

        var responsibility =
            responsibilities.Areas
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.OperationalArea,
                            change.CategoryKey,
                            StringComparison.Ordinal));

        if (responsibility is null)
        {
            return new ComplianceChangeReviewRecipientSelection(
                [],
                ComplianceOperationsChangeReviewRecipientSources
                    .Responsibility);
        }

        var principals =
            new List<ComplianceSettingsPrincipalReference>();

        if (responsibility.PrimaryReviewer is not null)
        {
            principals.Add(
                responsibility.PrimaryReviewer);
        }

        if (responsibility.BackupReviewer is not null)
        {
            principals.Add(
                responsibility.BackupReviewer);
        }

        principals.AddRange(
            responsibility.ReviewerRoles);

        return new ComplianceChangeReviewRecipientSelection(
            Distinct(principals),
            ComplianceOperationsChangeReviewRecipientSources
                .Responsibility);
    }

    public static bool IsAlertEnabled(
        ComplianceNormalizedChange change,
        ComplianceAlertRulesConfiguration alertRules)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(alertRules);

        var rule =
            alertRules.Rules
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.ChangeType,
                            change.ChangeType,
                            StringComparison.Ordinal));

        if (rule is null)
        {
            throw new InvalidOperationException(
                $"Alert rule '{change.ChangeType}' was not found in the canonical Compliance Operations alert-rule set.");
        }

        return rule.IsEnabled;
    }

    public static string BuildNotificationDedupeKey(
        Guid changeReviewId)
    {
        if (changeReviewId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeReviewId));
        }

        return
            $"compliance-change-review:{changeReviewId:N}";
    }

    public static string BuildTitle(
        ComplianceNormalizedChange change)
    {
        ArgumentNullException.ThrowIfNull(change);

        return
            $"{change.CategoryKey} change: {change.ChangeType}";
    }

    private static IReadOnlyList<
        ComplianceSettingsPrincipalReference>
        Distinct(
            IEnumerable<
                ComplianceSettingsPrincipalReference> principals) =>
        principals
            .GroupBy(
                value =>
                    new
                    {
                        value.Kind,
                        value.OrganizationId,
                        value.Id
                    })
            .Select(
                group =>
                    group.First())
            .ToArray();
}

public static class
    ComplianceChangeReviewMaterializationRetryRules
{
    public const int MaximumAttempts =
        3;

    public static bool IsRetryableSqlState(
        string? sqlState) =>
        string.Equals(
            sqlState,
            "40001",
            StringComparison.Ordinal) ||
        string.Equals(
            sqlState,
            "40P01",
            StringComparison.Ordinal);

    public static bool IsRetryable(
        Exception exception)
    {
        ArgumentNullException.ThrowIfNull(
            exception);

        if (
            exception is PostgresException postgresException &&
            IsRetryableSqlState(
                postgresException.SqlState))
        {
            return true;
        }

        return
            exception.InnerException is not null &&
            IsRetryable(
                exception.InnerException);
    }
}
public sealed class
    ComplianceOperationsChangeReviewMaterializationService
{
private const string AlertRulesDisplayName =
        "Alert Rules";

    private const string ResponsibilitiesDisplayName =
        "Responsibilities";

    private const string NotificationScopeKey =
        "ComplianceOperations";

    private const string NotificationKindKey =
        "ChangeReview";

    private const string NotificationSeverityKey =
        "Information";

    private const string NotificationSourceType =
        ComplianceOperationsChangeReviewNotificationContracts
            .SourceType;

    private const string SystemAccessPath =
        "System";

    private readonly ArtyDbContext _controlDb;
    private readonly
        ComplianceChangeReviewRecipientAuthority
        _recipientAuthority;

    public ComplianceOperationsChangeReviewMaterializationService(
        ArtyDbContext controlDb)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _recipientAuthority =
            new ComplianceChangeReviewRecipientAuthority(
                _controlDb);
    }

    public async Task<
        ComplianceChangeReviewMaterializationResult>
        ProcessPendingAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            int maximumChanges = 100,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (
            maximumChanges < 1 ||
            maximumChanges > 1000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumChanges),
                "Materialization batch size must be between 1 and 1000.");
        }

        var pendingIds =
            await db
                .Set<ComplianceNormalizedChange>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ProcessingState ==
                            ComplianceOperationsNormalizedChangeStates
                                .Pending)
                .OrderBy(
                    value =>
                        value.DetectedAtUtc)
                .ThenBy(
                    value =>
                        value.Id)
                .Select(
                    value =>
                        value.Id)
                .Take(maximumChanges)
                .ToArrayAsync(
                    cancellationToken);

        var examined =
            0;

        var materialized =
            0;

        var suppressed =
            0;

        var notificationsCreated =
            0;

        foreach (var normalizedChangeId in pendingIds)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var result =
                await MaterializeOneWithRetryAsync(
                    db,
                    targetOrganizationId,
                    normalizedChangeId,
                    cancellationToken);

            examined++;

            if (result.Materialized)
            {
                materialized++;
            }

            if (result.Suppressed)
            {
                suppressed++;
            }

            notificationsCreated +=
                result.NotificationsCreated;
        }

        return new(
            examined,
            materialized,
            suppressed,
            notificationsCreated);
    }

    /*
     * STEP240OBR33CR3B_SYNC_RUN_MATERIALIZATION
     *
     * A user-initiated source synchronization must not report success
     * while the normalized changes emitted by those completed sync runs
     * are still waiting for the periodic materialization worker.
     *
     * Scope this direct handoff by authoritative target + SyncRunId.
     * The periodic worker remains the durable fallback for event-driven
     * changes, automation changes, crash recovery, and unrelated backlog.
     */
    public async Task<ComplianceChangeReviewMaterializationResult>
        ProcessPendingForSyncRunsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyCollection<Guid> syncRunIds,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            syncRunIds);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        var normalizedSyncRunIds =
            syncRunIds
                .Where(
                    value =>
                        value != Guid.Empty)
                .Distinct()
                .ToArray();

        if (normalizedSyncRunIds.Length == 0)
        {
            return new(
                0,
                0,
                0,
                0);
        }

        var pendingIds =
            await (
                from change in db
                    .Set<ComplianceNormalizedChange>()
                    .AsNoTracking()
                join observation in db
                    .Set<ComplianceSourceObservation>()
                    .AsNoTracking()
                    on change.TriggerObservationId
                    equals (Guid?)observation.Id
                where
                    change.TargetOrganizationId ==
                        targetOrganizationId &&
                    change.ProcessingState ==
                        ComplianceOperationsNormalizedChangeStates
                            .Pending &&
                    observation.TargetOrganizationId ==
                        targetOrganizationId &&
                    observation.SyncRunId.HasValue &&
                    normalizedSyncRunIds.Contains(
                        observation.SyncRunId.Value)
                orderby
                    change.DetectedAtUtc,
                    change.Id
                select change.Id)
                .ToArrayAsync(
                    cancellationToken);

        var examined =
            0;

        var materialized =
            0;

        var suppressed =
            0;

        var notificationsCreated =
            0;

        foreach (var normalizedChangeId in pendingIds)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var result =
                await MaterializeOneWithRetryAsync(
                    db,
                    targetOrganizationId,
                    normalizedChangeId,
                    cancellationToken);

            examined++;

            if (result.Materialized)
            {
                materialized++;
            }

            if (result.Suppressed)
            {
                suppressed++;
            }

            notificationsCreated +=
                result.NotificationsCreated;
        }

        return new(
            examined,
            materialized,
            suppressed,
            notificationsCreated);
    }
    private async Task<MaterializeOneResult>
        MaterializeOneWithRetryAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid normalizedChangeId,
            CancellationToken cancellationToken)
    {
        Exception? finalException =
            null;

        for (
            var attempt = 1;
            attempt <=
                ComplianceChangeReviewMaterializationRetryRules
                    .MaximumAttempts;
            attempt++)
        {
            try
            {
                return await MaterializeOneAsync(
                    db,
                    targetOrganizationId,
                    normalizedChangeId,
                    cancellationToken);
            }
            catch (
                ComplianceOperationsClassificationLineageException
                    exception)
                when (
                    !cancellationToken
                        .IsCancellationRequested)
            {
                /*
                 * STEP240OBR33CR3D_POISON_PILL_ISOLATION
                 *
                 * The normalized change is already durable, but its
                 * historical classification lineage is irreconcilable.
                 * Mark only that deterministic work item Failed so a
                 * single stale/corrupt historical row cannot starve
                 * unrelated source-driven Change Reviews.
                 *
                 * Do not catch other InvalidOperationException values:
                 * infrastructure/configuration/programming failures
                 * remain fail-fast.
                 */
                await MarkDeterministicFailureAsync(
                    db,
                    targetOrganizationId,
                    normalizedChangeId,
                    exception.Code,
                    cancellationToken);

                return MaterializeOneResult.NoOp;
            }
            catch (Exception exception)
                when (
                    !cancellationToken
                        .IsCancellationRequested &&
                    ComplianceChangeReviewMaterializationRetryRules
                        .IsRetryable(
                            exception))
            {
                finalException =
                    exception;

                db.ChangeTracker.Clear();

                if (
                    attempt <
                    ComplianceChangeReviewMaterializationRetryRules
                        .MaximumAttempts)
                {
                    await Task.Delay(
                        TimeSpan.FromMilliseconds(
                            25 * attempt),
                        cancellationToken);
                }
            }
        }

        throw new InvalidOperationException(
            "Serializable Change Review materialization did not converge after the allowed retry attempts.",
            finalException);
    }
    private static async Task MarkDeterministicFailureAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid normalizedChangeId,
        string failureCode,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            targetOrganizationId == Guid.Empty ||
            normalizedChangeId == Guid.Empty ||
            string.IsNullOrWhiteSpace(
                failureCode))
        {
            throw new ArgumentException(
                "Deterministic Change Review failure coordinates are invalid.");
        }

        /*
         * MaterializeOneAsync owns a SERIALIZABLE transaction. By the
         * time control reaches this helper the failed transaction has
         * unwound/disposed. Clear all tracked state before reloading the
         * durable normalized change.
         */
        db.ChangeTracker.Clear();

        var change =
            await db
                .Set<ComplianceNormalizedChange>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            normalizedChangeId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ProcessingState ==
                            ComplianceOperationsNormalizedChangeStates
                                .Pending,
                    cancellationToken);

        if (change is null)
        {
            return;
        }

        change.ProcessingState =
            ComplianceOperationsNormalizedChangeStates
                .Failed;

        change.ProcessingFailureCode =
            failureCode.Trim();

        change.ProcessedAtUtc =
            DateTime.UtcNow;

        change.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync(
            cancellationToken);

        db.ChangeTracker.Clear();
    }
    private async Task<MaterializeOneResult>
        MaterializeOneAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid normalizedChangeId,
            CancellationToken cancellationToken)
    {
        /*
         * SERIALIZABLE protects the semantic duplicate predicate below.
         * If independent event and reconciliation paths attempt to
         * materialize the same semantic transition concurrently,
         * PostgreSQL will force one transaction to retry rather than
         * permit two Change Reviews to commit from the same transition.
         */
        await using var transaction =
            await db.Database
                .BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

        var change =
            await db
                .Set<ComplianceNormalizedChange>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            normalizedChangeId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (
            change is null ||
            change.ProcessingState !=
                ComplianceOperationsNormalizedChangeStates
                    .Pending)
        {
            await transaction.RollbackAsync(
                cancellationToken);

            return MaterializeOneResult.NoOp;
        }

        // STEP240GCF_AUTOMATION_LINEAGE_DEDUPE
        var duplicateMaterialized =
            await IsSemanticDuplicateAsync(
                db,
                change,
                targetOrganizationId,
                cancellationToken);
        if (duplicateMaterialized)
        {
            MarkSuppressed(
                change,
                "semantic-transition-duplicate");

            await db.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return MaterializeOneResult.SuppressedResult;
        }

        var settings =
            new ComplianceOperationsSettingsTenantService(
                db);

        var alertRulesSection =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .AlertRules,
                AlertRulesDisplayName,
                cancellationToken);

        var responsibilitiesSection =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .Responsibilities,
                ResponsibilitiesDisplayName,
                cancellationToken);

        var alertRules =
            alertRulesSection.Configuration
                .Deserialize<
                    ComplianceAlertRulesConfiguration>(
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new InvalidOperationException(
                "Compliance Operations alert-rule settings could not be deserialized.");

        var responsibilities =
            responsibilitiesSection.Configuration
                .Deserialize<
                    ComplianceResponsibilitiesConfiguration>(
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new InvalidOperationException(
                "Compliance Operations responsibility settings could not be deserialized.");

        if (
            !ComplianceChangeReviewMaterializationRules
                .IsAlertEnabled(
                    change,
                    alertRules))
        {
            MarkSuppressed(
                change,
                "alert-rule-disabled");

            await db.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return MaterializeOneResult.SuppressedResult;
        }

        var recipientSelection =
            ComplianceChangeReviewMaterializationRules
                .SelectRecipients(
                    change,
                    alertRules,
                    responsibilities);

        var recipientUsers =
            await _recipientAuthority
                .ResolveEligibleUsersAsync(
                    recipientSelection.Principals,
                    targetOrganizationId,
                    change.CategoryKey,
                    cancellationToken);

        var assignedReviewerUserId =
            await ResolveAssignedReviewerAsync(
                change,
                responsibilities,
                cancellationToken);

        var friendlyNumber =
            await TargetFriendlyNumberAllocator
                .AllocateAsync(
                    db,
                    TargetFriendlyNumberPrefixes
                        .ChangeReview,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        var review =
            new ComplianceChangeReview
            {
                TargetOrganizationId =
                    targetOrganizationId,

                FriendlyNumber =
                    friendlyNumber,

                NormalizedChangeId =
                    change.Id,

                ChangeType =
                    change.ChangeType,

                CategoryKey =
                    change.CategoryKey,

                SubjectObjectKind =
                    change.SubjectObjectKind,

                SubjectObjectId =
                    change.SubjectObjectId,

                AutomationConditionId =
                    change.AutomationConditionId,

                SoftwareGovernanceHistoryId =
                    change.SoftwareGovernanceHistoryId,

                ServiceAccountGovernanceHistoryId =
                    change.ServiceAccountGovernanceHistoryId,

                // STEP240OBR32FC1_COPY_CLASSIFICATION_LINEAGE
                UserClassificationHistoryId = change.UserClassificationHistoryId,
                DeviceClassificationHistoryId = change.DeviceClassificationHistoryId,


                Title =
                    ComplianceChangeReviewMaterializationRules
                        .BuildTitle(
                            change),

                SourceKey =
                    change.SourceKey,

                SourceAuthorityKey =
                    change.SourceAuthorityKey,

                SourceBindingId =
                    change.SourceBindingId,

                BeforeObservationId =
                    change.BeforeObservationId,

                TriggerObservationId =
                    change.TriggerObservationId,

                DetectedAtUtc =
                    change.DetectedAtUtc,

                BeforeSnapshotJson =
                    change.BeforeSnapshotJson,

                AfterSnapshotJson =
                    change.AfterSnapshotJson,

                Status =
                    ComplianceOperationsChangeReviewStatuses
                        .Pending,

                AssignedReviewerUserId =
                    assignedReviewerUserId,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now
            };

        db.Set<ComplianceChangeReview>()
            .Add(review);

        // STEP240OBR32FC1_LINK_CLASSIFICATION_REVIEW
        if (ComplianceOperationsClassificationChangeContracts.HasClassificationReference(change))
        {
            await ComplianceOperationsClassificationChangeContracts.AttachReviewAsync(
                db, targetOrganizationId, change, review, cancellationToken);
        }


        foreach (
            var principal
            in recipientSelection.Principals)
        {
            db.Set<ComplianceChangeReviewRecipient>()
                .Add(
                    new ComplianceChangeReviewRecipient
                    {
                        TargetOrganizationId =
                            targetOrganizationId,

                        ChangeReviewId =
                            review.Id,

                        PrincipalKind =
                            principal.Kind,

                        PrincipalOrganizationId =
                            principal.OrganizationId,

                        PrincipalId =
                            principal.Id,

                        ResolutionSource =
                            recipientSelection
                                .ResolutionSource,

                        CreatedAtUtc =
                            now
                    });
        }

        var dedupeKey =
            ComplianceChangeReviewMaterializationRules
                .BuildNotificationDedupeKey(
                    review.Id);

        foreach (var recipientUserId in recipientUsers)
        {
            db.Set<TenantNotification>()
                .Add(
                    new TenantNotification
                    {
                        TargetOrganizationId =
                            targetOrganizationId,

                        RecipientUserId =
                            recipientUserId,

                        AssessmentId =
                            null,

                        ScopeKey =
                            NotificationScopeKey,

                        KindKey =
                            NotificationKindKey,

                        SeverityKey =
                            NotificationSeverityKey,

                        Title =
                            $"{friendlyNumber} — {review.Title}",

                        Body =
                            $"A Compliance Operations change requires review. Source: {change.SourceKey}.",

                        SourceType =
                            NotificationSourceType,

                        SourceId =
                            review.Id,

                        SourceVersionId =
                            null,

                        SourceStableKey =
                            friendlyNumber,

                        DedupeKey =
                            dedupeKey,

                        AvailableAtUtc =
                            now,

                        ExpiresAtUtc =
                            null,

                        ReadAtUtc =
                            null,

                        DismissedAtUtc =
                            null,

                        WithdrawnAtUtc =
                            null,

                        ActorOrganizationId =
                            null,

                        AccessPath =
                            SystemAccessPath,

                        Designation =
                            null,

                        AccessGrantId =
                            null,

                        CreatedAtUtc =
                            now,

                        UpdatedAtUtc =
                            null,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    });
        }

        db.Set<ComplianceChangeReviewEvent>()
            .Add(
                new ComplianceChangeReviewEvent
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    ChangeReviewId =
                        review.Id,

                    EventType =
                        ComplianceOperationsChangeReviewEventTypes
                            .Generated,

                    UserId =
                        null,

                    ActorOrganizationId =
                        null,

                    AccessPath =
                        SystemAccessPath,

                    Designation =
                        null,

                    AccessGrantId =
                        null,

                    Reason =
                        null,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                normalizedChangeId =
                                    change.Id,

                                change.TransitionFingerprint,

                                recipientResolutionSource =
                                    recipientSelection
                                        .ResolutionSource,

                                configuredPrincipalCount =
                                    recipientSelection
                                        .Principals
                                        .Count,

                                resolvedUserCount =
                                    recipientUsers.Count
                            }),

                    OccurredAtUtc =
                        now
                });

        change.ProcessingState =
            ComplianceOperationsNormalizedChangeStates
                .Materialized;

        change.ProcessingFailureCode =
            null;

        change.ProcessedAtUtc =
            now;

        change.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        return new MaterializeOneResult(
            Materialized: true,
            Suppressed: false,
            NotificationsCreated:
                recipientUsers.Count);
    }

    private static async Task<bool>
        IsSemanticDuplicateAsync(
            TenantDbContext db,
            ComplianceNormalizedChange change,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {

        // STEP240OBR32FC1_VALIDATE_CLASSIFICATION_HISTORY
        if (ComplianceOperationsClassificationChangeContracts.HasClassificationReference(change))
        {
            await ComplianceOperationsClassificationChangeContracts.ValidatePersistedAsync(
                db, targetOrganizationId, change, cancellationToken);
            return false;
        }

        var hasSourceBinding =
            change.SourceBindingId.HasValue;

        var hasTriggerObservation =
            change.TriggerObservationId.HasValue;

        if (hasSourceBinding != hasTriggerObservation)
        {
            throw new InvalidOperationException(
                "Normalized Change source lineage is incomplete.");
        }

        if (!hasSourceBinding)
        {
            if (
                !ComplianceOperationsAutomationChangeContracts
                    .IsAutomationLineage(
                        change) &&
                !ComplianceOperationsGovernanceChangeContracts
                    .IsSoftwareGovernanceLineage(
                        change) &&
                !ComplianceOperationsServiceAccountGovernanceChangeContracts
                    .IsServiceAccountGovernanceLineage(
                        change))
            {
                throw new InvalidOperationException(
                    "Source-free normalized Changes require canonical automation-condition, Software governance-history, or Service Account governance-history lineage.");
            }

            return false;
        }

        if (change.AutomationConditionId.HasValue)
        {
            throw new InvalidOperationException(
                "Source-driven normalized Changes cannot also reference an automation condition.");
        }

        var sourceBindingId =
            change.SourceBindingId!.Value;

        var triggerObservationId =
            change.TriggerObservationId!.Value;

        var triggerObservation =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            triggerObservationId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        var priorSameTypeChange =
            await db
                .Set<ComplianceNormalizedChange>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&

                        value.Id !=
                            change.Id &&

                        value.SourceBindingId ==
                            sourceBindingId &&

                        !value.AutomationConditionId.HasValue &&

                        !value.SoftwareGovernanceHistoryId.HasValue &&
                            !value.ServiceAccountGovernanceHistoryId.HasValue &&

                        // STEP240OBR32FC1_SOURCE_DEDUPE_EXCLUDES_CLASSIFICATION
                        !value.UserClassificationHistoryId.HasValue &&
                        !value.DeviceClassificationHistoryId.HasValue &&


                        value.TriggerObservationId.HasValue &&

                        value.SubjectObjectId ==
                            change.SubjectObjectId &&

                        value.ChangeType ==
                            change.ChangeType &&

                        (
                            value.ProcessingState ==
                                ComplianceOperationsNormalizedChangeStates
                                    .Materialized
                            ||
                            value.ProcessingState ==
                                ComplianceOperationsNormalizedChangeStates
                                    .Suppressed
                        ) &&

                        value.DetectedAtUtc <=
                            change.DetectedAtUtc)
                .OrderByDescending(
                    value =>
                        value.DetectedAtUtc)
                .ThenByDescending(
                    value =>
                        value.CreatedAtUtc)
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.TriggerObservationId
                        })
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (priorSameTypeChange is null)
        {
            return false;
        }

        if (!priorSameTypeChange.TriggerObservationId.HasValue)
        {
            throw new InvalidOperationException(
                "Source-driven normalized Change history has invalid trigger-observation lineage.");
        }

        var priorTriggerObservation =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            priorSameTypeChange
                                .TriggerObservationId
                                .Value &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (
            !string.Equals(
                priorTriggerObservation.ContentFingerprint,
                triggerObservation.ContentFingerprint,
                StringComparison.Ordinal))
        {
            return false;
        }

        var lowerIngestedAtUtc =
            priorTriggerObservation.IngestedAtUtc <=
            triggerObservation.IngestedAtUtc
                ? priorTriggerObservation.IngestedAtUtc
                : triggerObservation.IngestedAtUtc;

        var upperIngestedAtUtc =
            priorTriggerObservation.IngestedAtUtc <=
            triggerObservation.IngestedAtUtc
                ? triggerObservation.IngestedAtUtc
                : priorTriggerObservation.IngestedAtUtc;

        var interveningDifferentState =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&

                        value.SourceBindingId ==
                            sourceBindingId &&

                        value.Id !=
                            priorTriggerObservation.Id &&

                        value.Id !=
                            triggerObservation.Id &&

                        value.IngestedAtUtc >=
                            lowerIngestedAtUtc &&

                        value.IngestedAtUtc <=
                            upperIngestedAtUtc &&

                        value.ContentFingerprint !=
                            triggerObservation.ContentFingerprint,
                    cancellationToken);

        return !interveningDifferentState;
    }
    private async Task<Guid?>
        ResolveAssignedReviewerAsync(
            ComplianceNormalizedChange change,
            ComplianceResponsibilitiesConfiguration responsibilities,
            CancellationToken cancellationToken)
    {
        var responsibility =
            responsibilities.Areas
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.OperationalArea,
                            change.CategoryKey,
                            StringComparison.Ordinal));

        if (responsibility is null)
        {
            return null;
        }

        /*
         * STEP240EEB_LIVE_ASSIGNMENT_AUTHORITY
         *
         * Roles remain routing principals and never become automatic
         * AssignedReviewerUserId values. Explicit primary/backup users
         * must independently retain current effective target authority.
         */
        if (
            await _recipientAuthority
                .IsEligibleExplicitUserAsync(
                    responsibility.PrimaryReviewer,
                    change.TargetOrganizationId,
                    change.CategoryKey,
                    cancellationToken))
        {
            return responsibility
                .PrimaryReviewer!
                .Id;
        }

        if (
            await _recipientAuthority
                .IsEligibleExplicitUserAsync(
                    responsibility.BackupReviewer,
                    change.TargetOrganizationId,
                    change.CategoryKey,
                    cancellationToken))
        {
            return responsibility
                .BackupReviewer!
                .Id;
        }

        return null;
    }
    private static void MarkSuppressed(
        ComplianceNormalizedChange change,
        string reason)
    {
        change.ProcessingState =
            ComplianceOperationsNormalizedChangeStates
                .Suppressed;

        change.ProcessingFailureCode =
            reason;

        change.ProcessedAtUtc =
            DateTime.UtcNow;

        change.ConcurrencyToken =
            Guid.NewGuid();
    }

    private sealed record MaterializeOneResult(
        bool Materialized,
        bool Suppressed,
        int NotificationsCreated)
    {
        public static MaterializeOneResult NoOp { get; } =
            new(
                false,
                false,
                0);

        public static MaterializeOneResult
            SuppressedResult { get; } =
            new(
                false,
                true,
                0);
    }
}
