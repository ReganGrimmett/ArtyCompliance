using System.Text.Json;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.OperatingCalendar;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsServiceAccountReviewScheduleTests
{
    private static DateTime Utc(int year, int month, int day) =>
        new(year, month, day, 0, 0, 0, DateTimeKind.Utc);

    private static ComplianceServiceAccountResolvedReviewPolicy Policy(string? expiration = null) =>
        new(new(true, new string('a', 64),
            ComplianceServiceAccountReviewPolicyRules.SupportedCadences,
            "Monthly", expiration), "{}");

    private static ComplianceServiceAccountReviewScheduleInput Input(
        string key = "Monthly", DateTime? anchor = null) =>
        new(anchor ?? Utc(2026, 1, 15), key, new string('a', 64));

    [Theory]
    [InlineData("Weekly", 2026, 1, 22)]
    [InlineData("Biweekly", 2026, 1, 29)]
    [InlineData("Monthly", 2026, 2, 15)]
    [InlineData("Quarterly", 2026, 4, 15)]
    [InlineData("SemiAnnual", 2026, 7, 15)]
    [InlineData("Annual", 2027, 1, 15)]
    public void Supported_cadences_use_the_canonical_calendar(string key, int year, int month, int day)
    {
        var result = ComplianceServiceAccountReviewScheduling.Calculate(Policy(), Input(key), Utc(2026, 1, 15));
        Assert.Equal(Utc(year, month, day), result.NextReviewAtUtc);
        Assert.Equal(Utc(2026, 1, 15), result.ReviewAnchorUtc);
        Assert.Null(result.GovernanceExpiresAtUtc);
    }

    [Fact]
    public void Month_end_retains_existing_calendar_skip_semantics()
    {
        var input = Input(anchor: Utc(2026, 1, 31));
        var result = ComplianceServiceAccountReviewScheduling.Calculate(Policy(), input, input.ReviewAnchorUtc);
        Assert.Equal(CalendarRecurrenceSchedule.GetNextOccurrence(
            input.ReviewAnchorUtc, "UTC", "FREQ=MONTHLY;INTERVAL=1", input.ReviewAnchorUtc), result.NextReviewAtUtc);
        Assert.Equal(Utc(2026, 3, 31), result.NextReviewAtUtc);
    }

    [Fact]
    public void Leap_day_is_not_rewritten_as_a_different_day()
    {
        var input = Input("Annual", Utc(2024, 2, 29));
        var result = ComplianceServiceAccountReviewScheduling.Calculate(Policy(), input, input.ReviewAnchorUtc);
        Assert.Equal(Utc(2028, 2, 29), result.NextReviewAtUtc);
    }

    [Fact]
    public void Review_advances_the_occurrence_without_moving_the_anchor()
    {
        var result = ComplianceServiceAccountReviewScheduling.Calculate(
            Policy("Annual"), Input(), Utc(2026, 4, 20));
        Assert.Equal(Utc(2026, 1, 15), result.ReviewAnchorUtc);
        Assert.Equal(Utc(2026, 5, 15), result.NextReviewAtUtc);
        Assert.Equal(Utc(2027, 1, 15), result.GovernanceExpiresAtUtc);
    }

    [Fact]
    public void Future_anchor_begins_with_one_full_selected_period()
    {
        var result = ComplianceServiceAccountReviewScheduling.Calculate(
            Policy(), Input(anchor: Utc(2027, 1, 15)), Utc(2026, 1, 15));
        Assert.Equal(Utc(2027, 2, 15), result.NextReviewAtUtc);
    }

    [Theory]
    [InlineData("Automation Account")]
    [InlineData("monthly")]
    [InlineData("FREQ=DAILY")]
    [InlineData("")]
    public void Noncanonical_cadences_fail_closed(string key)
    {
        var error = Assert.Throws<ComplianceOperationsServiceAccountGovernanceException>(
            () => ComplianceServiceAccountReviewScheduling.Calculate(Policy(), Input(key), Utc(2026, 1, 15)));
        Assert.Equal(422, error.StatusCode);
    }

    [Fact]
    public void Stale_policy_is_a_conflict_not_a_default_substitution()
    {
        var error = Assert.Throws<ComplianceOperationsServiceAccountGovernanceException>(
            () => ComplianceServiceAccountReviewScheduling.Calculate(Policy(),
                Input() with { ExpectedPolicyToken = new string('b', 64) }, Utc(2026, 1, 15)));
        Assert.Equal(409, error.StatusCode);
        Assert.EndsWith("policy.stale", error.Code);
    }

    [Fact]
    public void Unconfigured_policy_cannot_create_a_schedule()
    {
        var policy = new ComplianceServiceAccountResolvedReviewPolicy(
            new(false, new string('a', 64), [], null, null), "{}");
        Assert.Throws<ComplianceOperationsServiceAccountGovernanceException>(
            () => ComplianceServiceAccountReviewScheduling.Calculate(policy, Input(), Utc(2026, 1, 15)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Non_UTC_and_time_of_day_anchors_are_rejected(bool withTime)
    {
        var anchor = withTime ? Utc(2026, 1, 15).AddHours(3)
            : DateTime.SpecifyKind(Utc(2026, 1, 15), DateTimeKind.Unspecified);
        Assert.Throws<ComplianceOperationsServiceAccountGovernanceException>(
            () => ComplianceServiceAccountReviewScheduling.Calculate(Policy(), Input(anchor: anchor), Utc(2026, 1, 15)));
    }

    [Fact]
    public void Expiration_requires_an_explicit_supported_administrative_selection()
    {
        Assert.Null(ComplianceServiceAccountReviewScheduling.NormalizeExpirationCadence(null, true));
        Assert.Equal("Annual", ComplianceServiceAccountReviewScheduling.NormalizeExpirationCadence("Annual", true));
        Assert.Throws<ComplianceOperationsSettingsValidationException>(
            () => ComplianceServiceAccountReviewScheduling.NormalizeExpirationCadence("Annual", false));
        Assert.Throws<ComplianceOperationsSettingsValidationException>(
            () => ComplianceServiceAccountReviewScheduling.NormalizeExpirationCadence("Every year", true));
    }

    [Fact]
    public void Applying_policy_never_reinterprets_a_legacy_expiration_as_an_anchor()
    {
        var legacy = Utc(2020, 7, 1);
        var profile = new ComplianceServiceAccountProfile { ExpirationOrReviewDateUtc = legacy };
        var policy = Policy("Annual");
        var result = ComplianceServiceAccountReviewScheduling.Calculate(policy, Input(), Utc(2026, 1, 15));
        ComplianceServiceAccountReviewScheduling.Apply(profile, result, policy);
        Assert.Equal(legacy, profile.ExpirationOrReviewDateUtc);
        Assert.Equal(Input().ReviewAnchorUtc, profile.ReviewAnchorUtc);
        Assert.Equal(policy.SnapshotJson, profile.ReviewPolicySnapshotJson);
    }
}
