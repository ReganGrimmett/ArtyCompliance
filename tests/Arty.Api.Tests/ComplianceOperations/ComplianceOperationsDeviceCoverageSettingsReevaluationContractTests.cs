using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsDeviceCoverageSettingsReevaluationContractTests
{
    [Fact]
    public void Both_real_settings_mutation_paths_trigger_reevaluation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSettingsTenantService.cs");

        var invocationCount =
            Regex.Matches(
                source,
                @"await\s+ReevaluateDeviceCoverageBeforeSettingsPersistenceAsync\(")
            .Count;

        Assert.Equal(
            2,
            invocationCount);
    }

    [Fact]
    public void Coverage_reevaluation_occurs_before_existing_atomic_save()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSettingsTenantService.cs");

        AssertReevaluationBeforeSave(
            source,
            "ComplianceOperationsSettingsChangeKinds.Created");

        AssertReevaluationBeforeSave(
            source,
            "ComplianceOperationsSettingsChangeKinds.Updated");
    }

    [Fact]
    public void Coverage_reevaluation_helper_does_not_persist_independently()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSettingsTenantService.cs");

        var helperStart =
            source.IndexOf(
                "STEP240GCHB_DEVICE_COVERAGE_SETTINGS_REEVALUATION",
                StringComparison.Ordinal);

        var saveHelperStart =
            source.IndexOf(
                "private async Task SaveAsync(",
                helperStart,
                StringComparison.Ordinal);

        Assert.True(
            helperStart >= 0);

        Assert.True(
            saveHelperStart > helperStart);

        var helper =
            source.Substring(
                helperStart,
                saveHelperStart - helperStart);

        Assert.DoesNotContain(
            "SaveChangesAsync",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            "DeviceCoverageRules",
            helper,
            StringComparison.Ordinal);

        Assert.Contains(
            "EvaluateTargetWithRequiredSourcesAsync",
            helper,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Target_evaluator_accepts_new_required_sources_without_reloading_settings()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsDeviceCoverageAutomationService.cs");

        Assert.Contains(
            "EvaluateTargetWithRequiredSourcesAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IReadOnlyList<string> requiredSourceKeys",
            source,
            StringComparison.Ordinal);

        var coreStart =
            source.IndexOf(
                "EvaluateTargetWithRequiredSourcesAsync",
                StringComparison.Ordinal);

        var coreEnd =
            source.IndexOf(
                "private static AutomationTransition ApplyEvaluation(",
                coreStart,
                StringComparison.Ordinal);

        Assert.True(
            coreStart >= 0);

        Assert.True(
            coreEnd > coreStart);

        var core =
            source.Substring(
                coreStart,
                coreEnd - coreStart);

        Assert.DoesNotContain(
            "LoadCoverageAsync(",
            core,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Non_required_observed_source_is_not_expected_not_missing()
    {
        var evaluation =
            ComplianceOperationsDeviceCoverageRules
                .Evaluate(
                    new[]
                    {
                        "Intune"
                    },
                    new[]
                    {
                        "Defender"
                    });

        Assert.Contains(
            "Intune",
            evaluation.MissingRequiredSourceKeys);

        Assert.DoesNotContain(
            "Defender",
            evaluation.MissingRequiredSourceKeys);

        Assert.Contains(
            evaluation.SourceStates,
            state =>
                string.Equals(
                    state.SourceKey,
                    "Defender",
                    StringComparison.Ordinal) &&
                !state.Expected &&
                state.Observed &&
                string.Equals(
                    state.Status,
                    ComplianceOperationsDeviceCoverageStatuses
                        .NotExpected,
                    StringComparison.Ordinal));
    }

    private static void AssertReevaluationBeforeSave(
        string source,
        string changeKindMarker)
    {
        var marker =
            source.IndexOf(
                changeKindMarker,
                StringComparison.Ordinal);

        Assert.True(
            marker >= 0);

        var reevaluation =
            source.IndexOf(
                "await ReevaluateDeviceCoverageBeforeSettingsPersistenceAsync(",
                marker,
                StringComparison.Ordinal);

        var save =
            source.IndexOf(
                "await SaveAsync(",
                marker,
                StringComparison.Ordinal);

        Assert.True(
            reevaluation > marker);

        Assert.True(
            save > reevaluation);
    }

    private static string ReadRepositoryFile(
        params string[] relativeParts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var parts =
                new string[
                    relativeParts.Length + 1];

            parts[0] =
                directory.FullName;

            Array.Copy(
                relativeParts,
                0,
                parts,
                1,
                relativeParts.Length);

            var candidate =
                Path.Combine(
                    parts);

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "Could not locate repository source file.");
    }
}