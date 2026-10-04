using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_schedule_calendar_keyset_preview_and_committed_history_are_target_scoped_and_read_only() => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct);
        var current = OccurrenceCurrent(subject) with { Permissions = new HashSet<string>(OccurrenceCurrent(subject).Permissions.Concat(
            new[] { ArtyPermissions.Calendar.View, ArtyPermissions.Artimation.Runs.View })) };
        var service = OccurrenceManagement(f, clock); var from = clock.Now; var to = from.AddDays(3);
        await using var db = f.OpenTenant();
        var first = await service.CalendarAsync(db, f.Target, current, from, to, take: 1, token: ct);
        var second = await service.CalendarAsync(db, f.Target, current, from, to, take: 1, continuation: first.Continuation, token: ct);
        Assert.Equal(from, Assert.Single(first.Items).AtUtc); Assert.Equal(from.AddDays(1), Assert.Single(second.Items).AtUtc);
        Assert.NotEqual(first.Items[0].Key, second.Items[0].Key); Assert.False(db.ChangeTracker.HasChanges());
        var run = await OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct);
        await using var read = f.OpenTenant();
        var history = await service.CalendarAsync(read, f.Target, current, from.AddDays(-1), to, "Occurrences", 1, token: ct);
        Assert.Equal(run.Admission!.Job.Id, Assert.Single(history.Items).JobId); Assert.Equal("Queued", history.Items[0].RunState);
        var baseline = await OccurrenceDurableHistoryAsync(f, ct);
        await service.CalendarAsync(read, f.Target, current, from, to, "Occurrences", 1, token: ct);
        Assert.Equal(baseline, await OccurrenceDurableHistoryAsync(f, ct)); Assert.Empty(read.ChangeTracker.Entries());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CalendarAsync(read, f.ForeignTarget, current, from, to, token: ct));
        await AssertOccurrenceRowsAsync(read, 1, 1, ct);
    });
    [Fact]
    public Task PostgreSql_schedule_calendar_paged_blocked_observations_preserve_due_and_current_diagnostic_permission() => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        await CreateOccurrenceScheduleAsync(f, subject, clock, ct); var candidate = await ClaimWorkerAsync(f, clock, ct);
        var dispatch = new ArtimationRunScheduleDispatchService(clock, WorkerOptions());
        await using var db = f.OpenTenant();
        await dispatch.RecordObservationAsync(db, candidate, "BlockedAuthorizer", "AuthorizerDenied", null, ct);
        var current = OccurrenceCurrent(subject) with { Permissions = new HashSet<string>(OccurrenceCurrent(subject).Permissions.Append(ArtyPermissions.Calendar.View)
            .Where(p => p != ArtyPermissions.Artimation.Runs.ViewDiagnostics)) };
        var service = OccurrenceManagement(f, clock); var page = await service.CalendarAsync(db, f.Target, current, clock.Now.AddDays(-1), clock.Now.AddDays(1), "Observations", 1, token: ct);
        var item = Assert.Single(page.Items); Assert.Equal("BlockedAuthorizer", item.Status); Assert.Null(item.DiagnosticCode);
        Assert.Null(item.JobId); Assert.False(page.HasMore); Assert.Empty(db.ChangeTracker.Entries()); await AssertOccurrenceRowsAsync(db, 0, 0, ct);
        current = current with { Permissions = new HashSet<string>(current.Permissions.Append(ArtyPermissions.Artimation.Runs.ViewDiagnostics)) };
        Assert.Equal("AuthorizerDenied", Assert.Single((await service.CalendarAsync(db, f.Target, current, clock.Now.AddDays(-1), clock.Now.AddDays(1), "Observations", token: ct)).Items).DiagnosticCode);
    });
    private sealed class CalendarContext(ActiveSecurityContext current) : ICurrentSecurityContext
    { public Task<ActiveSecurityContext?> GetCurrentAsync(CancellationToken token = default) => Task.FromResult<ActiveSecurityContext?>(current); }
    [Fact]
    public Task PostgreSql_schedule_calendar_operating_workspace_pages_persisted_metadata_with_half_open_utc_range() => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        await using var db = f.OpenTenant();
        db.AddRange(new Arty.Api.Data.Tenant.OperatingCalendar.ComplianceCalendarItem { Title = "Persisted first", DueAtUtc = clock.Now, Description = "Synthetic private narrative" },
            new Arty.Api.Data.Tenant.OperatingCalendar.ComplianceCalendarItem { Title = "Persisted second", StartAtUtc = clock.Now.AddHours(1) },
            new Arty.Api.Data.Tenant.OperatingCalendar.ComplianceCalendarItem { Title = "Exclusive end", DueAtUtc = clock.Now.AddDays(1) });
        await db.SaveChangesAsync(ct); db.ChangeTracker.Clear();
        var current = subject.Current with { Permissions = new HashSet<string>(subject.Current.Permissions.Append(ArtyPermissions.Calendar.View)) };
        var service = new Arty.Api.Data.Tenant.OperatingCalendar.CalendarTenantService(new CalendarContext(current));
        var first = await service.ListWorkspaceAsync(db, f.Target, clock.Now, clock.Now.AddDays(1), take: 1, token: ct);
        var second = await service.ListWorkspaceAsync(db, f.Target, clock.Now, clock.Now.AddDays(1), skip: 1, take: 1, token: ct);
        Assert.Equal(2, first.Total); Assert.Equal("Persisted first", Assert.Single(first.Items).Title);
        Assert.Equal("Persisted second", Assert.Single(second.Items).Title); Assert.Equal(clock.Now, first.Items[0].AtUtc);
        Assert.DoesNotContain("Synthetic private narrative", System.Text.Json.JsonSerializer.Serialize(first)); Assert.Empty(db.ChangeTracker.Entries());
        await AssertOccurrenceRowsAsync(db, 0, 0, ct);
    });
}
