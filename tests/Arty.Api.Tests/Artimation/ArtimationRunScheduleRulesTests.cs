using Arty.Application.Artimation.Scheduling;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunScheduleRulesTests
{
    private static DateTime Utc(int year, int month, int day, int hour = 0, int minute = 0) => new(year, month, day, hour, minute, 0, DateTimeKind.Utc);
    [Fact]
    public void OneShotInclusiveThresholdAndExclusiveEndDoNotInventLaterOccurrences()
    {
        var recurrence = new ArtimationRunRecurrence(Utc(2026, 10, 5), "UTC", null, Utc(2026, 10, 6));
        Assert.Equal(new[] { recurrence.AnchorUtc }, ArtimationRunScheduleRules.Preview(recurrence, recurrence.AnchorUtc, 100));
        Assert.Empty(ArtimationRunScheduleRules.Preview(recurrence, recurrence.AnchorUtc.AddTicks(1), 100));
    }
    [Fact]
    public void PreviewKeepsExistingSpringGapAndFallAmbiguitySemantics()
    {
        var spring = new ArtimationRunRecurrence(Utc(2026, 3, 7, 7, 30), "America/New_York", "FREQ=DAILY");
        Assert.Equal(new[] { Utc(2026, 3, 7, 7, 30), Utc(2026, 3, 8, 7), Utc(2026, 3, 9, 6, 30) },
            ArtimationRunScheduleRules.Preview(spring, spring.AnchorUtc, 3));
        var fall = new ArtimationRunRecurrence(Utc(2026, 10, 31, 5, 30), "America/New_York", "FREQ=DAILY");
        Assert.Equal(new[] { Utc(2026, 10, 31, 5, 30), Utc(2026, 11, 1, 5, 30), Utc(2026, 11, 2, 6, 30) },
            ArtimationRunScheduleRules.Preview(fall, fall.AnchorUtc, 3));
    }
    [Fact]
    public void Month31SkipsShortMonths()
    {
        var recurrence = new ArtimationRunRecurrence(Utc(2026, 1, 31, 12), "UTC", "FREQ=MONTHLY;BYMONTHDAY=31");
        Assert.Equal(new[] { Utc(2026, 1, 31, 12), Utc(2026, 3, 31, 12), Utc(2026, 5, 31, 12) },
            ArtimationRunScheduleRules.Preview(recurrence, recurrence.AnchorUtc, 3));
    }
    [Fact]
    public void LeapDayYearlySkipsNonLeapYears()
    {
        var recurrence = new ArtimationRunRecurrence(Utc(2024, 2, 29, 12), "UTC", "FREQ=YEARLY");
        Assert.Equal(new[] { Utc(2024, 2, 29, 12), Utc(2028, 2, 29, 12), Utc(2032, 2, 29, 12) },
            ArtimationRunScheduleRules.Preview(recurrence, recurrence.AnchorUtc, 3));
    }
    [Fact]
    public void WindowsAndIanaZonesUseTheSameCanonicalRuleAndInstants()
    {
        var recurrence = new ArtimationRunRecurrence(Utc(2026, 3, 7, 7, 30), "Eastern Standard Time", " byday=fr,mo;interval=2;freq=weekly ");
        var normalized = ArtimationRunScheduleRules.Normalize(recurrence);
        Assert.Equal("FREQ=WEEKLY;INTERVAL=2;BYDAY=MO,FR", normalized.RecurrenceRule);
        Assert.Equal(ArtimationRunScheduleRules.Preview(recurrence, recurrence.AnchorUtc, 5),
            ArtimationRunScheduleRules.Preview(recurrence with { TimeZoneId = "America/New_York" }, recurrence.AnchorUtc, 5));
    }
    [Fact]
    public void EndIsExclusiveAndPreviewIsBounded()
    {
        var recurrence = new ArtimationRunRecurrence(Utc(2026, 10, 5), "UTC", "FREQ=DAILY", Utc(2026, 10, 7));
        Assert.Equal(new[] { Utc(2026, 10, 5), Utc(2026, 10, 6) }, ArtimationRunScheduleRules.Preview(recurrence, recurrence.AnchorUtc, 100));
        Assert.Empty(ArtimationRunScheduleRules.Preview(recurrence, recurrence.EndsAtUtc!.Value, 100));
        Assert.Throws<ArgumentException>(() => ArtimationRunScheduleRules.Preview(recurrence, recurrence.AnchorUtc, 101));
        Assert.Throws<ArgumentException>(() => ArtimationRunScheduleRules.Preview(recurrence, recurrence.AnchorUtc, 0));
    }
    [Fact]
    public void SubMicrosecondAnchorsAreNormalizedBeforeSealAndPreview()
    {
        var anchor = Utc(2026, 10, 5).AddTicks(19);
        var recurrence = ArtimationRunScheduleRules.Normalize(new(anchor, "utc", null, null));
        Assert.Equal(anchor.AddTicks(-9), recurrence.AnchorUtc);
        Assert.Equal("UTC", recurrence.TimeZoneId);
        Assert.Equal(DateTimeKind.Utc, recurrence.AnchorUtc.Kind);
    }
    [Fact]
    public void ConfiguredMisfireGraceHasAnExplicitDefaultAndBoundedZeroAndDayValues()
    {
        var recurrence = new ArtimationRunRecurrence(Utc(2026, 10, 5), "UTC", "FREQ=DAILY");
        Assert.Equal(300, ArtimationRunScheduleRules.Normalize(recurrence).MisfireGraceSeconds);
        Assert.Equal(0, ArtimationRunScheduleRules.Normalize(recurrence with { MisfireGraceSeconds = 0 }).MisfireGraceSeconds);
        Assert.Equal(86400, ArtimationRunScheduleRules.Normalize(recurrence with { MisfireGraceSeconds = 86400 }).MisfireGraceSeconds);
    }
    [Theory]
    [InlineData(-1)]
    [InlineData(86401)]
    public void UnboundedGraceRejects(int grace) => Assert.Throws<ArgumentException>(() => ArtimationRunScheduleRules.Normalize(
        new(Utc(2026, 10, 5), "UTC", "FREQ=DAILY", null, MisfireGraceSeconds: grace)));
    [Theory]
    [InlineData("FREQ=HOURLY")]
    [InlineData("FREQ=DAILY;COUNT=2")]
    [InlineData("FREQ=DAILY;UNTIL=20261010")]
    [InlineData("FREQ=DAILY;INTERVAL=0")]
    [InlineData("FREQ=DAILY;INTERVAL=5201")]
    [InlineData("FREQ=DAILY;FREQ=WEEKLY")]
    [InlineData("FREQ=WEEKLY;BYDAY=XX")]
    [InlineData("FREQ=MONTHLY;BYMONTHDAY=0")]
    public void UnsupportedRecurrenceRejectsInsteadOfChangingMeaning(string rule) =>
        Assert.Throws<ArgumentException>(() => ArtimationRunScheduleRules.Normalize(new(Utc(2026, 10, 5), "UTC", rule, null)));
    [Theory]
    [InlineData("Unknown", 1, "SkipWhileActive", 1)]
    [InlineData("CatchUpBounded", 0, "SkipWhileActive", 1)]
    [InlineData("CatchUpBounded", 101, "SkipWhileActive", 1)]
    [InlineData("CoalesceLatest", 2, "SkipWhileActive", 1)]
    [InlineData("SkipMissed", 1, "Unknown", 1)]
    [InlineData("SkipMissed", 1, "AllowBounded", 0)]
    [InlineData("SkipMissed", 1, "AllowBounded", 9)]
    [InlineData("SkipMissed", 1, "SkipWhileActive", 2)]
    public void UnsupportedOrUnboundedOperationalPolicyRejects(string misfire, int catchUp, string overlap, int concurrency) =>
        Assert.Throws<ArgumentException>(() => ArtimationRunScheduleRules.Normalize(new(Utc(2026, 10, 5), "UTC", null, null, misfire, catchUp, overlap, concurrency)));
    [Theory]
    [InlineData("anchor")]
    [InlineData("end")]
    [InlineData("threshold")]
    public void LocalOrUnspecifiedInstantsNeverBecomeImplicitUtc(string field)
    {
        var recurrence = new ArtimationRunRecurrence(Utc(2026, 10, 5), "UTC", "FREQ=DAILY", Utc(2026, 10, 10));
        if (field == "anchor") recurrence = recurrence with { AnchorUtc = DateTime.SpecifyKind(recurrence.AnchorUtc, DateTimeKind.Unspecified) };
        if (field == "end") recurrence = recurrence with { EndsAtUtc = DateTime.SpecifyKind(recurrence.EndsAtUtc!.Value, DateTimeKind.Local) };
        var threshold = field == "threshold" ? DateTime.SpecifyKind(recurrence.AnchorUtc, DateTimeKind.Unspecified) : Utc(2026, 10, 5);
        Assert.Throws<ArgumentException>(() => ArtimationRunScheduleRules.Preview(recurrence, threshold, 3));
    }
}