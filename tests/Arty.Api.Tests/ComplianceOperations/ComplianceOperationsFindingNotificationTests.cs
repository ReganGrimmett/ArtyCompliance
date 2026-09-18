using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsFindingNotificationTests
{
    [Fact]
    public void Contracts_map_rule_subjects_and_dedupe()
    {
        var findingId =
            Guid.Parse(
                "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        Assert.Equal(
            "compliance-finding:aaaaaaaabbbbccccddddeeeeeeeeeeee",
            ComplianceOperationsFindingNotificationContracts
                .BuildDedupeKey(
                    findingId));

        Assert.Equal(
            ComplianceOperationsAutomationFindingContracts
                .DeviceResponsibilityArea,
            ComplianceOperationsFindingNotificationContracts
                .SubjectForRule(
                    ComplianceOperationsAutomationRuleKeys
                        .DeviceInactive));

        Assert.Equal(
            ComplianceOperationsAutomationFindingContracts
                .DeviceResponsibilityArea,
            ComplianceOperationsFindingNotificationContracts
                .SubjectForRule(
                    ComplianceOperationsAutomationRuleKeys
                        .DeviceMissingRequiredCoverage));

        Assert.Equal(
            ComplianceOperationsAutomationFindingContracts
                .SoftwareResponsibilityArea,
            ComplianceOperationsFindingNotificationContracts
                .SubjectForRule(
                    ComplianceOperationsAutomationRuleKeys
                        .SoftwareUnauthorizedInstallation));

        Assert.Null(
            ComplianceOperationsFindingNotificationContracts
                .SubjectForRule(
                    "unsupported.rule"));
    }

    [Fact]
    public async Task
        Assigned_user_creates_one_notification_and_repeat_is_idempotent()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        await db.SaveChangesAsync();

        var calls =
            0;

        var service =
            Service(
                (
                    principals,
                    requestedTarget,
                    subject,
                    _) =>
                {
                    calls++;

                    var principal =
                        Assert.Single(
                            principals);

                    Assert.Equal(
                        assignedUser,
                        principal.Id);

                    Assert.Equal(
                        target,
                        requestedTarget);

                    Assert.Equal(
                        ComplianceOperationsAutomationFindingContracts
                            .DeviceResponsibilityArea,
                        subject);

                    return Task.FromResult<
                        IReadOnlyList<Guid>>(
                            [assignedUser]);
                });

        var first =
            await service.ProcessAsync(
                db,
                target,
                Now);

        var second =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(1));

        Assert.Equal(
            1,
            first.NotificationsCreated);

        Assert.Equal(
            0,
            second.NotificationsCreated);

        Assert.Equal(
            2,
            calls);

        var notification =
            Assert.Single(
                await db
                    .Set<TenantNotification>()
                    .ToArrayAsync());

        Assert.Equal(
            assignedUser,
            notification.RecipientUserId);

        Assert.Equal(
            finding.Id,
            notification.SourceId);

        Assert.Equal(
            finding.ReferenceCode,
            notification.SourceStableKey);

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .SourceType,
            notification.SourceType);

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .BuildDedupeKey(
                    finding.Id),
            notification.DedupeKey);

        Assert.Null(
            notification.WithdrawnAtUtc);
    }

    [Fact]
    public async Task
        Role_assignment_materializes_only_live_resolved_humans()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var role =
            Guid.NewGuid();

        var user1 =
            Guid.NewGuid();

        var user2 =
            Guid.NewGuid();

        _ =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .SoftwareUnauthorizedInstallation,
                ComplianceSettingsPrincipalKinds.Role,
                target,
                role);

        await db.SaveChangesAsync();

        var service =
            Service(
                (
                    principals,
                    _,
                    subject,
                    _) =>
                {
                    var principal =
                        Assert.Single(
                            principals);

                    Assert.Equal(
                        ComplianceSettingsPrincipalKinds.Role,
                        principal.Kind);

                    Assert.Equal(
                        role,
                        principal.Id);

                    Assert.Equal(
                        ComplianceOperationsAutomationFindingContracts
                            .SoftwareResponsibilityArea,
                        subject);

                    return Task.FromResult<
                        IReadOnlyList<Guid>>(
                            [
                                user2,
                                user1,
                                user2
                            ]);
                });

        var result =
            await service.ProcessAsync(
                db,
                target,
                Now);

        Assert.Equal(
            2,
            result.NotificationsCreated);

        var recipients =
            await db
                .Set<TenantNotification>()
                .OrderBy(
                    value =>
                        value.RecipientUserId)
                .Select(
                    value =>
                        value.RecipientUserId)
                .ToArrayAsync();

        Assert.Equal(
            new[]
            {
                user1,
                user2
            }.OrderBy(
                value =>
                    value),
            recipients);
    }

    [Fact]
    public async Task
        Authority_loss_withdraws_without_erasing_responsibility()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        await db.SaveChangesAsync();

        var allow =
            true;

        var service =
            Service(
                (_, _, _, _) =>
                    Task.FromResult<
                        IReadOnlyList<Guid>>(
                            allow
                                ? [assignedUser]
                                : []));

        _ =
            await service.ProcessAsync(
                db,
                target,
                Now);

        allow =
            false;

        var result =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(1));

        Assert.Equal(
            1,
            result.NotificationsWithdrawn);

        var notification =
            Assert.Single(
                await db
                    .Set<TenantNotification>()
                    .ToArrayAsync());

        Assert.NotNull(
            notification.WithdrawnAtUtc);

        var persistedFinding =
            await db
                .Set<AssessmentFinding>()
                .SingleAsync(
                    value =>
                        value.Id ==
                            finding.Id);

        Assert.Equal(
            ComplianceSettingsPrincipalKinds.User,
            persistedFinding.AssignedPrincipalKind);

        Assert.Equal(
            target,
            persistedFinding.AssignedPrincipalOrganizationId);

        Assert.Equal(
            assignedUser,
            persistedFinding.AssignedPrincipalId);
    }

    [Fact]
    public async Task
        Restored_authority_reactivates_same_row_without_duplicate()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        _ =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        await db.SaveChangesAsync();

        var allow =
            true;

        var service =
            Service(
                (_, _, _, _) =>
                    Task.FromResult<
                        IReadOnlyList<Guid>>(
                            allow
                                ? [assignedUser]
                                : []));

        _ =
            await service.ProcessAsync(
                db,
                target,
                Now);

        allow =
            false;

        _ =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(1));

        allow =
            true;

        var restored =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(2));

        Assert.Equal(
            1,
            restored.NotificationsReactivated);

        var notification =
            Assert.Single(
                await db
                    .Set<TenantNotification>()
                    .ToArrayAsync());

        Assert.Null(
            notification.WithdrawnAtUtc);
    }

    [Fact]
    public async Task
        Closed_finding_withdraws_without_reauthorization()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        await db.SaveChangesAsync();

        var authorityCalls =
            0;

        var service =
            Service(
                (_, _, _, _) =>
                {
                    authorityCalls++;

                    return Task.FromResult<
                        IReadOnlyList<Guid>>(
                            [assignedUser]);
                });

        _ =
            await service.ProcessAsync(
                db,
                target,
                Now);

        finding.LifecycleState =
            FindingLifecycleStates.Closed;

        finding.ClosedAtUtc =
            Now.AddMinutes(1);

        await db.SaveChangesAsync();

        var beforeSecond =
            authorityCalls;

        var result =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(2));

        Assert.Equal(
            beforeSecond,
            authorityCalls);

        Assert.Equal(
            1,
            result.NotificationsWithdrawn);

        var notification =
            Assert.Single(
                await db
                    .Set<TenantNotification>()
                    .ToArrayAsync());

        Assert.NotNull(
            notification.WithdrawnAtUtc);
    }

    [Fact]
    public async Task
        Unknown_or_ambiguous_lineage_fails_closed()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                "unsupported.rule",
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        db.Set<ComplianceAutomationCondition>()
            .Add(
                new ComplianceAutomationCondition
                {
                    TargetOrganizationId =
                        target,

                    ConditionKey =
                        "duplicate:" +
                        Guid.NewGuid().ToString("N"),

                    RuleKey =
                        ComplianceOperationsAutomationRuleKeys
                            .DeviceInactive,

                    SubjectKind =
                        ComplianceOperationsAutomationSubjectKinds
                            .Device,

                    SubjectObjectId =
                        Guid.NewGuid(),

                    State =
                        ComplianceOperationsAutomationConditionStates
                            .Active,

                    FindingId =
                        finding.Id,

                    LastEvidenceFingerprint =
                        "duplicate",

                    LastDetailsJson =
                        "{}",

                    FirstDetectedAtUtc =
                        Now,

                    LastDetectedAtUtc =
                        Now,

                    CreatedAtUtc =
                        Now,

                    UpdatedAtUtc =
                        Now
                });

        await db.SaveChangesAsync();

        var authorityCalled =
            false;

        var service =
            Service(
                (_, _, _, _) =>
                {
                    authorityCalled =
                        true;

                    return Task.FromResult<
                        IReadOnlyList<Guid>>(
                            [assignedUser]);
                });

        var result =
            await service.ProcessAsync(
                db,
                target,
                Now);

        Assert.False(
            authorityCalled);

        Assert.Equal(
            0,
            result.NotificationsCreated);

        Assert.Empty(
            await db
                .Set<TenantNotification>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Zero_authority_exclusion_is_audited_once_without_notification()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        await db.SaveChangesAsync();

        var service =
            Service(
                (_, _, _, _) =>
                    Task.FromResult<
                        IReadOnlyList<Guid>>(
                            []));

        var first =
            await service.ProcessAsync(
                db,
                target,
                Now);

        var second =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(1));

        Assert.Equal(
            1,
            first.RoutingAuditsCreated);

        Assert.Equal(
            0,
            second.RoutingAuditsCreated);

        Assert.Empty(
            await db
                .Set<TenantNotification>()
                .ToArrayAsync());

        var history =
            Assert.Single(
                await db
                    .Set<AssessmentFindingHistory>()
                    .Where(
                        value =>
                            value.FindingId ==
                                finding.Id &&
                            value.Action ==
                                ComplianceOperationsFindingNotificationContracts
                                    .RoutingAuditAction)
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .SystemAccessPath,
            history.AccessPath);

        Assert.Null(
            history.ActorUserId);

        Assert.Null(
            history.ActorOrganizationId);

        using var detail =
            JsonDocument.Parse(
                history.DetailJson!);

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .RoutingDecisionNoAuthorizedRecipients,
            detail.RootElement
                .GetProperty(
                    "decision")
                .GetString());

        Assert.Equal(
            0,
            detail.RootElement
                .GetProperty(
                    "eligibleRecipientUserIds")
                .GetArrayLength());

        Assert.False(
            string.IsNullOrWhiteSpace(
                detail.RootElement
                    .GetProperty(
                        "routingSignature")
                    .GetString()));
    }

    [Fact]
    public async Task
        Routing_audit_appends_only_when_live_recipient_set_changes()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        await db.SaveChangesAsync();

        var allow =
            true;

        var service =
            Service(
                (_, _, _, _) =>
                    Task.FromResult<
                        IReadOnlyList<Guid>>(
                            allow
                                ? [assignedUser]
                                : []));

        var first =
            await service.ProcessAsync(
                db,
                target,
                Now);

        var unchangedAuthorized =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(1));

        allow =
            false;

        var revoked =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(2));

        var unchangedRevoked =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(3));

        Assert.Equal(
            1,
            first.RoutingAuditsCreated);

        Assert.Equal(
            0,
            unchangedAuthorized.RoutingAuditsCreated);

        Assert.Equal(
            1,
            revoked.RoutingAuditsCreated);

        Assert.Equal(
            0,
            unchangedRevoked.RoutingAuditsCreated);

        var histories =
            await db
                .Set<AssessmentFindingHistory>()
                .Where(
                    value =>
                        value.FindingId ==
                            finding.Id &&
                        value.Action ==
                            ComplianceOperationsFindingNotificationContracts
                                .RoutingAuditAction)
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .ToArrayAsync();

        Assert.Equal(
            2,
            histories.Length);

        using var firstDetail =
            JsonDocument.Parse(
                histories[0].DetailJson!);

        using var secondDetail =
            JsonDocument.Parse(
                histories[1].DetailJson!);

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .RoutingDecisionAuthorizedRecipientsResolved,
            firstDetail.RootElement
                .GetProperty(
                    "decision")
                .GetString());

        Assert.Equal(
            1,
            firstDetail.RootElement
                .GetProperty(
                    "eligibleRecipientUserIds")
                .GetArrayLength());

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .RoutingDecisionNoAuthorizedRecipients,
            secondDetail.RootElement
                .GetProperty(
                    "decision")
                .GetString());

        Assert.Equal(
            0,
            secondDetail.RootElement
                .GetProperty(
                    "eligibleRecipientUserIds")
                .GetArrayLength());

        var notification =
            Assert.Single(
                await db
                    .Set<TenantNotification>()
                    .ToArrayAsync());

        Assert.NotNull(
            notification.WithdrawnAtUtc);
    }

    [Fact]
    public async Task
        Ambiguous_lineage_exclusion_is_audited_without_authority_evaluation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        db.Set<ComplianceAutomationCondition>()
            .Add(
                new ComplianceAutomationCondition
                {
                    TargetOrganizationId =
                        target,

                    ConditionKey =
                        "routing-audit-duplicate:" +
                        Guid.NewGuid()
                            .ToString("N"),

                    RuleKey =
                        ComplianceOperationsAutomationRuleKeys
                            .DeviceInactive,

                    SubjectKind =
                        ComplianceOperationsAutomationSubjectKinds
                            .Device,

                    SubjectObjectId =
                        Guid.NewGuid(),

                    State =
                        ComplianceOperationsAutomationConditionStates
                            .Active,

                    FindingId =
                        finding.Id,

                    LastEvidenceFingerprint =
                        "routing-audit-duplicate",

                    LastDetailsJson =
                        "{}",

                    FirstDetectedAtUtc =
                        Now,

                    LastDetectedAtUtc =
                        Now,

                    CreatedAtUtc =
                        Now,

                    UpdatedAtUtc =
                        Now
                });

        await db.SaveChangesAsync();

        var authorityCalled =
            false;

        var service =
            Service(
                (_, _, _, _) =>
                {
                    authorityCalled =
                        true;

                    return Task.FromResult<
                        IReadOnlyList<Guid>>(
                            [assignedUser]);
                });

        var result =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(4));

        Assert.False(
            authorityCalled);

        Assert.Equal(
            1,
            result.RoutingAuditsCreated);

        Assert.Empty(
            await db
                .Set<TenantNotification>()
                .ToArrayAsync());

        var history =
            Assert.Single(
                await db
                    .Set<AssessmentFindingHistory>()
                    .Where(
                        value =>
                            value.FindingId ==
                                finding.Id &&
                            value.Action ==
                                ComplianceOperationsFindingNotificationContracts
                                    .RoutingAuditAction)
                    .ToArrayAsync());

        using var detail =
            JsonDocument.Parse(
                history.DetailJson!);

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .RoutingDecisionLineageAmbiguous,
            detail.RootElement
                .GetProperty(
                    "decision")
                .GetString());

        Assert.Equal(
            2,
            detail.RootElement
                .GetProperty(
                    "conditionCount")
                .GetInt32());
    }
    [Fact]
    public void
        Worker_uses_shared_finding_authority_and_existing_maintenance_cycle()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationWorker.cs");

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationAuthorityStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsFindingRecipientAuthority",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsFindingNotificationService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ProcessAsync(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        Malformed_assignment_provenance_fails_closed_and_withdraws_existing_notification()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                "UnsupportedPrincipalKind",
                target,
                assignedUser);

        db.Set<TenantNotification>()
            .Add(
                ExistingNotification(
                    target,
                    assignedUser,
                    finding));

        await db.SaveChangesAsync();

        var authorityCalled =
            false;

        var service =
            Service(
                (_, _, _, _) =>
                {
                    authorityCalled =
                        true;

                    return Task.FromResult<
                        IReadOnlyList<Guid>>(
                            [assignedUser]);
                });

        var result =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(3));

        Assert.False(
            authorityCalled);

        Assert.Equal(
            0,
            result.NotificationsCreated);

        Assert.Equal(
            1,
            result.NotificationsWithdrawn);

        var notification =
            Assert.Single(
                await db
                    .Set<TenantNotification>()
                    .ToArrayAsync());

        Assert.NotNull(
            notification.WithdrawnAtUtc);

        var persistedFinding =
            await db
                .Set<AssessmentFinding>()
                .SingleAsync(
                    value =>
                        value.Id ==
                            finding.Id);

        Assert.Equal(
            "UnsupportedPrincipalKind",
            persistedFinding.AssignedPrincipalKind);

        Assert.Equal(
            assignedUser,
            persistedFinding.AssignedPrincipalId);
    }

    [Fact]
    public async Task
        Malformed_notification_identity_is_withdrawn_and_canonical_replacement_is_created()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assignedUser =
            Guid.NewGuid();

        var finding =
            AddAutomationFinding(
                db,
                target,
                ComplianceOperationsAutomationRuleKeys
                    .DeviceInactive,
                ComplianceSettingsPrincipalKinds.User,
                target,
                assignedUser);

        var malformed =
            ExistingNotification(
                target,
                assignedUser,
                finding);

        malformed.DedupeKey =
            "malformed-dedupe:" +
            finding.Id.ToString("N");

        db.Set<TenantNotification>()
            .Add(
                malformed);

        await db.SaveChangesAsync();

        var service =
            Service(
                (_, _, _, _) =>
                    Task.FromResult<
                        IReadOnlyList<Guid>>(
                            [assignedUser]));

        var result =
            await service.ProcessAsync(
                db,
                target,
                Now.AddMinutes(4));

        Assert.Equal(
            1,
            result.NotificationsWithdrawn);

        Assert.Equal(
            1,
            result.NotificationsCreated);

        var notifications =
            await db
                .Set<TenantNotification>()
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .ToArrayAsync();

        Assert.Equal(
            2,
            notifications.Length);

        var withdrawn =
            Assert.Single(
                notifications,
                value =>
                    value.WithdrawnAtUtc
                        .HasValue);

        Assert.Equal(
            malformed.Id,
            withdrawn.Id);

        var active =
            Assert.Single(
                notifications,
                value =>
                    !value.WithdrawnAtUtc
                        .HasValue);

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .BuildDedupeKey(
                    finding.Id),
            active.DedupeKey);

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .ScopeKey,
            active.ScopeKey);

        Assert.Equal(
            ComplianceOperationsFindingNotificationContracts
                .KindKey,
            active.KindKey);
    }

    [Fact]
    public void
        Worker_keeps_finding_reconciliation_inside_per_target_failure_boundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationWorker.cs");

        var tenantOpen =
            source.IndexOf(
                "CreateForTrustedMaintenanceAsync",
                StringComparison.Ordinal);

        var findingCall =
            source.IndexOf(
                "await findingNotifications",
                StringComparison.Ordinal);

        var cancellationCatch =
            source.IndexOf(
                "catch (OperationCanceledException)",
                findingCall,
                StringComparison.Ordinal);

        var generalCatch =
            source.IndexOf(
                "catch (Exception exception)",
                findingCall,
                StringComparison.Ordinal);

        Assert.True(
            tenantOpen >= 0);

        Assert.True(
            findingCall >
            tenantOpen);

        Assert.True(
            cancellationCatch >
            findingCall);

        Assert.True(
            generalCatch >
            findingCall);

        var failureBoundary =
            source[generalCatch..];

        Assert.Contains(
            "TargetOrganizationId",
            failureBoundary,
            StringComparison.Ordinal);

        Assert.Contains(
            "failed for target",
            failureBoundary,
            StringComparison.Ordinal);
    }

    private static TenantNotification
        ExistingNotification(
            Guid targetOrganizationId,
            Guid recipientUserId,
            AssessmentFinding finding) =>
        new()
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
                $"{finding.ReferenceCode} - {finding.Title}",

            Body =
                "Existing Finding notification.",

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
                ComplianceOperationsFindingNotificationContracts
                    .BuildDedupeKey(
                        finding.Id),

            AvailableAtUtc =
                Now,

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
                Now,

            UpdatedAtUtc =
                null,

            ConcurrencyToken =
                Guid.NewGuid()
        };

    private static
        ComplianceOperationsFindingNotificationService
        Service(
            Func<
                IReadOnlyList<ComplianceSettingsPrincipalReference>,
                Guid,
                string,
                CancellationToken,
                Task<IReadOnlyList<Guid>>>
                resolver) =>
        new(
            resolver);

    private static AssessmentFinding
        AddAutomationFinding(
            TenantDbContext db,
            Guid targetOrganizationId,
            string ruleKey,
            string principalKind,
            Guid principalOrganizationId,
            Guid principalId)
    {
        var finding =
            new AssessmentFinding
            {
                AssessmentId =
                    null,

                AssessmentFrameworkNodeId =
                    null,

                ReferenceCode =
                    "FND-" +
                    Guid.NewGuid()
                        .ToString("N")[..8]
                        .ToUpperInvariant(),

                FindingTypeKey =
                    FindingTypeKeys.Gap,

                Title =
                    "Automated Finding",

                Statement =
                    "Automated Finding statement.",

                LifecycleState =
                    FindingLifecycleStates.Open,

                SourceType =
                    ComplianceOperationsAutomationFindingContracts
                        .SourceType,

                SourceReference =
                    "test",

                AssignedPrincipalKind =
                    principalKind,

                AssignedPrincipalOrganizationId =
                    principalOrganizationId,

                AssignedPrincipalId =
                    principalId,

                CreatedAtUtc =
                    Now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var condition =
            new ComplianceAutomationCondition
            {
                TargetOrganizationId =
                    targetOrganizationId,

                ConditionKey =
                    ruleKey +
                    ":" +
                    Guid.NewGuid().ToString("N"),

                RuleKey =
                    ruleKey,

                SubjectKind =
                    string.Equals(
                        ruleKey,
                        ComplianceOperationsAutomationRuleKeys
                            .SoftwareUnauthorizedInstallation,
                        StringComparison.Ordinal)
                        ? ComplianceOperationsAutomationSubjectKinds
                            .SoftwareInstallation
                        : ComplianceOperationsAutomationSubjectKinds
                            .Device,

                SubjectObjectId =
                    Guid.NewGuid(),

                State =
                    ComplianceOperationsAutomationConditionStates
                        .Active,

                FindingId =
                    finding.Id,

                LastEvidenceFingerprint =
                    "test",

                LastDetailsJson =
                    "{}",

                FirstDetectedAtUtc =
                    Now,

                LastDetectedAtUtc =
                    Now,

                CreatedAtUtc =
                    Now,

                UpdatedAtUtc =
                    Now
            };

        db.Set<AssessmentFinding>()
            .Add(
                finding);

        db.Set<ComplianceAutomationCondition>()
            .Add(
                condition);

        return finding;
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240gh-finding-notification-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            directory.FullName
                        }
                        .Concat(
                            segments)
                        .ToArray()));
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root could not be located.");
    }

    private static DateTime Now { get; } =
        new(
            2026,
            9,
            18,
            14,
            0,
            0,
            DateTimeKind.Utc);
}