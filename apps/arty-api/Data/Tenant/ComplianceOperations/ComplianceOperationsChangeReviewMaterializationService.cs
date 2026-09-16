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
        "ComplianceChangeReview";

    private const string SystemAccessPath =
        "System";

    private readonly ArtyDbContext _controlDb;

    public ComplianceOperationsChangeReviewMaterializationService(
        ArtyDbContext controlDb)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));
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

        var triggerObservation =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            change.TriggerObservationId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        /*
         * Semantic duplicate authority is the canonical observation
         * stream, not a permanently unique historical transition
         * fingerprint and not a time window.
         *
         * Find the latest already-processed normalized transition of
         * the same type for the same source-bound subject. If that
         * transition reached the same observed source state, suppress
         * the candidate only when no intervening source observation
         * demonstrates a different state.
         *
         * Therefore:
         *
         *   A -> reconciliation(A)       = duplicate
         *   A -> A hours/days later      = duplicate
         *   A -> B -> A                  = legitimate new transition
         *
         * Different change types produced by the same observation do
         * not interfere with one another.
         */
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
                            change.SourceBindingId &&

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

        var duplicateMaterialized =
            false;

        if (priorSameTypeChange is not null)
        {
            var priorTriggerObservation =
                await db
                    .Set<ComplianceSourceObservation>()
                    .AsNoTracking()
                    .SingleAsync(
                        value =>
                            value.Id ==
                                priorSameTypeChange
                                    .TriggerObservationId &&
                            value.TargetOrganizationId ==
                                targetOrganizationId,
                        cancellationToken);

            if (
                string.Equals(
                    priorTriggerObservation
                        .ContentFingerprint,
                    triggerObservation
                        .ContentFingerprint,
                    StringComparison.Ordinal))
            {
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
                                    change.SourceBindingId &&

                                value.Id !=
                                    priorTriggerObservation.Id &&

                                value.Id !=
                                    triggerObservation.Id &&

                                value.IngestedAtUtc >=
                                    lowerIngestedAtUtc &&

                                value.IngestedAtUtc <=
                                    upperIngestedAtUtc &&

                                value.ContentFingerprint !=
                                    triggerObservation
                                        .ContentFingerprint,
                            cancellationToken);

                duplicateMaterialized =
                    !interveningDifferentState;
            }
        }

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
            await ResolveRecipientUsersAsync(
                recipientSelection.Principals,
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

    private async Task<IReadOnlyList<Guid>>
        ResolveRecipientUsersAsync(
            IReadOnlyList<
                ComplianceSettingsPrincipalReference> principals,
            CancellationToken cancellationToken)
    {
        if (principals.Count == 0)
        {
            return [];
        }

        var result =
            new HashSet<Guid>();

        foreach (var principal in principals)
        {
            if (
                string.Equals(
                    principal.Kind,
                    ComplianceSettingsPrincipalKinds.User,
                    StringComparison.Ordinal))
            {
                var userId =
                    principal.Id.ToString("D");

                var active =
                    await _controlDb
                        .OrganizationMemberships
                        .AsNoTracking()
                        .AnyAsync(
                            value =>
                                value.OrganizationId ==
                                    principal.OrganizationId &&
                                value.UserId ==
                                    userId &&
                                value.User.IsActive &&
                                value.Organization.IsActive,
                            cancellationToken);

                if (active)
                {
                    result.Add(
                        principal.Id);
                }

                continue;
            }

            if (
                string.Equals(
                    principal.Kind,
                    ComplianceSettingsPrincipalKinds.Role,
                    StringComparison.Ordinal))
            {
                var userIds =
                    await _controlDb
                        .OrganizationMemberships
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.OrganizationId ==
                                    principal.OrganizationId &&
                                value.RoleId ==
                                    principal.Id &&
                                value.User.IsActive &&
                                value.Organization.IsActive)
                        .Select(
                            value =>
                                value.UserId)
                        .ToArrayAsync(
                            cancellationToken);

                foreach (var value in userIds)
                {
                    if (
                        Guid.TryParse(
                            value,
                            out var userId))
                    {
                        result.Add(
                            userId);
                    }
                }

                continue;
            }

            throw new InvalidOperationException(
                $"Unsupported Compliance Operations recipient principal kind '{principal.Kind}'.");
        }

        return result
            .OrderBy(
                value =>
                    value)
            .ToArray();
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

        if (
            await IsActiveUserPrincipalAsync(
                responsibility.PrimaryReviewer,
                cancellationToken))
        {
            return responsibility
                .PrimaryReviewer!
                .Id;
        }

        if (
            await IsActiveUserPrincipalAsync(
                responsibility.BackupReviewer,
                cancellationToken))
        {
            return responsibility
                .BackupReviewer!
                .Id;
        }

        foreach (
            var role
            in responsibility.ReviewerRoles)
        {
            var firstMember =
                await ResolveFirstRoleMemberAsync(
                    role,
                    cancellationToken);

            if (firstMember.HasValue)
            {
                return firstMember.Value;
            }
        }

        return null;
    }

    private async Task<bool>
        IsActiveUserPrincipalAsync(
            ComplianceSettingsPrincipalReference? principal,
            CancellationToken cancellationToken)
    {
        if (
            principal is null ||
            !string.Equals(
                principal.Kind,
                ComplianceSettingsPrincipalKinds.User,
                StringComparison.Ordinal))
        {
            return false;
        }

        var userId =
            principal.Id.ToString("D");

        return await _controlDb
            .OrganizationMemberships
            .AsNoTracking()
            .AnyAsync(
                value =>
                    value.OrganizationId ==
                        principal.OrganizationId &&
                    value.UserId ==
                        userId &&
                    value.User.IsActive &&
                    value.Organization.IsActive,
                cancellationToken);
    }

    private async Task<Guid?>
        ResolveFirstRoleMemberAsync(
            ComplianceSettingsPrincipalReference role,
            CancellationToken cancellationToken)
    {
        if (
            !string.Equals(
                role.Kind,
                ComplianceSettingsPrincipalKinds.Role,
                StringComparison.Ordinal))
        {
            return null;
        }

        var userIds =
            await _controlDb
                .OrganizationMemberships
                .AsNoTracking()
                .Where(
                    value =>
                        value.OrganizationId ==
                            role.OrganizationId &&
                        value.RoleId ==
                            role.Id &&
                        value.User.IsActive &&
                        value.Organization.IsActive)
                .Select(
                    value =>
                        value.UserId)
                .OrderBy(
                    value =>
                        value)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var value in userIds)
        {
            if (
                Guid.TryParse(
                    value,
                    out var userId))
            {
                return userId;
            }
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