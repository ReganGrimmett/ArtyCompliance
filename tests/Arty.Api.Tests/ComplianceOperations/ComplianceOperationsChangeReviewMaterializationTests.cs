using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewMaterializationTests
{
    [Fact]
    public void AlertRuleRecipientsTakePrecedenceOverResponsibilityFallback()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var alertUserId =
            Guid.NewGuid();

        var responsibilityUserId =
            Guid.NewGuid();

        var change =
            Change(
                "users.disabled",
                ComplianceOperationsChangeCategories
                    .Users);

        var alertRules =
            AlertRules();

        var userRule =
            alertRules.Rules.Single(
                value =>
                    value.ChangeType ==
                        change.ChangeType);

        userRule.Recipients =
        [
            new ComplianceSettingsPrincipalReference
            {
                Kind =
                    ComplianceSettingsPrincipalKinds.User,

                OrganizationId =
                    targetOrganizationId,

                Id =
                    alertUserId
            }
        ];

        var responsibilities =
            Responsibilities();

        responsibilities.Areas.Single(
                value =>
                    value.OperationalArea ==
                        ComplianceOperationsChangeCategories
                            .Users)
            .PrimaryReviewer =
                new ComplianceSettingsPrincipalReference
                {
                    Kind =
                        ComplianceSettingsPrincipalKinds.User,

                    OrganizationId =
                        targetOrganizationId,

                    Id =
                        responsibilityUserId
                };

        var result =
            ComplianceChangeReviewMaterializationRules
                .SelectRecipients(
                    change,
                    alertRules,
                    responsibilities);

        Assert.Equal(
            ComplianceOperationsChangeReviewRecipientSources
                .AlertRule,
            result.ResolutionSource);

        var recipient =
            Assert.Single(
                result.Principals);

        Assert.Equal(
            alertUserId,
            recipient.Id);
    }

    [Fact]
    public void EmptyAlertRecipientsFallBackToOperationalResponsibility()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var primaryUserId =
            Guid.NewGuid();

        var backupUserId =
            Guid.NewGuid();

        var reviewerRoleId =
            Guid.NewGuid();

        var change =
            Change(
                "devices.deleted",
                ComplianceOperationsChangeCategories
                    .Devices);

        var responsibilities =
            Responsibilities();

        var devices =
            responsibilities.Areas.Single(
                value =>
                    value.OperationalArea ==
                        ComplianceOperationsChangeCategories
                            .Devices);

        devices.PrimaryReviewer =
            new ComplianceSettingsPrincipalReference
            {
                Kind =
                    ComplianceSettingsPrincipalKinds.User,

                OrganizationId =
                    targetOrganizationId,

                Id =
                    primaryUserId
            };

        devices.BackupReviewer =
            new ComplianceSettingsPrincipalReference
            {
                Kind =
                    ComplianceSettingsPrincipalKinds.User,

                OrganizationId =
                    targetOrganizationId,

                Id =
                    backupUserId
            };

        devices.ReviewerRoles =
        [
            new ComplianceSettingsPrincipalReference
            {
                Kind =
                    ComplianceSettingsPrincipalKinds.Role,

                OrganizationId =
                    targetOrganizationId,

                Id =
                    reviewerRoleId
            }
        ];

        var result =
            ComplianceChangeReviewMaterializationRules
                .SelectRecipients(
                    change,
                    AlertRules(),
                    responsibilities);

        Assert.Equal(
            ComplianceOperationsChangeReviewRecipientSources
                .Responsibility,
            result.ResolutionSource);

        Assert.Equal(
            3,
            result.Principals.Count);

        Assert.Contains(
            result.Principals,
            value =>
                value.Id ==
                    primaryUserId);

        Assert.Contains(
            result.Principals,
            value =>
                value.Id ==
                    backupUserId);

        Assert.Contains(
            result.Principals,
            value =>
                value.Id ==
                    reviewerRoleId);
    }

    [Fact]
    public void RecipientSelectionDeduplicatesIdenticalPrincipals()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var reviewerRoleId =
            Guid.NewGuid();

        var change =
            Change(
                "groups.owner-changed",
                ComplianceOperationsChangeCategories
                    .Groups);

        var responsibilities =
            Responsibilities();

        var groups =
            responsibilities.Areas.Single(
                value =>
                    value.OperationalArea ==
                        ComplianceOperationsChangeCategories
                            .Groups);

        var role =
            new ComplianceSettingsPrincipalReference
            {
                Kind =
                    ComplianceSettingsPrincipalKinds.Role,

                OrganizationId =
                    targetOrganizationId,

                Id =
                    reviewerRoleId
            };

        groups.ReviewerRoles =
        [
            role,
            new ComplianceSettingsPrincipalReference
            {
                Kind =
                    role.Kind,

                OrganizationId =
                    role.OrganizationId,

                Id =
                    role.Id
            }
        ];

        var result =
            ComplianceChangeReviewMaterializationRules
                .SelectRecipients(
                    change,
                    AlertRules(),
                    responsibilities);

        Assert.Single(
            result.Principals);
    }

    [Fact]
    public void DisabledAlertRuleIsReportedAsDisabled()
    {
        var change =
            Change(
                "software.new-product",
                ComplianceOperationsChangeCategories
                    .Software);

        var alertRules =
            AlertRules();

        alertRules.Rules.Single(
                value =>
                    value.ChangeType ==
                        change.ChangeType)
            .IsEnabled =
                false;

        Assert.False(
            ComplianceChangeReviewMaterializationRules
                .IsAlertEnabled(
                    change,
                    alertRules));
    }

    [Fact]
    public void NotificationDedupeKeyIsStablePerChangeReview()
    {
        var id =
            Guid.Parse(
                "11111111-2222-3333-4444-555555555555");

        var expected =
            "compliance-change-review:11111111222233334444555555555555";

        Assert.Equal(
            expected,
            ComplianceChangeReviewMaterializationRules
                .BuildNotificationDedupeKey(
                    id));

        Assert.Equal(
            expected,
            ComplianceChangeReviewMaterializationRules
                .BuildNotificationDedupeKey(
                    id));
    }

    [Fact]
    public void ChangeReviewFriendlyNumberContractUsesCanonicalCrPrefix()
    {
        Assert.Equal(
            "CR",
            TargetFriendlyNumberPrefixes
                .ChangeReview);

        Assert.Equal(
            "CR-000001",
            TargetFriendlyNumberAllocator
                .Format(
                    TargetFriendlyNumberPrefixes
                        .ChangeReview,
                    1));

        Assert.Equal(
            "CR-999999",
            TargetFriendlyNumberAllocator
                .Format(
                    TargetFriendlyNumberPrefixes
                        .ChangeReview,
                    999999));
    }

    private static ComplianceNormalizedChange Change(
        string changeType,
        string category) =>
        new()
        {
            TargetOrganizationId =
                Guid.NewGuid(),

            ChangeType =
                changeType,

            CategoryKey =
                category,

            SubjectObjectKind =
                "Test",

            SubjectObjectId =
                Guid.NewGuid(),

            SourceKey =
                "Test",

            SourceAuthorityKey =
                "test-authority",

            SourceBindingId =
                Guid.NewGuid(),

            TriggerObservationId =
                Guid.NewGuid(),

            TransitionFingerprint =
                new string(
                    'a',
                    64)
        };

    private static ComplianceAlertRulesConfiguration
        AlertRules() =>
        new()
        {
            Rules =
                ComplianceOperationsSettingsDefaults
                    .SupportedChangeTypes
                    .Select(
                        value =>
                            new ComplianceAlertRuleDefinition
                            {
                                ChangeType =
                                    value,

                                IsEnabled =
                                    true,

                                Recipients =
                                    []
                            })
                    .ToList()
        };

    private static ComplianceResponsibilitiesConfiguration
        Responsibilities() =>
        new()
        {
            Areas =
                ComplianceOperationsSettingsDefaults
                    .OperationalAreas
                    .Select(
                        value =>
                            new ComplianceOperationalResponsibility
                            {
                                OperationalArea =
                                    value,

                                ReviewerRoles =
                                    [],

                                EscalationRoles =
                                    []
                            })
                    .ToList()
        };
}