using System.Text.Json;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.OperatingCalendar;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsServiceAccountReviewPolicyTests
{
    private static readonly JsonSerializerOptions JsonOptions =
        ComplianceOperationsSettingsDefaults.JsonOptions;

    private static ComplianceServiceAccountRulesConfiguration ValidRules() =>
        new()
        {
            EnabledSignalKeys = ["name-pattern", "source-type"],
            NamePatterns = ["^svc"],
            CandidateThreshold = 2,
            ExcludedCanonicalUserIds = [],
            AllowedReviewCadenceKeys = ["Monthly", "Quarterly"],
            DefaultReviewCadenceKey = "Monthly"
        };

    private static string NormalizeJson(ComplianceServiceAccountRulesConfiguration value) =>
        ComplianceOperationsSettingsSchema.Normalize(
            ComplianceOperationsSettingsSectionKeys.ServiceAccountRules,
            JsonSerializer.SerializeToElement(value, JsonOptions))
        .ConfigurationJson;

    private static ComplianceServiceAccountRulesConfiguration Read(string json) =>
        JsonSerializer.Deserialize<ComplianceServiceAccountRulesConfiguration>(
            json, JsonOptions)!;

    [Fact]
    public void Legacy_settings_remain_unconfigured()
    {
        using var document = JsonDocument.Parse(
            """
            {"enabledSignalKeys":["name-pattern"],"namePatterns":["^svc"],"candidateThreshold":1,"excludedCanonicalUserIds":[]}
            """);
        var result = Read(ComplianceOperationsSettingsSchema.Normalize(
            ComplianceOperationsSettingsSectionKeys.ServiceAccountRules,
            document.RootElement).ConfigurationJson);

        Assert.Empty(result.AllowedReviewCadenceKeys);
        Assert.Null(result.DefaultReviewCadenceKey);
        Assert.False(ComplianceServiceAccountReviewPolicyRules.Normalize(
            result.AllowedReviewCadenceKeys, result.DefaultReviewCadenceKey).IsConfigured);
    }

    [Fact]
    public void Defaults_do_not_invent_a_tenant_policy()
    {
        var defaults = ComplianceOperationsSettingsDefaults.GetConfiguration(
            ComplianceOperationsSettingsSectionKeys.ServiceAccountRules);

        var value = Read(defaults.GetRawText());
        Assert.Empty(value.AllowedReviewCadenceKeys);
        Assert.Null(value.DefaultReviewCadenceKey);

        var normalized = Read(NormalizeJson(value));
        Assert.Empty(normalized.AllowedReviewCadenceKeys);
        Assert.Null(normalized.DefaultReviewCadenceKey);
    }

    [Fact]
    public void Policy_roundtrip_preserves_detection_and_exclusions()
    {
        var original = ValidRules();
        var excludedId = Guid.NewGuid();
        original.ExcludedCanonicalUserIds.Add(excludedId);
        var json = NormalizeJson(original);
        var result = Read(json);

        Assert.Equal(original.EnabledSignalKeys, result.EnabledSignalKeys);
        Assert.Equal(original.NamePatterns, result.NamePatterns);
        Assert.Equal(original.CandidateThreshold, result.CandidateThreshold);
        Assert.Equal(original.ExcludedCanonicalUserIds, result.ExcludedCanonicalUserIds);
        Assert.Equal(original.AllowedReviewCadenceKeys, result.AllowedReviewCadenceKeys);
        Assert.Equal(original.DefaultReviewCadenceKey, result.DefaultReviewCadenceKey);

        using var document = JsonDocument.Parse(json);
        Assert.True(document.RootElement.TryGetProperty("allowedReviewCadenceKeys", out _));
        Assert.True(document.RootElement.TryGetProperty("defaultReviewCadenceKey", out _));
        Assert.False(document.RootElement.TryGetProperty("AllowedReviewCadenceKeys", out _));
    }

    [Fact]
    public void Normalization_uses_stable_catalog_order()
    {
        var value = ValidRules();
        value.AllowedReviewCadenceKeys = ["Annual", "Weekly", "Monthly"];
        value.DefaultReviewCadenceKey = " Monthly ";
        var result = Read(NormalizeJson(value));

        Assert.Equal(new[] { "Weekly", "Monthly", "Annual" }, result.AllowedReviewCadenceKeys);
        Assert.Equal("Monthly", result.DefaultReviewCadenceKey);
        Assert.Equal(new[] { "Annual", "Weekly", "Monthly" }, value.AllowedReviewCadenceKeys);
    }

    [Fact]
    public void Repeated_normalization_is_idempotent()
    {
        var first = NormalizeJson(ValidRules());
        Assert.Equal(first, NormalizeJson(Read(first)));
    }

    [Fact]
    public void Catalog_uses_the_canonical_calendar_contract()
    {
        var expected = new[]
        {
            ("Weekly", "Weekly", "FREQ=WEEKLY;INTERVAL=1"),
            ("Biweekly", "Every two weeks", "FREQ=WEEKLY;INTERVAL=2"),
            ("Monthly", "Monthly", "FREQ=MONTHLY;INTERVAL=1"),
            ("Quarterly", "Quarterly", "FREQ=MONTHLY;INTERVAL=3"),
            ("SemiAnnual", "Every six months", "FREQ=MONTHLY;INTERVAL=6"),
            ("Annual", "Annually", "FREQ=YEARLY;INTERVAL=1")
        };

        var actual = ComplianceServiceAccountReviewPolicyRules.SupportedCadences;
        Assert.Equal(expected.Length, actual.Count);
        for (var index = 0; index < expected.Length; index++)
        {
            Assert.Equal(expected[index].Item1, actual[index].Key);
            Assert.Equal(expected[index].Item2, actual[index].Label);
            Assert.Equal(expected[index].Item3, actual[index].RecurrenceRule);
            Assert.True(CalendarRecurrenceRules.IsSupported(actual[index].RecurrenceRule));
            _ = CalendarRecurrenceSchedule.Parse(actual[index].RecurrenceRule);
        }
    }

    [Fact]
    public void Rejected_policy_does_not_modify_input()
    {
        var allowed = new List<string> { "Monthly", "Monthly" };
        Assert.Throws<ComplianceOperationsSettingsValidationException>(() =>
            ComplianceServiceAccountReviewPolicyRules.Normalize(allowed, "Monthly"));
        Assert.Equal(new[] { "Monthly", "Monthly" }, allowed);
    }

    [Fact]
    public void Detection_validation_still_applies()
    {
        var value = ValidRules();
        value.CandidateThreshold = 3;
        var exception = Assert.Throws<ComplianceOperationsSettingsValidationException>(
            () => NormalizeJson(value));
        Assert.Equal("compliance.settings.service_accounts.threshold_invalid", exception.Code);
    }

    [Theory]
    [InlineData("Weekly")]
    [InlineData("Biweekly")]
    [InlineData("Monthly")]
    [InlineData("Quarterly")]
    [InlineData("SemiAnnual")]
    [InlineData("Annual")]
    public void Every_supported_cadence_can_be_explicitly_selected(string key)
    {
        var value = ValidRules();
        value.AllowedReviewCadenceKeys = [key];
        value.DefaultReviewCadenceKey = key;
        var result = Read(NormalizeJson(value));

        Assert.Equal(new[] { key }, result.AllowedReviewCadenceKeys);
        Assert.Equal(key, result.DefaultReviewCadenceKey);
    }

    public static IEnumerable<object?[]> InvalidPolicies()
    {
        yield return [null, null, "collection_required"];
        yield return [Array.Empty<string>(), "Monthly", "default_not_allowed"];
        yield return [new[] { "Monthly" }, null, "default_required"];
        yield return [new[] { "Monthly" }, " ", "default_required"];
        yield return [new[] { "Unknown" }, "Unknown", "cadence_invalid"];
        yield return [new[] { "monthly" }, "monthly", "cadence_invalid"];
        yield return [new[] { "Monthly", "Monthly" }, "Monthly", "cadence_duplicate"];
        yield return [new[] { "Monthly" }, "Annual", "default_not_allowed"];
        yield return [new string[] { null! }, "Monthly", "cadence_invalid"];
        yield return [
            new[] { "Weekly", "Biweekly", "Monthly", "Quarterly", "SemiAnnual", "Annual", "Weekly" },
            "Weekly",
            "limit_exceeded"
        ];
    }

    [Theory]
    [MemberData(nameof(InvalidPolicies))]
    public void Invalid_policy_fails_in_the_existing_settings_write_schema(
        string[]? allowed,
        string? defaultKey,
        string expectedSuffix)
    {
        var value = ValidRules();
        value.AllowedReviewCadenceKeys = allowed?.ToList()!;
        value.DefaultReviewCadenceKey = defaultKey;

        var exception = Assert.Throws<ComplianceOperationsSettingsValidationException>(
            () => NormalizeJson(value));

        Assert.Equal(
            "compliance.settings.service_accounts.review_policy." + expectedSuffix,
            exception.Code);
    }
}
