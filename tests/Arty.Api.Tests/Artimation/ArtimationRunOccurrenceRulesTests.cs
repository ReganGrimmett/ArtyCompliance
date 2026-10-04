using Arty.Application.Artimation.Scheduling;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunOccurrenceRulesTests
{
    private static DateTime U(string value) => DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);

    [Theory]
    [InlineData("FREQ=DAILY", "2020-01-01T12:00:00Z", "2030-05-06T12:00:00Z", "2030-05-06T12:00:00Z")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO,WE", "2026-10-04T12:00:00Z", "2026-10-08T12:00:00Z", "2026-10-07T12:00:00Z")]
    [InlineData("FREQ=MONTHLY;BYMONTHDAY=31", "2020-01-31T12:00:00Z", "2026-04-30T13:00:00Z", "2026-03-31T12:00:00Z")]
    [InlineData("FREQ=YEARLY;BYMONTHDAY=29", "2020-02-29T12:00:00Z", "2027-12-31T23:00:00Z", "2024-02-29T12:00:00Z")]
    public void BoundedLatestPreservesCalendarDailyWeeklyMonth31AndLeapYear(string rule, string anchor, string threshold, string expected)
    {
        var recurrence = new ArtimationRunRecurrence(U(anchor), "UTC", rule);
        var value = ArtimationRunOccurrenceRules.LatestAtOrBefore(recurrence, recurrence.AnchorUtc, U(threshold));
        Assert.Equal(U(expected), value);
        Assert.Equal(value, ArtimationRunOccurrenceRules.FirstAtOrAfter(recurrence, value!.Value));
        var following = ArtimationRunOccurrenceRules.Next(recurrence, value.Value); Assert.True(following > U(threshold));
    }
    [Theory]
    [InlineData("2026-10-31T05:30:00Z", "2026-11-01T06:30:00Z", "2026-11-01T05:30:00Z")]
    [InlineData("2026-03-07T07:30:00Z", "2026-03-08T07:15:00Z", "2026-03-08T07:00:00Z")]
    public void LatestDueKeepsExistingEarlierAmbiguityAndFirstValidSpringGap(string anchor, string threshold, string expected)
    {
        var recurrence = new ArtimationRunRecurrence(U(anchor), "America/New_York", "FREQ=DAILY");
        Assert.Equal(U(expected), ArtimationRunOccurrenceRules.LatestAtOrBefore(recurrence, recurrence.AnchorUtc, U(threshold)));
    }
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(0, 1, true)]
    [InlineData(300, 299, false)]
    [InlineData(300, 300, false)]
    [InlineData(300, 301, true)]
    [InlineData(86400, 86400, false)]
    [InlineData(86400, 86401, true)]
    public void SkipMissedUsesSealedGraceInclusiveBoundaryWithoutPollBuckets(int grace, int late, bool missed)
    {
        var anchor = U("2026-10-04T12:00:00Z");
        var recurrence = new ArtimationRunRecurrence(anchor, "UTC", "FREQ=DAILY", MisfirePolicy: "SkipMissed", MisfireGraceSeconds: grace);
        var decision = ArtimationRunOccurrenceRules.Decide(recurrence, anchor, anchor.AddSeconds(late));
        Assert.Equal(missed, decision.SkipMisfire); Assert.Equal(anchor, decision.ScheduledForUtc);
        Assert.Equal(missed ? "Missed" : "None", decision.RangeDisposition);
        Assert.Equal(missed, decision.SkippedThroughUtc.HasValue);
    }
    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(100)]
    public void SingleCatchUpAdmissionPreservesOldestCursorAndLeavesRemainingBacklog(int cap)
    {
        var anchor = U("2020-01-01T12:00:00Z");
        var recurrence = new ArtimationRunRecurrence(anchor, "UTC", "FREQ=DAILY", MisfirePolicy: "CatchUpBounded", MaximumCatchUpOccurrences: cap);
        var decision = ArtimationRunOccurrenceRules.Decide(recurrence, anchor, U("2026-10-04T12:00:00Z"));
        Assert.Equal(anchor, decision.ScheduledForUtc); Assert.Equal(anchor.AddDays(1), decision.NextOccurrenceUtc);
        Assert.False(decision.SkipMisfire); Assert.Null(decision.SkippedThroughUtc); Assert.Equal("None", decision.RangeDisposition);
    }
    [Theory]
    [InlineData("future")]
    [InlineData("kind")]
    [InlineData("microseconds")]
    [InlineData("off-recurrence")]
    public void ArbitraryDueCursorCannotReplaceCanonicalPublishedOccurrence(string invalid)
    {
        var anchor = U("2026-10-04T12:00:00Z"); var recurrence = new ArtimationRunRecurrence(anchor, "UTC", "FREQ=DAILY");
        var cursor = invalid switch { "future" => anchor.AddDays(1), "kind" => DateTime.SpecifyKind(anchor, DateTimeKind.Unspecified),
            "microseconds" => anchor.AddTicks(1), _ => anchor.AddHours(1) };
        Assert.Throws<ArgumentException>(() => ArtimationRunOccurrenceRules.Decide(recurrence, cursor, anchor));
    }
    [Fact]
    public void CoalesceLongDowntimeRecordsOnlyExactRangeBoundsAndLatestDue()
    {
        var anchor = U("2000-01-01T12:00:00Z"); var now = U("2026-10-04T17:00:00Z");
        var decision = ArtimationRunOccurrenceRules.Decide(new(anchor, "UTC", "FREQ=DAILY"), anchor, now);
        Assert.Equal(U("2026-10-04T12:00:00Z"), decision.ScheduledForUtc);
        Assert.Equal(U("2026-10-03T12:00:00Z"), decision.SkippedThroughUtc);
        Assert.Equal(U("2026-10-05T12:00:00Z"), decision.NextOccurrenceUtc); Assert.Equal("Coalesced", decision.RangeDisposition);
        Assert.Equal(anchor, decision.EvaluationFromUtc); Assert.False(decision.SkipMisfire);
    }
    [Fact]
    public void ExclusiveEndAndOneShotExhaustionPreserveRealDueHistory()
    {
        var anchor = U("2026-10-04T12:00:00Z"); var end = anchor.AddDays(2);
        var recurring = new ArtimationRunRecurrence(anchor, "UTC", "FREQ=DAILY", end);
        Assert.Equal(anchor.AddDays(1), ArtimationRunOccurrenceRules.LatestAtOrBefore(recurring, anchor, end.AddYears(5)));
        Assert.Null(ArtimationRunOccurrenceRules.FirstAtOrAfter(recurring, end));
        var oneShot = new ArtimationRunRecurrence(anchor, "UTC", null);
        Assert.Null(ArtimationRunOccurrenceRules.LatestAtOrBefore(oneShot, anchor, anchor.AddTicks(-10)));
        var decision = ArtimationRunOccurrenceRules.Decide(oneShot, anchor, anchor.AddHours(1));
        Assert.Equal(anchor, decision.ScheduledForUtc); Assert.Null(decision.NextOccurrenceUtc); Assert.Null(decision.SkippedThroughUtc);
    }
    [Fact]
    public void WindowsAndIanaNamesChooseTheSameExactAmbiguousOccurrence()
    {
        var anchor = U("2026-10-31T05:30:00Z"); var now = U("2026-11-01T06:30:00Z");
        Assert.Equal(ArtimationRunOccurrenceRules.Decide(new(anchor, "America/New_York", "FREQ=DAILY"), anchor, now),
            ArtimationRunOccurrenceRules.Decide(new(anchor, "Eastern Standard Time", "FREQ=DAILY"), anchor, now));
    }
}