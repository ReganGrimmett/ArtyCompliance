using Arty.Application.OperatingCalendar;

namespace Arty.Api.Tests.OperatingCalendar;

public sealed class CalendarRecurrenceScheduleTests
{
    [Fact]
    public void Parses_weekly_interval_and_byday()
    {
        var value =
            CalendarRecurrenceSchedule.Parse(
                "FREQ=WEEKLY;INTERVAL=2;BYDAY=MO,WE");

        Assert.Equal(
            "WEEKLY",
            value.Frequency);

        Assert.Equal(
            2,
            value.Interval);

        Assert.Equal(
            new[]
            {
                DayOfWeek.Monday,
                DayOfWeek.Wednesday
            },
            value.ByDays);
    }

    [Fact]
    public void Rejects_unknown_rrule_field()
    {
        Assert.Throws<ArgumentException>(
            () =>
                CalendarRecurrenceSchedule.Parse(
                    "FREQ=WEEKLY;BYSECOND=10"));
    }

    [Fact]
    public void Rejects_invalid_interval()
    {
        Assert.Throws<ArgumentException>(
            () =>
                CalendarRecurrenceSchedule.Parse(
                    "FREQ=WEEKLY;INTERVAL=0"));
    }

    [Fact]
    public void Daily_interval_returns_next_occurrence()
    {
        var anchor =
            Utc(
                2026,
                1,
                1,
                14);

        Assert.Equal(
            Utc(
                2026,
                1,
                3,
                14),
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    anchor,
                    "UTC",
                    "FREQ=DAILY;INTERVAL=2",
                    anchor));
    }

    [Fact]
    public void Biweekly_defaults_to_anchor_weekday()
    {
        var anchor =
            Utc(
                2026,
                1,
                5,
                14);

        Assert.Equal(
            Utc(
                2026,
                1,
                19,
                14),
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    anchor,
                    "UTC",
                    "FREQ=WEEKLY;INTERVAL=2",
                    anchor));
    }

    [Fact]
    public void Weekly_byday_uses_selected_weekday()
    {
        var anchor =
            Utc(
                2026,
                1,
                5,
                14);

        Assert.Equal(
            Utc(
                2026,
                1,
                7,
                14),
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    anchor,
                    "UTC",
                    "FREQ=WEEKLY;BYDAY=MO,WE",
                    anchor));
    }

    [Fact]
    public void Monthly_bymonthday_is_respected()
    {
        var anchor =
            Utc(
                2026,
                1,
                1,
                14);

        Assert.Equal(
            Utc(
                2026,
                1,
                15,
                14),
            CalendarRecurrenceSchedule
                .GetFirstOccurrenceAtOrAfter(
                    anchor,
                    "UTC",
                    "FREQ=MONTHLY;BYMONTHDAY=15",
                    anchor));
    }

    [Fact]
    public void Bimonthly_uses_interval_two()
    {
        var anchor =
            Utc(
                2026,
                1,
                15,
                14);

        Assert.Equal(
            Utc(
                2026,
                3,
                15,
                14),
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    anchor,
                    "UTC",
                    "FREQ=MONTHLY;INTERVAL=2;BYMONTHDAY=15",
                    anchor));
    }

    [Fact]
    public void Quarterly_uses_monthly_interval_three()
    {
        var anchor =
            Utc(
                2026,
                1,
                15,
                14);

        Assert.Equal(
            Utc(
                2026,
                4,
                15,
                14),
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    anchor,
                    "UTC",
                    "FREQ=MONTHLY;INTERVAL=3;BYMONTHDAY=15",
                    anchor));
    }

    [Fact]
    public void Semiannual_uses_monthly_interval_six()
    {
        var anchor =
            Utc(
                2026,
                1,
                15,
                14);

        Assert.Equal(
            Utc(
                2026,
                7,
                15,
                14),
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    anchor,
                    "UTC",
                    "FREQ=MONTHLY;INTERVAL=6;BYMONTHDAY=15",
                    anchor));
    }

    [Fact]
    public void Annual_recurrence_preserves_anchor_month_and_day()
    {
        var anchor =
            Utc(
                2026,
                5,
                20,
                14);

        Assert.Equal(
            Utc(
                2027,
                5,
                20,
                14),
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    anchor,
                    "UTC",
                    "FREQ=YEARLY",
                    anchor));
    }

    [Fact]
    public void Invalid_dst_wall_time_shifts_forward_deterministically()
    {
        var anchor =
            Utc(
                2026,
                3,
                1,
                7,
                30);

        Assert.Equal(
            Utc(
                2026,
                3,
                8,
                7,
                0),
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    anchor,
                    "America/New_York",
                    "FREQ=WEEKLY",
                    anchor));
    }

    [Fact]
    public void Due_after_days_preserves_local_wall_clock_across_dst()
    {
        var scheduled =
            Utc(
                2026,
                3,
                7,
                14);

        Assert.Equal(
            Utc(
                2026,
                3,
                9,
                13),
            CalendarRecurrenceSchedule
                .GetDueAtUtc(
                    scheduled,
                    "America/New_York",
                    2));
    }

    private static DateTime Utc(
        int year,
        int month,
        int day,
        int hour,
        int minute = 0) =>
        new(
            year,
            month,
            day,
            hour,
            minute,
            0,
            DateTimeKind.Utc);
}