namespace Arty.Application.OperatingCalendar;

public static class CalendarSchedulingRules
{
    public const string AssessmentKind =
        "Assessment";

    public const int MaximumConfiguredDailyCapacity =
        10_000;

    public static void ValidateUtcInterval(
        DateTime startAtUtc,
        DateTime endAtUtc)
    {
        if (
            startAtUtc.Kind != DateTimeKind.Utc ||
            endAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Assessment schedule start and end must use UTC.");
        }

        if (endAtUtc <= startAtUtc)
        {
            throw new ArgumentException(
                "Assessment schedule end must be after its start.");
        }
    }

    public static bool Overlaps(
        DateTime firstStartUtc,
        DateTime firstEndUtc,
        DateTime secondStartUtc,
        DateTime secondEndUtc)
    {
        ValidateUtcInterval(
            firstStartUtc,
            firstEndUtc);

        ValidateUtcInterval(
            secondStartUtc,
            secondEndUtc);

        return
            firstStartUtc < secondEndUtc &&
            firstEndUtc > secondStartUtc;
    }

    public static void ValidateDailyCapacity(
        int? maximumAssessmentsPerDay)
    {
        if (!maximumAssessmentsPerDay.HasValue)
        {
            return;
        }

        if (
            maximumAssessmentsPerDay.Value < 1 ||
            maximumAssessmentsPerDay.Value >
                MaximumConfiguredDailyCapacity)
        {
            throw new ArgumentException(
                $"Daily Assessment capacity must be between 1 and {MaximumConfiguredDailyCapacity}, or null when no Organization capacity ceiling is configured.");
        }
    }

    public static TimeZoneInfo ResolveTimeZone(
        string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            throw new ArgumentException(
                "Scheduling time zone is required.");
        }

        var normalized =
            timeZoneId.Trim();

        if (
            TimeZoneInfo.TryFindSystemTimeZoneById(
                normalized,
                out var direct))
        {
            return direct;
        }

        if (
            TimeZoneInfo.TryConvertIanaIdToWindowsId(
                normalized,
                out var windowsId) &&
            TimeZoneInfo.TryFindSystemTimeZoneById(
                windowsId,
                out var windows))
        {
            return windows;
        }

        if (
            TimeZoneInfo.TryConvertWindowsIdToIanaId(
                normalized,
                out var ianaId) &&
            TimeZoneInfo.TryFindSystemTimeZoneById(
                ianaId,
                out var iana))
        {
            return iana;
        }

        throw new ArgumentException(
            $"Scheduling time zone '{normalized}' is invalid or unavailable on this runtime.");
    }

    public static string NormalizeTimeZoneId(
        string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            throw new ArgumentException(
                "Scheduling time zone is required.",
                nameof(timeZoneId));
        }

        var normalized =
            timeZoneId.Trim();

        if (
            string.Equals(
                normalized,
                "UTC",
                StringComparison.OrdinalIgnoreCase))
        {
            return "UTC";
        }

        var timeZone =
            ResolveTimeZone(normalized);

        if (
            TimeZoneInfo.TryConvertWindowsIdToIanaId(
                timeZone.Id,
                out var ianaId))
        {
            return ianaId;
        }

        return timeZone.Id;
    }

    public static IReadOnlyList<DateOnly>
        EnumerateLocalDates(
            DateTime startAtUtc,
            DateTime endAtUtc,
            TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        ValidateUtcInterval(
            startAtUtc,
            endAtUtc);

        var localStart =
            TimeZoneInfo.ConvertTimeFromUtc(
                startAtUtc,
                timeZone);

        /*
         * Schedule end is exclusive.
         */
        var lastInstant =
            endAtUtc.AddTicks(-1);

        var localEnd =
            TimeZoneInfo.ConvertTimeFromUtc(
                lastInstant,
                timeZone);

        var firstDate =
            DateOnly.FromDateTime(localStart);

        var lastDate =
            DateOnly.FromDateTime(localEnd);

        var results =
            new List<DateOnly>();

        for (
            var date = firstDate;
            date <= lastDate;
            date = date.AddDays(1))
        {
            results.Add(date);
        }

        return results;
    }

    public static (
        DateTime StartUtc,
        DateTime EndUtc)
        GetUtcDayRange(
            DateOnly localDate,
            TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        var localStart =
            DateTime.SpecifyKind(
                localDate.ToDateTime(
                    TimeOnly.MinValue),
                DateTimeKind.Unspecified);

        var localEnd =
            DateTime.SpecifyKind(
                localDate
                    .AddDays(1)
                    .ToDateTime(
                        TimeOnly.MinValue),
                DateTimeKind.Unspecified);

        if (
            timeZone.IsInvalidTime(localStart) ||
            timeZone.IsInvalidTime(localEnd))
        {
            throw new ArgumentException(
                $"Local calendar boundary for '{localDate}' is invalid in time zone '{timeZone.Id}'.");
        }

        return (
            TimeZoneInfo.ConvertTimeToUtc(
                localStart,
                timeZone),
            TimeZoneInfo.ConvertTimeToUtc(
                localEnd,
                timeZone));
    }

    public static string AssessmentStableKey(
        Guid assessmentId)
    {
        if (assessmentId == Guid.Empty)
        {
            throw new ArgumentException(
                "Assessment ID is required.",
                nameof(assessmentId));
        }

        return
            $"assessment:{assessmentId:D}";
    }
}