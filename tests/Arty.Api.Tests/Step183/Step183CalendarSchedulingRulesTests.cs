using Arty.Application.OperatingCalendar;

namespace Arty.Api.Tests.Step183;

public sealed class Step183CalendarSchedulingRulesTests
{
    [Fact]
    public void Non_utc_interval_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () =>
                CalendarSchedulingRules
                    .ValidateUtcInterval(
                        DateTime.SpecifyKind(
                            DateTime.Today,
                            DateTimeKind.Local),
                        DateTime.SpecifyKind(
                            DateTime.Today.AddHours(1),
                            DateTimeKind.Local)));
    }

    [Fact]
    public void Non_positive_interval_is_rejected()
    {
        var value =
            new DateTime(
                2026,
                9,
                1,
                12,
                0,
                0,
                DateTimeKind.Utc);

        Assert.Throws<ArgumentException>(
            () =>
                CalendarSchedulingRules
                    .ValidateUtcInterval(
                        value,
                        value));
    }

    [Fact]
    public void Overlapping_intervals_are_detected()
    {
        var start =
            Utc(2026, 9, 1, 12);

        Assert.True(
            CalendarSchedulingRules.Overlaps(
                start,
                start.AddHours(4),
                start.AddHours(3),
                start.AddHours(6)));
    }

    [Fact]
    public void Adjacent_intervals_do_not_overlap()
    {
        var start =
            Utc(2026, 9, 1, 12);

        Assert.False(
            CalendarSchedulingRules.Overlaps(
                start,
                start.AddHours(4),
                start.AddHours(4),
                start.AddHours(6)));
    }

    [Fact]
    public void Null_capacity_means_no_ceiling()
    {
        CalendarSchedulingRules
            .ValidateDailyCapacity(null);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10001)]
    public void Invalid_capacity_is_rejected(
        int value)
    {
        Assert.Throws<ArgumentException>(
            () =>
                CalendarSchedulingRules
                    .ValidateDailyCapacity(
                        value));
    }

    [Fact]
    public void Assessment_stable_key_is_deterministic()
    {
        var id =
            Guid.Parse(
                "69c5d975-306b-4ae6-9349-20efb58ee894");

        Assert.Equal(
            "assessment:69c5d975-306b-4ae6-9349-20efb58ee894",
            CalendarSchedulingRules
                .AssessmentStableKey(id));
    }

    [Fact]
    public void Multi_day_schedule_enumerates_every_local_day()
    {
        var days =
            CalendarSchedulingRules
                .EnumerateLocalDates(
                    Utc(2026, 9, 1, 12),
                    Utc(2026, 9, 3, 12),
                    TimeZoneInfo.Utc);

        Assert.Equal(
            3,
            days.Count);
    }

    private static DateTime Utc(
        int year,
        int month,
        int day,
        int hour) =>
        new(
            year,
            month,
            day,
            hour,
            0,
            0,
            DateTimeKind.Utc);
}