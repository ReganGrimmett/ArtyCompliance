using Arty.Api.Data.Tenant.ComplianceOperations;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsAutomationChangeLineageTests
{
    [Fact]
    public void Automation_change_lineage_is_explicit_and_source_free()
    {
        var change =
            new ComplianceNormalizedChange
            {
                AutomationConditionId =
                    Guid.NewGuid(),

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
                    null
            };

        Assert.True(
            ComplianceOperationsAutomationChangeContracts
                .IsAutomationLineage(
                    change));
    }

    [Fact]
    public void Automation_lineage_requires_condition_identity()
    {
        var change =
            new ComplianceNormalizedChange
            {
                SourceKey =
                    ComplianceOperationsAutomationChangeContracts
                        .SourceKey,

                SourceAuthorityKey =
                    ComplianceOperationsAutomationChangeContracts
                        .SourceAuthorityKey
            };

        Assert.False(
            ComplianceOperationsAutomationChangeContracts
                .IsAutomationLineage(
                    change));
    }

    [Fact]
    public void Partial_source_lineage_is_not_automation_lineage()
    {
        var change =
            new ComplianceNormalizedChange
            {
                AutomationConditionId =
                    Guid.NewGuid(),

                SourceKey =
                    ComplianceOperationsAutomationChangeContracts
                        .SourceKey,

                SourceAuthorityKey =
                    ComplianceOperationsAutomationChangeContracts
                        .SourceAuthorityKey,

                SourceBindingId =
                    Guid.NewGuid(),

                TriggerObservationId =
                    null
            };

        Assert.False(
            ComplianceOperationsAutomationChangeContracts
                .IsAutomationLineage(
                    change));
    }

    [Fact]
    public void Activation_idempotency_is_stable_for_same_generation()
    {
        var conditionId =
            Guid.Parse(
                "9efea22b-4050-4308-b7b4-a7194d074b89");

        var first =
            ComplianceOperationsAutomationChangeContracts
                .BuildIdempotencyKey(
                    conditionId,
                    1,
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType);

        var second =
            ComplianceOperationsAutomationChangeContracts
                .BuildIdempotencyKey(
                    conditionId,
                    1,
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType);

        Assert.Equal(
            first,
            second);
    }

    [Fact]
    public void Recurrence_generation_has_distinct_idempotency_identity()
    {
        var conditionId =
            Guid.Parse(
                "9efea22b-4050-4308-b7b4-a7194d074b89");

        var initial =
            ComplianceOperationsAutomationChangeContracts
                .BuildIdempotencyKey(
                    conditionId,
                    1,
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType);

        var recurrence =
            ComplianceOperationsAutomationChangeContracts
                .BuildIdempotencyKey(
                    conditionId,
                    3,
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType);

        Assert.NotEqual(
            initial,
            recurrence);
    }

    [Fact]
    public void Automation_transition_fingerprint_is_deterministic()
    {
        var conditionId =
            Guid.Parse(
                "9efea22b-4050-4308-b7b4-a7194d074b89");

        var deviceId =
            Guid.Parse(
                "ca33a502-1d8b-4c32-a722-9b16d653a6f4");

        const string details =
            """{"missingRequiredSourceKeys":["Defender"]}""";

        var first =
            ComplianceOperationsAutomationChangeContracts
                .ComputeTransitionFingerprint(
                    conditionId,
                    1,
                    deviceId,
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType,
                    details);

        var second =
            ComplianceOperationsAutomationChangeContracts
                .ComputeTransitionFingerprint(
                    conditionId,
                    1,
                    deviceId,
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType,
                    details);

        Assert.Equal(
            first,
            second);

        Assert.Equal(
            64,
            first.Length);
    }

    [Fact]
    public void Missing_coverage_remains_computed_not_source_driven()
    {
        Assert.False(
            ComplianceOperationsChangeDetectionRules
                .IsSourceDrivenChangeType(
                    ComplianceOperationsDeviceCoverageRules
                        .ChangeType));
    }
}