using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationCalendarEntry(string Key, string Kind, Guid ScheduleId, Guid ScheduleVersionId,
    string Name, Guid? AssessmentId, DateTime AtUtc, string Status, string ConfigurationStatus,
    DateTime? ThroughUtc = null, string? RangeDisposition = null, Guid? JobId = null,
    string? RunState = null, string? DiagnosticCode = null, DateTime? NextAttemptAtUtc = null);
public sealed record ArtimationCalendarPage(string Kind, DateTime FromUtc, DateTime ToUtc,
    IReadOnlyList<ArtimationCalendarEntry> Items, bool HasMore, string? Continuation);

public sealed partial class ArtimationRunScheduleService
{
    private sealed record CalendarCursor(Guid Target, Guid User, Guid? Assessment, string Kind,
        DateTime From, DateTime To, Guid Position, DateTime? At);

    public async Task<ArtimationCalendarPage> CalendarAsync(TenantDbContext db, Guid target,
        ActiveSecurityContext current, DateTime fromUtc, DateTime toUtc, string kind = "Planned",
        int take = 25, string? continuation = null, CancellationToken token = default)
    {
        ArtimationRunScheduleAuthority.Require(current, target, current.AssessmentId, "Read");
        if (!current.HasPermission(ArtyPermissions.Calendar.View)) throw new UnauthorizedAccessException("Calendar access is required.");
        if (fromUtc.Kind != DateTimeKind.Utc || toUtc.Kind != DateTimeKind.Utc || toUtc <= fromUtc ||
            toUtc - fromUtc > TimeSpan.FromDays(90) || take is < 1 or > 100 ||
            kind is not ("Planned" or "Occurrences" or "Observations")) throw InvalidRequest();
        var cursor = ReadCalendarCursor(continuation, target, current, fromUtc, toUtc, kind);
        var versions = db.ArtimationRunScheduleVersions.AsNoTracking().Where(v => v.TargetOrganizationId == target);
        // Filter before selecting roots, records or continuation positions. Never expose hidden assessment counts.
        if (current.AssessmentId.HasValue) versions = versions.Where(v => v.AssessmentId == current.AssessmentId);
        if (!current.HasPermission(ArtyPermissions.Assessment.View)) versions = versions.Where(v => v.AssessmentId == null);
        var items = new List<ArtimationCalendarEntry>();
        CalendarCursor? next = null;
        if (kind == "Planned")
        {
            var roots = db.ArtimationRunSchedules.AsNoTracking().Where(r => r.TargetOrganizationId == target && r.Status == "Active" &&
                versions.Any(v => v.ScheduleId == r.Id && v.VersionNumber == r.CurrentVersionNumber && v.AnchorUtc < toUtc &&
                    (v.EndsAtUtc == null || v.EndsAtUtc > fromUtc)));
            if (cursor is not null) roots = roots.Where(r => r.Id.CompareTo(cursor.Position) > 0 ||
                (r.Id == cursor.Position && cursor.At != null));
            // Bound series inspection independently of recurrence expansion. An empty page may have a continuation.
            var selected = await roots.OrderBy(r => r.Id).Take(take + 1).ToArrayAsync(token);
            foreach (var root in selected.Take(take))
            {
                var version = await versions.SingleAsync(v => v.ScheduleId == root.Id && v.VersionNumber == root.CurrentVersionNumber, token);
                RequireVersion(version, root);
                var start = fromUtc > clock.GetUtcNow().UtcDateTime ? fromUtc : ArtimationRunScheduleRules.Microseconds(clock.GetUtcNow().UtcDateTime);
                if (root.CursorInitialized)
                {
                    if (root.CursorVersionNumber != version.VersionNumber) throw InvalidPersisted();
                    if (!root.NextOccurrenceUtc.HasValue) { next = Cursor(root.Id, null); continue; }
                    if (root.NextOccurrenceUtc > start) start = root.NextOccurrenceUtc.Value;
                }
                if (cursor?.Position == root.Id && cursor.At is { } last && last >= start)
                    start = last.AddTicks(10);
                var due = ArtimationRunOccurrenceRules.FirstAtOrAfter(OccurrenceRecurrence(version), start);
                while (due is { } at && at < toUtc)
                {
                    token.ThrowIfCancellationRequested();
                    if (items.Count == take) return Page(true, next);
                    items.Add(new($"planned:{version.Id:N}:{at.Ticks}", kind, root.Id, version.Id, version.Name,
                        version.AssessmentId, at, "Planned", root.Status));
                    next = Cursor(root.Id, at);
                    due = ArtimationRunOccurrenceRules.Next(OccurrenceRecurrence(version), at);
                }
                next = Cursor(root.Id, null);
            }
            return Page(selected.Length > take, next);
        }
        if (kind == "Occurrences")
        {
            var query = db.ArtimationRunScheduleOccurrences.AsNoTracking().Where(o => o.TargetOrganizationId == target &&
                o.ScheduledForUtc >= fromUtc && o.ScheduledForUtc < toUtc && versions.Any(v => v.Id == o.ScheduleVersionId && v.ScheduleId == o.ScheduleId));
            if (cursor is not null) query = query.Where(o => o.ScheduledForUtc > cursor.At ||
                (o.ScheduledForUtc == cursor.At && o.Id.CompareTo(cursor.Position) > 0));
            var selected = await query.OrderBy(o => o.ScheduledForUtc).ThenBy(o => o.Id).Take(take + 1).ToArrayAsync(token);
            foreach (var occurrence in selected.Take(take))
            {
                var root = await ReadRootAsync(db, target, occurrence.ScheduleId, token);
                var version = await versions.SingleAsync(v => v.Id == occurrence.ScheduleVersionId, token);
                RequireVersion(version, root);
                await ArtimationRunAdmissionService.ReadCommittedScheduledOccurrenceAsync(db, target, root.Id, version.Id,
                    version.Fingerprint, occurrence.EvaluationFromUtc, token);
                Guid? jobId = null; string? runState = null;
                if (current.HasPermission(ArtyPermissions.Artimation.Runs.View) && occurrence.JobId.HasValue)
                {
                    var job = await db.ArtimationJobs.AsNoTracking().SingleAsync(j => j.Id == occurrence.JobId && j.TargetOrganizationId == target, token);
                    jobId = job.Id; runState = job.State;
                }
                items.Add(new($"occurrence:{occurrence.Id:N}", kind, root.Id, version.Id, version.Name, version.AssessmentId,
                    occurrence.ScheduledForUtc, occurrence.Outcome, root.Status, occurrence.SkippedThroughUtc,
                    occurrence.RangeDisposition, jobId, runState));
                next = Cursor(occurrence.Id, occurrence.ScheduledForUtc);
            }
            return Page(selected.Length > take, next);
        }
        var observations = db.Set<ArtimationRunScheduleEvaluationEvent>().AsNoTracking().Where(e => e.TargetOrganizationId == target &&
            e.ObservedAtUtc >= fromUtc && e.ObservedAtUtc < toUtc && e.Outcome != "Claimed" &&
            versions.Any(v => v.Id == e.ScheduleVersionId && v.ScheduleId == e.ScheduleId));
        if (cursor is not null) observations = observations.Where(e => e.ObservedAtUtc > cursor.At ||
            (e.ObservedAtUtc == cursor.At && e.Id.CompareTo(cursor.Position) > 0));
        var observed = await observations.OrderBy(e => e.ObservedAtUtc).ThenBy(e => e.Id).Take(take + 1).ToArrayAsync(token);
        foreach (var value in observed.Take(take))
        {
            var root = await ReadRootAsync(db, target, value.ScheduleId, token);
            var version = await versions.SingleAsync(v => v.Id == value.ScheduleVersionId, token);
            RequireVersion(version, root);
            if (value.ScheduleFingerprint != version.Fingerprint || value.Origin != "SystemScheduler" ||
                value.Fingerprint != ArtimationRunScheduleWorkerRules.Seal(value) ||
                !ArtimationRunScheduleWorkerRules.Outcomes.Contains(value.Outcome) || !ArtimationRunScheduleWorkerRules.Codes.Contains(value.Code))
                throw InvalidPersisted();
            items.Add(new($"observation:{value.Id:N}", kind, root.Id, version.Id, version.Name, version.AssessmentId,
                value.ObservedAtUtc, value.Outcome, root.Status, DiagnosticCode:
                current.HasPermission(ArtyPermissions.Artimation.Runs.ViewDiagnostics) ? value.Code : null,
                NextAttemptAtUtc: value.NextAttemptAtUtc));
            next = Cursor(value.Id, value.ObservedAtUtc);
        }
        return Page(observed.Length > take, next);

        CalendarCursor Cursor(Guid position, DateTime? at) => new(target, current.UserId, current.AssessmentId, kind, fromUtc, toUtc, position, at);
        ArtimationCalendarPage Page(bool more, CalendarCursor? position) => new(kind, fromUtc, toUtc, items, more,
            more && position is not null ? Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(position, JsonOptions)) : null);
    }

    private static CalendarCursor? ReadCalendarCursor(string? value, Guid target, ActiveSecurityContext current,
        DateTime from, DateTime to, string kind)
    {
        if (value is null) return null;
        try
        {
            if (value.Length is 0 or > 2048) throw InvalidRequest();
            var cursor = JsonSerializer.Deserialize<CalendarCursor>(Convert.FromBase64String(value), JsonOptions);
            if (cursor is null || cursor.Target != target || cursor.User != current.UserId || cursor.Assessment != current.AssessmentId ||
                cursor.Kind != kind || cursor.From != from || cursor.To != to || cursor.Position == Guid.Empty ||
                (kind != "Planned" && !cursor.At.HasValue) || cursor.At is { Kind: not DateTimeKind.Utc } ||
                cursor.At is { } at && (at.Ticks % 10 != 0 || at < from || at >= to)) throw InvalidRequest();
            return cursor;
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentException) { throw InvalidRequest(); }
    }
}
