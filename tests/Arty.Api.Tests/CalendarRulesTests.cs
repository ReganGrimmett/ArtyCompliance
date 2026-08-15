using Arty.Application.OperatingCalendar;

namespace Arty.Api.Tests.OperatingCalendar;

public sealed class CalendarRulesTests
{
    [Fact]
    public void Scheduled_CanCompleteOrCancel()
    {
        Assert.True(
            CalendarLifecycleRules.CanTransition(
                CalendarItemStatuses.Scheduled,
                CalendarItemStatuses.Completed));

        Assert.True(
            CalendarLifecycleRules.CanTransition(
                CalendarItemStatuses.Scheduled,
                CalendarItemStatuses.Cancelled));
    }

    [Fact]
    public void Completed_CanOnlyReopen()
    {
        Assert.True(
            CalendarLifecycleRules.CanTransition(
                CalendarItemStatuses.Completed,
                CalendarItemStatuses.Scheduled));

        Assert.False(
            CalendarLifecycleRules.CanTransition(
                CalendarItemStatuses.Completed,
                CalendarItemStatuses.Cancelled));
    }

    [Fact]
    public void SameStateTransition_IsRejected()
    {
        Assert.False(
            CalendarLifecycleRules.CanTransition(
                CalendarItemStatuses.Scheduled,
                CalendarItemStatuses.Scheduled));
    }

    [Theory]
    [InlineData("FREQ=DAILY")]
    [InlineData("FREQ=WEEKLY;INTERVAL=2")]
    [InlineData("FREQ=MONTHLY;BYMONTHDAY=1")]
    [InlineData("FREQ=YEARLY;INTERVAL=1")]
    public void SupportedRecurrenceRules_AreAccepted(
        string rule)
    {
        Assert.True(
            CalendarRecurrenceRules.IsSupported(
                rule));
    }

    [Fact]
    public void UnsupportedRecurrenceFrequency_IsRejected()
    {
        Assert.False(
            CalendarRecurrenceRules.IsSupported(
                "FREQ=HOURLY"));
    }
}