using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsAutomationFoundationTests
{
    [Fact]
    public void Canonical_finding_supports_target_scope_without_synthetic_assessment()
    {
        using var db =
            CreateDb();

        var entity =
            db.GetService<IDesignTimeModel>().Model.FindEntityType(
                typeof(AssessmentFinding))!;

        Assert.True(
            entity.FindProperty(
                    nameof(
                        AssessmentFinding.AssessmentId))!
                .IsNullable);

        var assessmentForeignKey =
            Assert.Single(
                entity.GetForeignKeys(),
                value =>
                    value.PrincipalEntityType.ClrType ==
                    typeof(Assessment));

        Assert.False(
            assessmentForeignKey.IsRequired);

        Assert.Contains(
            entity.GetCheckConstraints(),
            value =>
                value.Name ==
                "CK_assessment_findings_scope");
    }

    [Fact]
    public void Canonical_finding_supports_trusted_system_creation()
    {
        using var db =
            CreateDb();

        var finding =
            db.GetService<IDesignTimeModel>().Model.FindEntityType(
                typeof(AssessmentFinding))!;

        var history =
            db.GetService<IDesignTimeModel>().Model.FindEntityType(
                typeof(AssessmentFindingHistory))!;

        Assert.True(
            finding.FindProperty(
                    nameof(
                        AssessmentFinding.CreatedByUserId))!
                .IsNullable);

        Assert.True(
            history.FindProperty(
                    nameof(
                        AssessmentFindingHistory.ActorUserId))!
                .IsNullable);
    }

    [Fact]
    public void Automation_condition_key_is_target_unique()
    {
        using var db =
            CreateDb();

        var entity =
            db.GetService<IDesignTimeModel>().Model.FindEntityType(
                typeof(ComplianceAutomationCondition))!;

        var index =
            Assert.Single(
                entity.GetIndexes(),
                value =>
                    value.IsUnique &&
                    value.Properties
                        .Select(
                            property =>
                                property.Name)
                        .SequenceEqual(
                            new[]
                            {
                                nameof(
                                    ComplianceAutomationCondition
                                        .TargetOrganizationId),

                                nameof(
                                    ComplianceAutomationCondition
                                        .ConditionKey)
                            }));

        Assert.Equal(
            "UX_compliance_automation_condition_key",
            index.GetDatabaseName());
    }

    [Fact]
    public void Automation_condition_state_is_database_constrained()
    {
        using var db =
            CreateDb();

        var entity =
            db.GetService<IDesignTimeModel>().Model.FindEntityType(
                typeof(ComplianceAutomationCondition))!;

        Assert.Contains(
            entity.GetCheckConstraints(),
            value =>
                value.Name ==
                "CK_compliance_automation_condition_state");
    }

    [Fact]
    public void Phase_g_rule_keys_are_stable_and_distinct()
    {
        Assert.Equal(
            3,
            ComplianceOperationsAutomationRuleKeys
                .All
                .Count);

        Assert.Contains(
            ComplianceOperationsAutomationRuleKeys
                .DeviceMissingRequiredCoverage,
            ComplianceOperationsAutomationRuleKeys
                .All);

        Assert.Contains(
            ComplianceOperationsAutomationRuleKeys
                .DeviceInactive,
            ComplianceOperationsAutomationRuleKeys
                .All);

        Assert.Contains(
            ComplianceOperationsAutomationRuleKeys
                .SoftwareUnauthorizedInstallation,
            ComplianceOperationsAutomationRuleKeys
                .All);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    $"step240gb-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(
            options);
    }
}