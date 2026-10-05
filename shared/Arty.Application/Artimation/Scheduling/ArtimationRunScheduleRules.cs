using Arty.Application.OperatingCalendar;

namespace Arty.Application.Artimation.Scheduling;

public sealed record ArtimationRunRecurrence(
    DateTime AnchorUtc, string TimeZoneId, string? RecurrenceRule, DateTime? EndsAtUtc = null,
    string MisfirePolicy = "CoalesceLatest", int MaximumCatchUpOccurrences = 1,
    string OverlapPolicy = "SkipWhileActive", int MaximumConcurrentRuns = 1, int MisfireGraceSeconds = 300);

/// <summary>Uses the existing calendar engine and its DST rules. This class neither grants timer authority nor admits jobs.</summary>
public static class ArtimationRunScheduleRules
{
    public const int MaximumPreviewOccurrences = 100;
    public static IReadOnlySet<string> MisfirePolicies { get; } = new HashSet<string>(
        ["SkipMissed", "CoalesceLatest", "CatchUpBounded"], StringComparer.Ordinal);
    public static IReadOnlySet<string> OverlapPolicies { get; } = new HashSet<string>(
        ["SkipWhileActive", "AllowBounded"], StringComparer.Ordinal);
    public static ArtimationRunRecurrence Normalize(ArtimationRunRecurrence recurrence)
    {
        ArgumentNullException.ThrowIfNull(recurrence);
        if (recurrence.AnchorUtc.Kind != DateTimeKind.Utc || recurrence.EndsAtUtc is { Kind: not DateTimeKind.Utc } ||
            recurrence.AnchorUtc.Year is < 1900 or > 9998)
            throw new ArgumentException("Schedule anchors and ends must be bounded UTC instants.");
        // PostgreSQL persists microseconds. Seal and preview the same normalized instant on every restart.
        var anchor = Microseconds(recurrence.AnchorUtc);
        var end = recurrence.EndsAtUtc.HasValue ? Microseconds(recurrence.EndsAtUtc.Value) : (DateTime?)null;
        if (end.HasValue && end <= anchor) throw new ArgumentException("Schedule end must be after its anchor.");
        if (!MisfirePolicies.Contains(recurrence.MisfirePolicy) ||
            recurrence.MaximumCatchUpOccurrences is < 1 or > 100 || recurrence.MisfireGraceSeconds is < 0 or > 86400 ||
            (recurrence.MisfirePolicy != "CatchUpBounded" && recurrence.MaximumCatchUpOccurrences != 1) ||
            !OverlapPolicies.Contains(recurrence.OverlapPolicy) ||
            recurrence.MaximumConcurrentRuns is < 1 or > 8 ||
            (recurrence.OverlapPolicy == "SkipWhileActive" && recurrence.MaximumConcurrentRuns != 1))
            throw new ArgumentException("The bounded schedule misfire and overlap policies are invalid.");
        if (recurrence.TimeZoneId is null || recurrence.TimeZoneId.Length > 128 ||
            recurrence.RecurrenceRule is { Length: > 256 }) throw new ArgumentException("Schedule time inputs are too long.");
        var zone = CalendarSchedulingRules.NormalizeTimeZoneId(recurrence.TimeZoneId);
        string? rule = null;
        if (!string.IsNullOrWhiteSpace(recurrence.RecurrenceRule))
        {
            var parsed = CalendarRecurrenceSchedule.Parse(recurrence.RecurrenceRule.Trim().ToUpperInvariant());
            rule = $"FREQ={parsed.Frequency};INTERVAL={parsed.Interval}";
            if (parsed.ByDays.Count > 0)
            {
                string Code(DayOfWeek day) => day switch
                {
                    DayOfWeek.Monday => "MO", DayOfWeek.Tuesday => "TU", DayOfWeek.Wednesday => "WE",
                    DayOfWeek.Thursday => "TH", DayOfWeek.Friday => "FR", DayOfWeek.Saturday => "SA", _ => "SU"
                };
                rule += ";BYDAY=" + string.Join(",", parsed.ByDays.OrderBy(day => ((int)day + 6) % 7).Select(Code));
            }
            if (parsed.ByMonthDay.HasValue) rule += $";BYMONTHDAY={parsed.ByMonthDay.Value}";
        }
        return recurrence with { AnchorUtc = anchor, EndsAtUtc = end, TimeZoneId = zone, RecurrenceRule = rule };
    }

    /// <summary>Threshold is inclusive; the optional end is exclusive. At most100 candidates are returned.</summary>
    public static IReadOnlyList<DateTime> Preview(ArtimationRunRecurrence recurrence, DateTime fromUtc, int take)
    {
        recurrence = Normalize(recurrence);
        if (fromUtc.Kind != DateTimeKind.Utc || take is < 1 or > MaximumPreviewOccurrences)
            throw new ArgumentException("Preview requires a UTC threshold and one to100 occurrences.");
        var result = new List<DateTime>(take);
        if (recurrence.EndsAtUtc.HasValue && fromUtc >= recurrence.EndsAtUtc.Value) return result;
        if (recurrence.RecurrenceRule is null)
        {
            if (recurrence.AnchorUtc >= fromUtc && (!recurrence.EndsAtUtc.HasValue || recurrence.AnchorUtc < recurrence.EndsAtUtc.Value))
                result.Add(recurrence.AnchorUtc);
            return result;
        }
        var candidate = CalendarRecurrenceSchedule.GetFirstOccurrenceAtOrAfter(recurrence.AnchorUtc,
            recurrence.TimeZoneId, recurrence.RecurrenceRule, fromUtc);
        for (var index = 0; index < take; index++)
        {
            if (recurrence.EndsAtUtc.HasValue && candidate >= recurrence.EndsAtUtc.Value) break;
            result.Add(candidate);
            if (index + 1 == take) break;
            candidate = CalendarRecurrenceSchedule.GetNextOccurrence(recurrence.AnchorUtc,
                recurrence.TimeZoneId, recurrence.RecurrenceRule, candidate);
        }
        return result;
    }
    public static DateTime Microseconds(DateTime value) => new(value.Ticks - value.Ticks % 10, value.Kind);
}