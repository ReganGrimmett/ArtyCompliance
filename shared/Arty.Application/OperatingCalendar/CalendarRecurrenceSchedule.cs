namespace Arty.Application.OperatingCalendar;

public sealed record CalendarRecurrenceDefinition(
    string Frequency,
    int Interval,
    IReadOnlyList<DayOfWeek> ByDays,
    int? ByMonthDay);

public static class CalendarRecurrenceSchedule
{
    private static readonly IReadOnlyDictionary<
        string,
        DayOfWeek> DayCodes =
        new Dictionary<string, DayOfWeek>(
            StringComparer.Ordinal)
        {
            ["MO"] = DayOfWeek.Monday,
            ["TU"] = DayOfWeek.Tuesday,
            ["WE"] = DayOfWeek.Wednesday,
            ["TH"] = DayOfWeek.Thursday,
            ["FR"] = DayOfWeek.Friday,
            ["SA"] = DayOfWeek.Saturday,
            ["SU"] = DayOfWeek.Sunday
        };

    public static CalendarRecurrenceDefinition Parse(
        string recurrenceRule)
    {
        if (
            string.IsNullOrWhiteSpace(
                recurrenceRule) ||
            !CalendarRecurrenceRules.IsSupported(
                recurrenceRule))
        {
            throw new ArgumentException(
                "The recurrence rule is not supported.",
                nameof(recurrenceRule));
        }

        var fields =
            new Dictionary<
                string,
                string>(
                    StringComparer.Ordinal);

        foreach (
            var part in recurrenceRule
                .Trim()
                .Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries))
        {
            var separator =
                part.IndexOf(
                    '=',
                    StringComparison.Ordinal);

            if (
                separator <= 0 ||
                separator ==
                    part.Length - 1)
            {
                throw new ArgumentException(
                    "The recurrence rule contains an invalid field.",
                    nameof(recurrenceRule));
            }

            var key =
                part.Substring(
                    0,
                    separator);

            var value =
                part.Substring(
                    separator + 1);

            if (
                key is not
                    ("FREQ" or
                     "INTERVAL" or
                     "BYDAY" or
                     "BYMONTHDAY"))
            {
                throw new ArgumentException(
                    $"The recurrence field '{key}' is not supported.",
                    nameof(recurrenceRule));
            }

            if (!fields.TryAdd(
                    key,
                    value))
            {
                throw new ArgumentException(
                    $"The recurrence field '{key}' is duplicated.",
                    nameof(recurrenceRule));
            }
        }

        if (
            !fields.TryGetValue(
                "FREQ",
                out var frequency))
        {
            throw new ArgumentException(
                "The recurrence rule requires FREQ.",
                nameof(recurrenceRule));
        }

        var interval =
            1;

        if (
            fields.TryGetValue(
                "INTERVAL",
                out var intervalValue))
        {
            if (
                !int.TryParse(
                    intervalValue,
                    out interval) ||
                interval < 1 ||
                interval > 5200)
            {
                throw new ArgumentException(
                    "INTERVAL must be between 1 and 5200.",
                    nameof(recurrenceRule));
            }
        }

        var byDays =
            Array.Empty<DayOfWeek>();

        if (
            fields.TryGetValue(
                "BYDAY",
                out var byDayValue))
        {
            if (
                !string.Equals(
                    frequency,
                    "WEEKLY",
                    StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "BYDAY is supported only for WEEKLY recurrence.",
                    nameof(recurrenceRule));
            }

            var parsedDays =
                new List<DayOfWeek>();

            foreach (
                var code in byDayValue.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries))
            {
                if (
                    !DayCodes.TryGetValue(
                        code,
                        out var day))
                {
                    throw new ArgumentException(
                        $"Unsupported BYDAY value '{code}'.",
                        nameof(recurrenceRule));
                }

                if (!parsedDays.Contains(day))
                {
                    parsedDays.Add(day);
                }
            }

            if (parsedDays.Count == 0)
            {
                throw new ArgumentException(
                    "BYDAY must contain at least one weekday.",
                    nameof(recurrenceRule));
            }

            byDays =
                parsedDays
                    .OrderBy(
                        DayOrder)
                    .ToArray();
        }

        int? byMonthDay =
            null;

        if (
            fields.TryGetValue(
                "BYMONTHDAY",
                out var byMonthDayValue))
        {
            if (
                frequency is not
                    ("MONTHLY" or "YEARLY"))
            {
                throw new ArgumentException(
                    "BYMONTHDAY is supported only for MONTHLY or YEARLY recurrence.",
                    nameof(recurrenceRule));
            }

            if (
                !int.TryParse(
                    byMonthDayValue,
                    out var parsedMonthDay) ||
                parsedMonthDay < 1 ||
                parsedMonthDay > 31)
            {
                throw new ArgumentException(
                    "BYMONTHDAY must be between 1 and 31.",
                    nameof(recurrenceRule));
            }

            byMonthDay =
                parsedMonthDay;
        }

        return new(
            frequency,
            interval,
            byDays,
            byMonthDay);
    }

    public static DateTime GetFirstOccurrenceAtOrAfter(
        DateTime recurrenceAnchorUtc,
        string timeZoneId,
        string recurrenceRule,
        DateTime notBeforeUtc)
    {
        EnsureUtc(
            recurrenceAnchorUtc,
            nameof(recurrenceAnchorUtc));

        EnsureUtc(
            notBeforeUtc,
            nameof(notBeforeUtc));

        return FindOccurrence(
            recurrenceAnchorUtc,
            timeZoneId,
            recurrenceRule,
            notBeforeUtc,
            inclusive:
                true);
    }

    public static DateTime GetNextOccurrence(
        DateTime recurrenceAnchorUtc,
        string timeZoneId,
        string recurrenceRule,
        DateTime afterUtc)
    {
        EnsureUtc(
            recurrenceAnchorUtc,
            nameof(recurrenceAnchorUtc));

        EnsureUtc(
            afterUtc,
            nameof(afterUtc));

        return FindOccurrence(
            recurrenceAnchorUtc,
            timeZoneId,
            recurrenceRule,
            afterUtc,
            inclusive:
                false);
    }

    public static DateTime GetDueAtUtc(
        DateTime scheduledForUtc,
        string timeZoneId,
        int dueAfterDays)
    {
        EnsureUtc(
            scheduledForUtc,
            nameof(scheduledForUtc));

        if (
            dueAfterDays < 0 ||
            dueAfterDays > 3650)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dueAfterDays));
        }

        if (dueAfterDays == 0)
        {
            return scheduledForUtc;
        }

        var timeZone =
            CalendarSchedulingRules.ResolveTimeZone(
                timeZoneId);

        var local =
            DateTime.SpecifyKind(
                TimeZoneInfo.ConvertTimeFromUtc(
                    scheduledForUtc,
                    timeZone),
                DateTimeKind.Unspecified);

        return ResolveLocalToUtc(
            local.AddDays(
                dueAfterDays),
            timeZone);
    }

    private static DateTime FindOccurrence(
        DateTime recurrenceAnchorUtc,
        string timeZoneId,
        string recurrenceRule,
        DateTime thresholdUtc,
        bool inclusive)
    {
        var definition =
            Parse(
                recurrenceRule);

        var timeZone =
            CalendarSchedulingRules.ResolveTimeZone(
                timeZoneId);

        var anchorLocal =
            DateTime.SpecifyKind(
                TimeZoneInfo.ConvertTimeFromUtc(
                    recurrenceAnchorUtc,
                    timeZone),
                DateTimeKind.Unspecified);

        var thresholdLocal =
            DateTime.SpecifyKind(
                TimeZoneInfo.ConvertTimeFromUtc(
                    thresholdUtc,
                    timeZone),
                DateTimeKind.Unspecified);

        return definition.Frequency switch
        {
            "DAILY" =>
                FindDaily(
                    anchorLocal,
                    thresholdLocal,
                    thresholdUtc,
                    inclusive,
                    definition,
                    timeZone),

            "WEEKLY" =>
                FindWeekly(
                    anchorLocal,
                    thresholdLocal,
                    thresholdUtc,
                    inclusive,
                    definition,
                    timeZone),

            "MONTHLY" =>
                FindMonthly(
                    anchorLocal,
                    thresholdLocal,
                    thresholdUtc,
                    inclusive,
                    definition,
                    timeZone),

            "YEARLY" =>
                FindYearly(
                    anchorLocal,
                    thresholdLocal,
                    thresholdUtc,
                    inclusive,
                    definition,
                    timeZone),

            _ =>
                throw new InvalidOperationException(
                    $"Unsupported recurrence frequency '{definition.Frequency}'.")
        };
    }

    private static DateTime FindDaily(
        DateTime anchorLocal,
        DateTime thresholdLocal,
        DateTime thresholdUtc,
        bool inclusive,
        CalendarRecurrenceDefinition definition,
        TimeZoneInfo timeZone)
    {
        var elapsedDays =
            Math.Max(
                0,
                (int)Math.Floor(
                    (
                        thresholdLocal.Date -
                        anchorLocal.Date
                    ).TotalDays));

        var cycle =
            Math.Max(
                0,
                (
                    elapsedDays /
                    definition.Interval
                ) - 1);

        for (
            var attempt = 0;
            attempt < 20000;
            attempt++,
            cycle++)
        {
            var candidateLocal =
                anchorLocal.AddDays(
                    checked(
                        cycle *
                        definition.Interval));

            if (
                candidateLocal <
                anchorLocal)
            {
                continue;
            }

            var candidateUtc =
                ResolveLocalToUtc(
                    candidateLocal,
                    timeZone);

            if (
                IsAtOrAfter(
                    candidateUtc,
                    thresholdUtc,
                    inclusive))
            {
                return candidateUtc;
            }
        }

        throw Exhausted();
    }

    private static DateTime FindWeekly(
        DateTime anchorLocal,
        DateTime thresholdLocal,
        DateTime thresholdUtc,
        bool inclusive,
        CalendarRecurrenceDefinition definition,
        TimeZoneInfo timeZone)
    {
        var anchorWeekStart =
            anchorLocal.Date.AddDays(
                -DayOrder(
                    anchorLocal.DayOfWeek));

        var elapsedWeeks =
            Math.Max(
                0,
                (int)Math.Floor(
                    (
                        thresholdLocal.Date -
                        anchorWeekStart
                    ).TotalDays /
                    7d));

        var cycle =
            Math.Max(
                0,
                (
                    elapsedWeeks /
                    definition.Interval
                ) - 1);

        var selectedDays =
            definition.ByDays.Count > 0
                ? definition.ByDays
                : new[]
                {
                    anchorLocal.DayOfWeek
                };

        for (
            var attempt = 0;
            attempt < 20000;
            attempt++,
            cycle++)
        {
            var weekStart =
                anchorWeekStart.AddDays(
                    checked(
                        cycle *
                        definition.Interval *
                        7));

            foreach (var day in selectedDays)
            {
                var candidateLocal =
                    DateTime.SpecifyKind(
                        weekStart
                            .AddDays(
                                DayOrder(day))
                            .Add(
                                anchorLocal.TimeOfDay),
                        DateTimeKind.Unspecified);

                if (
                    candidateLocal <
                    anchorLocal)
                {
                    continue;
                }

                var candidateUtc =
                    ResolveLocalToUtc(
                        candidateLocal,
                        timeZone);

                if (
                    IsAtOrAfter(
                        candidateUtc,
                        thresholdUtc,
                        inclusive))
                {
                    return candidateUtc;
                }
            }
        }

        throw Exhausted();
    }

    private static DateTime FindMonthly(
        DateTime anchorLocal,
        DateTime thresholdLocal,
        DateTime thresholdUtc,
        bool inclusive,
        CalendarRecurrenceDefinition definition,
        TimeZoneInfo timeZone)
    {
        var elapsedMonths =
            Math.Max(
                0,
                (
                    thresholdLocal.Year -
                    anchorLocal.Year
                ) * 12 +
                thresholdLocal.Month -
                anchorLocal.Month);

        var cycle =
            Math.Max(
                0,
                (
                    elapsedMonths /
                    definition.Interval
                ) - 1);

        var monthBase =
            new DateTime(
                anchorLocal.Year,
                anchorLocal.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Unspecified);

        var requestedDay =
            definition.ByMonthDay ??
            anchorLocal.Day;

        for (
            var attempt = 0;
            attempt < 20000;
            attempt++,
            cycle++)
        {
            var month =
                monthBase.AddMonths(
                    checked(
                        cycle *
                        definition.Interval));

            if (
                requestedDay >
                DateTime.DaysInMonth(
                    month.Year,
                    month.Month))
            {
                continue;
            }

            var candidateLocal =
                DateTime.SpecifyKind(
                    new DateTime(
                        month.Year,
                        month.Month,
                        requestedDay,
                        0,
                        0,
                        0,
                        DateTimeKind.Unspecified)
                        .Add(
                            anchorLocal.TimeOfDay),
                    DateTimeKind.Unspecified);

            if (
                candidateLocal <
                anchorLocal)
            {
                continue;
            }

            var candidateUtc =
                ResolveLocalToUtc(
                    candidateLocal,
                    timeZone);

            if (
                IsAtOrAfter(
                    candidateUtc,
                    thresholdUtc,
                    inclusive))
            {
                return candidateUtc;
            }
        }

        throw Exhausted();
    }

    private static DateTime FindYearly(
        DateTime anchorLocal,
        DateTime thresholdLocal,
        DateTime thresholdUtc,
        bool inclusive,
        CalendarRecurrenceDefinition definition,
        TimeZoneInfo timeZone)
    {
        var elapsedYears =
            Math.Max(
                0,
                thresholdLocal.Year -
                anchorLocal.Year);

        var cycle =
            Math.Max(
                0,
                (
                    elapsedYears /
                    definition.Interval
                ) - 1);

        var requestedDay =
            definition.ByMonthDay ??
            anchorLocal.Day;

        for (
            var attempt = 0;
            attempt < 20000;
            attempt++,
            cycle++)
        {
            var year =
                checked(
                    anchorLocal.Year +
                    cycle *
                    definition.Interval);

            if (
                year > 9999)
            {
                break;
            }

            if (
                requestedDay >
                DateTime.DaysInMonth(
                    year,
                    anchorLocal.Month))
            {
                continue;
            }

            var candidateLocal =
                DateTime.SpecifyKind(
                    new DateTime(
                        year,
                        anchorLocal.Month,
                        requestedDay,
                        0,
                        0,
                        0,
                        DateTimeKind.Unspecified)
                        .Add(
                            anchorLocal.TimeOfDay),
                    DateTimeKind.Unspecified);

            if (
                candidateLocal <
                anchorLocal)
            {
                continue;
            }

            var candidateUtc =
                ResolveLocalToUtc(
                    candidateLocal,
                    timeZone);

            if (
                IsAtOrAfter(
                    candidateUtc,
                    thresholdUtc,
                    inclusive))
            {
                return candidateUtc;
            }
        }

        throw Exhausted();
    }

    private static DateTime ResolveLocalToUtc(
        DateTime local,
        TimeZoneInfo timeZone)
    {
        local =
            DateTime.SpecifyKind(
                local,
                DateTimeKind.Unspecified);

        if (timeZone.IsInvalidTime(local))
        {
            var shifted =
                local;

            for (
                var minute = 0;
                minute < 180;
                minute++)
            {
                shifted =
                    shifted.AddMinutes(1);

                if (!timeZone.IsInvalidTime(
                        shifted))
                {
                    local =
                        shifted;

                    break;
                }
            }

            if (timeZone.IsInvalidTime(local))
            {
                throw new InvalidOperationException(
                    $"Unable to resolve invalid local recurrence time '{local:O}' in time zone '{timeZone.Id}'.");
            }
        }

        if (timeZone.IsAmbiguousTime(local))
        {
            var offset =
                timeZone
                    .GetAmbiguousTimeOffsets(
                        local)
                    .Max();

            return new DateTimeOffset(
                    local,
                    offset)
                .UtcDateTime;
        }

        return TimeZoneInfo.ConvertTimeToUtc(
            local,
            timeZone);
    }

    private static bool IsAtOrAfter(
        DateTime candidateUtc,
        DateTime thresholdUtc,
        bool inclusive) =>
        inclusive
            ? candidateUtc >= thresholdUtc
            : candidateUtc > thresholdUtc;

    private static int DayOrder(
        DayOfWeek value) =>
        value switch
        {
            DayOfWeek.Monday => 0,
            DayOfWeek.Tuesday => 1,
            DayOfWeek.Wednesday => 2,
            DayOfWeek.Thursday => 3,
            DayOfWeek.Friday => 4,
            DayOfWeek.Saturday => 5,
            DayOfWeek.Sunday => 6,
            _ => throw new ArgumentOutOfRangeException(
                nameof(value))
        };

    private static void EnsureUtc(
        DateTime value,
        string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Recurrence timestamps must use UTC.",
                parameterName);
        }
    }

    private static InvalidOperationException Exhausted() =>
        new(
            "The recurrence search exceeded its deterministic evaluation limit.");
}