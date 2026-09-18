using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class
    ComplianceOperationsFindingNotificationContracts
{
    public const string SourceType =
        "ComplianceOperationsFinding";

    public const string ScopeKey =
        "ComplianceOperations";

    public const string KindKey =
        "Finding";

    public const string SeverityKey =
        "Information";

    public const string SystemAccessPath =
        "System";

    /*
     * Immutable Finding-history action for live responsibility
     * routing. The configured principal remains provenance only;
     * this event records the live authorization result.
     */
    public const string RoutingAuditAction =
        "AutomationResponsibilityRoutingEvaluated";

    public const int RoutingAuditSchemaVersion =
        1;

    public const string RoutingDecisionAuthorizedRecipientsResolved =
        "AuthorizedRecipientsResolved";

    public const string RoutingDecisionNoAuthorizedRecipients =
        "NoAuthorizedRecipients";

    public const string RoutingDecisionAssessmentScoped =
        "AssessmentScopedFinding";

    public const string RoutingDecisionArchived =
        "FindingArchived";

    public const string RoutingDecisionClosed =
        "FindingClosed";

    public const string RoutingDecisionUnsupportedSource =
        "UnsupportedFindingSource";

    public const string RoutingDecisionPrincipalOrganizationMissing =
        "AssignedPrincipalOrganizationMissing";

    public const string RoutingDecisionPrincipalMissing =
        "AssignedPrincipalMissing";

    public const string RoutingDecisionPrincipalKindUnsupported =
        "AssignedPrincipalKindUnsupported";

    public const string RoutingDecisionLineageMissing =
        "MissingAutomationLineage";

    public const string RoutingDecisionLineageAmbiguous =
        "AmbiguousAutomationLineage";

    public const string RoutingDecisionConditionInactive =
        "AutomationConditionInactive";

    public const string RoutingDecisionRuleUnsupported =
        "UnsupportedAutomationRule";

    public static string BuildDedupeKey(
        Guid findingId)
    {
        if (findingId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(findingId));
        }

        return
            $"compliance-finding:{findingId:N}";
    }

    public static string? SubjectForRule(
        string? ruleKey) =>
        ruleKey switch
        {
            ComplianceOperationsAutomationRuleKeys
                .DeviceMissingRequiredCoverage =>
                ComplianceOperationsAutomationFindingContracts
                    .DeviceResponsibilityArea,

            ComplianceOperationsAutomationRuleKeys
                .DeviceInactive =>
                ComplianceOperationsAutomationFindingContracts
                    .DeviceResponsibilityArea,

            ComplianceOperationsAutomationRuleKeys
                .SoftwareUnauthorizedInstallation =>
                ComplianceOperationsAutomationFindingContracts
                    .SoftwareResponsibilityArea,

            _ =>
                null
        };
}

public sealed record
    ComplianceOperationsFindingNotificationResult(
        int Examined,
        int AuthorityEvaluations,
        int NotificationsCreated,
        int NotificationsWithdrawn,
        int NotificationsReactivated,
        int RoutingAuditsCreated);

public sealed class
    ComplianceOperationsFindingNotificationService
{
    private readonly Func<
        IReadOnlyList<ComplianceSettingsPrincipalReference>,
        Guid,
        string,
        CancellationToken,
        Task<IReadOnlyList<Guid>>>
        _resolveEligibleUsers;

    public ComplianceOperationsFindingNotificationService(
        ComplianceOperationsRecipientAuthority
            recipientAuthority)
        : this(
            recipientAuthority is not null
                ? recipientAuthority.ResolveEligibleUsersAsync
                : throw new ArgumentNullException(
                    nameof(recipientAuthority)))
    {
    }

    /*
     * Public resolver constructor intentionally supports deterministic
     * tenant-side reconciliation tests without manufacturing control
     * plane memberships or bypassing production authorization.
     *
     * Production callers use the authority-based constructor above.
     */
    public ComplianceOperationsFindingNotificationService(
        Func<
            IReadOnlyList<ComplianceSettingsPrincipalReference>,
            Guid,
            string,
            CancellationToken,
            Task<IReadOnlyList<Guid>>>
            resolveEligibleUsers)
    {
        _resolveEligibleUsers =
            resolveEligibleUsers ??
            throw new ArgumentNullException(
                nameof(resolveEligibleUsers));
    }

    public async Task<
        ComplianceOperationsFindingNotificationResult>
        ProcessAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime nowUtc,
            int maximumFindings = 100,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Finding notification reconciliation time must be UTC.",
                nameof(nowUtc));
        }

        if (
            maximumFindings < 1 ||
            maximumFindings > 1000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumFindings),
                "Finding notification batch size must be between 1 and 1000.");
        }

        /*
         * Existing live notifications receive first priority so a
         * revoked membership/grant cannot remain visible merely because
         * there are newer Findings waiting for first materialization.
         */
        var activeNotifications =
            await db
                .Set<TenantNotification>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceType ==
                            ComplianceOperationsFindingNotificationContracts
                                .SourceType &&
                        !value.WithdrawnAtUtc.HasValue)
                .OrderBy(
                    value =>
                        value.SourceId)
                .ThenBy(
                    value =>
                        value.RecipientUserId)
                .ToArrayAsync(
                    cancellationToken);

        var notificationsWithdrawn =
            0;

        /*
         * A notification emitted by this service must always identify
         * its canonical Finding. Malformed historical rows fail closed.
         */
        foreach (
            var malformed
            in activeNotifications.Where(
                value =>
                    !value.SourceId.HasValue ||
                    value.SourceId.Value ==
                        Guid.Empty))
        {
            malformed.WithdrawnAtUtc =
                nowUtc;

            malformed.UpdatedAtUtc =
                nowUtc;

            malformed.ConcurrencyToken =
                Guid.NewGuid();

            notificationsWithdrawn++;
        }

        var existingSourceIds =
            activeNotifications
                .Where(
                    value =>
                        value.SourceId.HasValue &&
                        value.SourceId.Value !=
                            Guid.Empty)
                .Select(
                    value =>
                        value.SourceId!.Value)
                .Distinct()
                .OrderBy(
                    value =>
                        value)
                .Take(
                    maximumFindings)
                .ToArray();

        var remainingCapacity =
            maximumFindings -
            existingSourceIds.Length;

        Guid[] newCandidateIds =
            [];

        if (remainingCapacity > 0)
        {
            newCandidateIds =
                await (
                        from condition in
                            db.Set<ComplianceAutomationCondition>()
                                .AsNoTracking()
                        join finding in
                            db.Set<AssessmentFinding>()
                                .AsNoTracking()
                            on condition.FindingId
                            equals (Guid?)finding.Id
                        where
                            condition.TargetOrganizationId ==
                                targetOrganizationId &&
                            condition.State ==
                                ComplianceOperationsAutomationConditionStates
                                    .Active &&
                            finding.AssessmentId ==
                                null &&
                            finding.SourceType ==
                                ComplianceOperationsAutomationFindingContracts
                                    .SourceType &&
                            !finding.IsArchived &&
                            finding.LifecycleState !=
                                FindingLifecycleStates.Closed &&
                            finding.AssignedPrincipalKind !=
                                null &&
                            finding.AssignedPrincipalOrganizationId
                                .HasValue &&
                            finding.AssignedPrincipalId
                                .HasValue &&
                            !existingSourceIds.Contains(
                                finding.Id)
                        orderby
                            finding.CreatedAtUtc,
                            finding.Id
                        select finding.Id
                    )
                    .Distinct()
                    .Take(
                        remainingCapacity)
                    .ToArrayAsync(
                        cancellationToken);
        }

        var findingIds =
            existingSourceIds
                .Concat(
                    newCandidateIds)
                .Distinct()
                .Take(
                    maximumFindings)
                .ToArray();

        if (findingIds.Length == 0)
        {
            if (notificationsWithdrawn > 0)
            {
                await db.SaveChangesAsync(
                    cancellationToken);
            }

            return new(
                0,
                0,
                0,
                notificationsWithdrawn,
                0,
                0);
        }

        var findings =
            await db
                .Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        findingIds.Contains(
                            value.Id))
                .ToArrayAsync(
                    cancellationToken);

        var findingsById =
            findings.ToDictionary(
                value =>
                    value.Id);

        var conditions =
            await db
                .Set<ComplianceAutomationCondition>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.FindingId.HasValue &&
                        findingIds.Contains(
                            value.FindingId.Value))
                .OrderBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var conditionsByFindingId =
            conditions
                .GroupBy(
                    value =>
                        value.FindingId!.Value)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.ToArray());

        /*
         * Load withdrawn rows as well. If authority later becomes live
         * again, the same durable notification row is reactivated rather
         * than manufacturing a duplicate dedupe identity.
         */
        var existingNotifications =
            await db
                .Set<TenantNotification>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceType ==
                            ComplianceOperationsFindingNotificationContracts
                                .SourceType &&
                        value.SourceId.HasValue &&
                        findingIds.Contains(
                            value.SourceId.Value))
                .OrderBy(
                    value =>
                        value.SourceId)
                .ThenBy(
                    value =>
                        value.RecipientUserId)
                .ToArrayAsync(
                    cancellationToken);

        var notificationsByFindingId =
            existingNotifications
                .GroupBy(
                    value =>
                        value.SourceId!.Value)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.ToArray());

        /*
         * STEP240GHD2_IMMUTABLE_ROUTING_DECISION_AUDIT
         *
         * Read only the prior routing-decision events for Findings in
         * this reconciliation batch. The latest routingSignature is
         * compared with the newly evaluated signature so unchanged
         * maintenance cycles do not manufacture audit noise.
         */
        var routingAuditHistory =
            await db
                .Set<AssessmentFindingHistory>()
                .AsNoTracking()
                .Where(
                    value =>
                        findingIds.Contains(
                            value.FindingId) &&
                        value.Action ==
                            ComplianceOperationsFindingNotificationContracts
                                .RoutingAuditAction)
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var latestRoutingSignatureByFindingId =
            routingAuditHistory
                .GroupBy(
                    value =>
                        value.FindingId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        ReadRoutingSignature(
                            group.Last()
                                .DetailJson));

        var routingAuditsCreated =
            0;

        var authorityEvaluations =
            0;

        var notificationsCreated =
            0;

        var notificationsReactivated =
            0;

        foreach (var findingId in findingIds)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            findingsById.TryGetValue(
                findingId,
                out var finding);

            conditionsByFindingId.TryGetValue(
                findingId,
                out var findingConditions);

            notificationsByFindingId.TryGetValue(
                findingId,
                out var findingNotifications);

            findingConditions ??=
                [];

            findingNotifications ??=
                [];

            IReadOnlyList<Guid> eligibleUsers =
                [];

            var routingDecision =
                DetermineRoutingDecisionBeforeAuthority(
                    finding,
                    findingConditions,
                    out var subject);

            if (routingDecision is null)
            {
                var principal =
                    new ComplianceSettingsPrincipalReference
                    {
                        Kind =
                            finding!.AssignedPrincipalKind!,

                        OrganizationId =
                            finding.AssignedPrincipalOrganizationId!
                                .Value,

                        Id =
                            finding.AssignedPrincipalId!
                                .Value
                    };

                eligibleUsers =
                    await _resolveEligibleUsers(
                        [principal],
                        targetOrganizationId,
                        subject!,
                        cancellationToken) ??
                    [];

                authorityEvaluations++;

                routingDecision =
                    eligibleUsers.Any(
                        value =>
                            value != Guid.Empty)
                        ? ComplianceOperationsFindingNotificationContracts
                            .RoutingDecisionAuthorizedRecipientsResolved
                        : ComplianceOperationsFindingNotificationContracts
                            .RoutingDecisionNoAuthorizedRecipients;
            }

            /*
             * Normalize before both notification reconciliation and
             * signature generation. Role expansion ordering and duplicate
             * resolver output must not create artificial audit changes.
             */
            var desiredRecipients =
                eligibleUsers
                    .Where(
                        value =>
                            value != Guid.Empty)
                    .Distinct()
                    .ToHashSet();

            var auditedRecipients =
                desiredRecipients
                    .OrderBy(
                        value =>
                            value)
                    .ToArray();

            if (finding is not null)
            {
                var routingSignature =
                    BuildRoutingSignature(
                        finding,
                        findingConditions,
                        targetOrganizationId,
                        subject,
                        routingDecision,
                        auditedRecipients);

                if (
                    !latestRoutingSignatureByFindingId
                        .TryGetValue(
                            finding.Id,
                            out var previousRoutingSignature) ||
                    !string.Equals(
                        previousRoutingSignature,
                        routingSignature,
                        StringComparison.Ordinal))
                {
                    AddRoutingAudit(
                        db,
                        finding,
                        findingConditions,
                        targetOrganizationId,
                        subject,
                        routingDecision,
                        auditedRecipients,
                        routingSignature,
                        nowUtc);

                    latestRoutingSignatureByFindingId[
                        finding.Id] =
                        routingSignature;

                    routingAuditsCreated++;
                }
            }

            var canonicalDedupeKey =
                finding is null
                    ? null
                    : ComplianceOperationsFindingNotificationContracts
                        .BuildDedupeKey(
                            finding.Id);

            /*
             * Reconcile existing notification rows against current live
             * authority.
             *
             * A row with the right SourceId but the wrong canonical
             * notification identity is not allowed to consume a desired
             * recipient slot. It is withdrawn and a canonical row may be
             * created below.
             *
             * Responsibility provenance on the Finding is never modified
             * by this reconciliation.
             */
            foreach (
                var notification
                in findingNotifications)
            {
                var canonicalIdentity =
                    canonicalDedupeKey is not null &&
                    string.Equals(
                        notification.DedupeKey,
                        canonicalDedupeKey,
                        StringComparison.Ordinal) &&
                    string.Equals(
                        notification.ScopeKey,
                        ComplianceOperationsFindingNotificationContracts
                            .ScopeKey,
                        StringComparison.Ordinal) &&
                    string.Equals(
                        notification.KindKey,
                        ComplianceOperationsFindingNotificationContracts
                            .KindKey,
                        StringComparison.Ordinal) &&
                    !notification.AssessmentId.HasValue &&
                    !notification.SourceVersionId.HasValue;

                if (
                    !canonicalIdentity ||
                    !desiredRecipients.Contains(
                        notification.RecipientUserId))
                {
                    if (
                        !notification.WithdrawnAtUtc
                            .HasValue)
                    {
                        notification.WithdrawnAtUtc =
                            nowUtc;

                        notification.UpdatedAtUtc =
                            nowUtc;

                        notification.ConcurrencyToken =
                            Guid.NewGuid();

                        notificationsWithdrawn++;
                    }

                    continue;
                }

                desiredRecipients.Remove(
                    notification.RecipientUserId);

                if (
                    notification.WithdrawnAtUtc
                        .HasValue)
                {
                    notification.WithdrawnAtUtc =
                        null;

                    notification.UpdatedAtUtc =
                        nowUtc;

                    notification.ConcurrencyToken =
                        Guid.NewGuid();

                    /*
                     * DismissedAtUtc and ReadAtUtc are intentionally
                     * preserved. System reconciliation does not erase
                     * a user's prior interaction state.
                     */
                    notificationsReactivated++;
                }
            }

            if (
                finding is null ||
                subject is null ||
                canonicalDedupeKey is null)
            {
                continue;
            }

            var dedupeKey =
                canonicalDedupeKey;

            foreach (
                var recipientUserId
                in desiredRecipients.OrderBy(
                    value =>
                        value))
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
                                ComplianceOperationsFindingNotificationContracts
                                    .ScopeKey,

                            KindKey =
                                ComplianceOperationsFindingNotificationContracts
                                    .KindKey,

                            SeverityKey =
                                ComplianceOperationsFindingNotificationContracts
                                    .SeverityKey,

                            Title =
                                BuildTitle(
                                    finding),

                            Body =
                                $"A Compliance Operations Finding in {subject} requires attention.",

                            SourceType =
                                ComplianceOperationsFindingNotificationContracts
                                    .SourceType,

                            SourceId =
                                finding.Id,

                            SourceVersionId =
                                null,

                            SourceStableKey =
                                finding.ReferenceCode,

                            DedupeKey =
                                dedupeKey,

                            AvailableAtUtc =
                                nowUtc,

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
                                ComplianceOperationsFindingNotificationContracts
                                    .SystemAccessPath,

                            Designation =
                                null,

                            AccessGrantId =
                                null,

                            CreatedAtUtc =
                                nowUtc,

                            UpdatedAtUtc =
                                null,

                            ConcurrencyToken =
                                Guid.NewGuid()
                        });

                notificationsCreated++;
            }
        }

        if (
            notificationsCreated > 0 ||
            notificationsWithdrawn > 0 ||
            notificationsReactivated > 0 ||
            routingAuditsCreated > 0)
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }

        return new(
            findingIds.Length,
            authorityEvaluations,
            notificationsCreated,
            notificationsWithdrawn,
            notificationsReactivated,
            routingAuditsCreated);
    }

    private static string?
        DetermineRoutingDecisionBeforeAuthority(
            AssessmentFinding? finding,
            IReadOnlyList<ComplianceAutomationCondition>
                findingConditions,
            out string? subject)
    {
        subject =
            null;

        if (finding is null)
        {
            return
                "FindingMissing";
        }

        if (finding.AssessmentId.HasValue)
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionAssessmentScoped;
        }

        if (finding.IsArchived)
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionArchived;
        }

        if (
            string.Equals(
                finding.LifecycleState,
                FindingLifecycleStates.Closed,
                StringComparison.Ordinal))
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionClosed;
        }

        if (
            !string.Equals(
                finding.SourceType,
                ComplianceOperationsAutomationFindingContracts
                    .SourceType,
                StringComparison.Ordinal))
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionUnsupportedSource;
        }

        if (
            !finding.AssignedPrincipalOrganizationId.HasValue ||
            finding.AssignedPrincipalOrganizationId.Value ==
                Guid.Empty)
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionPrincipalOrganizationMissing;
        }

        if (
            !finding.AssignedPrincipalId.HasValue ||
            finding.AssignedPrincipalId.Value ==
                Guid.Empty)
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionPrincipalMissing;
        }

        if (
            !string.Equals(
                finding.AssignedPrincipalKind,
                ComplianceSettingsPrincipalKinds.User,
                StringComparison.Ordinal) &&
            !string.Equals(
                finding.AssignedPrincipalKind,
                ComplianceSettingsPrincipalKinds.Role,
                StringComparison.Ordinal))
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionPrincipalKindUnsupported;
        }

        if (findingConditions.Count == 0)
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionLineageMissing;
        }

        if (findingConditions.Count != 1)
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionLineageAmbiguous;
        }

        var condition =
            findingConditions[0];

        if (
            !string.Equals(
                condition.State,
                ComplianceOperationsAutomationConditionStates
                    .Active,
                StringComparison.Ordinal))
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionConditionInactive;
        }

        subject =
            ComplianceOperationsFindingNotificationContracts
                .SubjectForRule(
                    condition.RuleKey);

        if (subject is null)
        {
            return
                ComplianceOperationsFindingNotificationContracts
                    .RoutingDecisionRuleUnsupported;
        }

        /*
         * Null means the structural routing boundary is valid and the
         * live control-plane authority resolver must now decide.
         */
        return null;
    }

    private static string BuildRoutingSignature(
        AssessmentFinding finding,
        IReadOnlyList<ComplianceAutomationCondition>
            findingConditions,
        Guid targetOrganizationId,
        string? subject,
        string routingDecision,
        IReadOnlyList<Guid> eligibleRecipientUserIds)
    {
        var signaturePayload =
            JsonSerializer.Serialize(
                new
                {
                    schemaVersion =
                        ComplianceOperationsFindingNotificationContracts
                            .RoutingAuditSchemaVersion,

                    targetOrganizationId,
                    findingId =
                        finding.Id,

                    assignedPrincipalKind =
                        finding.AssignedPrincipalKind,

                    assignedPrincipalOrganizationId =
                        finding.AssignedPrincipalOrganizationId,

                    assignedPrincipalId =
                        finding.AssignedPrincipalId,

                    subject,
                    routingDecision,

                    lineage =
                        findingConditions
                            .OrderBy(
                                value =>
                                    value.Id)
                            .Select(
                                value =>
                                    new
                                    {
                                        value.Id,
                                        value.RuleKey,
                                        value.State
                                    })
                            .ToArray(),

                    eligibleRecipientUserIds =
                        eligibleRecipientUserIds
                            .OrderBy(
                                value =>
                                    value)
                            .ToArray()
                });

        return Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        signaturePayload)))
            .ToLowerInvariant();
    }

    private static string? ReadRoutingSignature(
        string? detailJson)
    {
        if (string.IsNullOrWhiteSpace(
                detailJson))
        {
            return null;
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    detailJson);

            if (
                document.RootElement
                    .TryGetProperty(
                        "routingSignature",
                        out var signature) &&
                signature.ValueKind ==
                    JsonValueKind.String)
            {
                return signature.GetString();
            }

            return null;
        }
        catch (JsonException)
        {
            /*
             * A malformed legacy audit payload cannot authorize or
             * suppress a new canonical decision event.
             */
            return null;
        }
    }

    private static void AddRoutingAudit(
        TenantDbContext db,
        AssessmentFinding finding,
        IReadOnlyList<ComplianceAutomationCondition>
            findingConditions,
        Guid targetOrganizationId,
        string? subject,
        string routingDecision,
        IReadOnlyList<Guid> eligibleRecipientUserIds,
        string routingSignature,
        DateTime nowUtc)
    {
        var lineage =
            findingConditions
                .OrderBy(
                    value =>
                        value.Id)
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.RuleKey,
                            value.State
                        })
                .ToArray();

        db.Set<AssessmentFindingHistory>()
            .Add(
                new AssessmentFindingHistory
                {
                    FindingId =
                        finding.Id,

                    Action =
                        ComplianceOperationsFindingNotificationContracts
                            .RoutingAuditAction,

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
                                finding.AssignedPrincipalId
                            }),

                    DetailJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                schemaVersion =
                                    ComplianceOperationsFindingNotificationContracts
                                        .RoutingAuditSchemaVersion,

                                routingSignature,
                                decision =
                                    routingDecision,
                                subject,

                                assignedPrincipalKind =
                                    finding.AssignedPrincipalKind,

                                assignedPrincipalOrganizationId =
                                    finding.AssignedPrincipalOrganizationId,

                                assignedPrincipalId =
                                    finding.AssignedPrincipalId,

                                conditionCount =
                                    findingConditions.Count,

                                lineage,

                                eligibleRecipientUserIds,

                                evaluatedAtUtc =
                                    nowUtc
                            }),

                    ActorUserId =
                        null,

                    ActorOrganizationId =
                        null,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        ComplianceOperationsFindingNotificationContracts
                            .SystemAccessPath,

                    Designation =
                        null,

                    AccessGrantId =
                        null,

                    CreatedAtUtc =
                        nowUtc
                });
    }
    private static string BuildTitle(
        AssessmentFinding finding)
    {
        ArgumentNullException.ThrowIfNull(
            finding);

        var title =
            $"{finding.ReferenceCode} - {finding.Title}";

        return title.Length <= 500
            ? title
            : title[..500];
    }
}