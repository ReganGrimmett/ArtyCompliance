namespace Arty.Application.Artimation.Scheduling;

public sealed record ArtimationRunOccurrenceDecision(DateTime EvaluationFromUtc, DateTime ScheduledForUtc,
    DateTime? SkippedThroughUtc, string RangeDisposition, DateTime? NextOccurrenceUtc, bool SkipMisfire);

/// <summary>Bounded metadata-only recurrence decisions. Uses the existing Calendar engine and never counts a skipped range.</summary>
public static class ArtimationRunOccurrenceRules
{
    public static DateTime? FirstAtOrAfter(ArtimationRunRecurrence recurrence, DateTime thresholdUtc)
    {
        recurrence = ArtimationRunScheduleRules.Normalize(recurrence);
        if (thresholdUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Occurrence thresholds must be UTC.");
        try { var values = ArtimationRunScheduleRules.Preview(recurrence, thresholdUtc, 1); return values.Count == 0 ? null : values[0]; }
        catch (ArgumentOutOfRangeException) { return null; }
        catch (OverflowException) { return null; }
    }

    public static DateTime? Next(ArtimationRunRecurrence recurrence, DateTime occurrenceUtc) =>
        occurrenceUtc.Ticks > DateTime.MaxValue.Ticks - 10 ? null : FirstAtOrAfter(recurrence, occurrenceUtc.AddTicks(10));

    public static DateTime? LatestAtOrBefore(ArtimationRunRecurrence recurrence, DateTime firstUtc, DateTime thresholdUtc)
    {
        recurrence = ArtimationRunScheduleRules.Normalize(recurrence);
        if (firstUtc.Kind != DateTimeKind.Utc || thresholdUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Occurrence bounds must be UTC.");
        if (firstUtc > thresholdUtc) return null;
        var initial = FirstAtOrAfter(recurrence, firstUtc);
        if (!initial.HasValue || initial > thresholdUtc) return null;
        var result = initial.Value;
        long lower = firstUtc.Ticks / 10, upper = thresholdUtc.Ticks / 10;
        // DateTime's whole range has fewer than59 microsecond bits. Monotone first-at-or-after queries
        // find the last due instant with at most64 engine calls, including multi-year downtime.
        for (var iteration = 0; lower <= upper && iteration < 64; iteration++)
        {
            var middle = lower + (upper - lower) / 2;
            var candidate = FirstAtOrAfter(recurrence, new DateTime(middle * 10, DateTimeKind.Utc));
            if (candidate.HasValue && candidate <= thresholdUtc)
            {
                if (candidate > result) result = candidate.Value;
                lower = middle + 1;
            }
            else upper = middle - 1;
        }
        if (lower <= upper) throw new InvalidOperationException("The bounded recurrence search did not converge.");
        return result;
    }

    public static ArtimationRunOccurrenceDecision Decide(ArtimationRunRecurrence recurrence, DateTime cursorUtc, DateTime nowUtc)
    {
        recurrence = ArtimationRunScheduleRules.Normalize(recurrence);
        if (cursorUtc.Kind != DateTimeKind.Utc || nowUtc.Kind != DateTimeKind.Utc || cursorUtc.Ticks % 10 != 0 ||
            FirstAtOrAfter(recurrence, cursorUtc) != cursorUtc || cursorUtc > nowUtc)
            throw new ArgumentException("The exact canonical cursor must be due under its immutable recurrence.");
        nowUtc = ArtimationRunScheduleRules.Microseconds(nowUtc);
        var graceBoundary = nowUtc.AddSeconds(-recurrence.MisfireGraceSeconds);
        if (recurrence.MisfirePolicy == "SkipMissed" && cursorUtc < graceBoundary)
        {
            var through = LatestAtOrBefore(recurrence, cursorUtc, graceBoundary.AddTicks(-10))!.Value;
            return new(cursorUtc, cursorUtc, through, "Missed", Next(recurrence, through), true);
        }
        var chosen = recurrence.MisfirePolicy == "CoalesceLatest"
            ? LatestAtOrBefore(recurrence, cursorUtc, nowUtc)!.Value : cursorUtc;
        var coalescedThrough = chosen > cursorUtc ? LatestAtOrBefore(recurrence, cursorUtc, chosen.AddTicks(-10)) : null;
        return new(cursorUtc, chosen, coalescedThrough, coalescedThrough.HasValue ? "Coalesced" : "None", Next(recurrence, chosen), false);
    }
}