using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationCalendarProjectionTests
{
    private static ActiveSecurityContext Viewer(ActiveSecurityContext current) => current with
    { Permissions = new HashSet<string>(current.Permissions.Concat(new[] { ArtyPermissions.Calendar.View, ArtyPermissions.Artimation.Runs.View })) };

    [Fact]
    public async Task PlannedRecurrencePagesExactInstantsWithoutCreatingRunsOrCalendarRows()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var schedule = await f.CreateScheduleAsync(); var from = schedule.Version.Recurrence.AnchorUtc; var to = from.AddDays(3);
        var current = Viewer(f.Current);
        var first = await f.Service.CalendarAsync(f.Db, f.Target, current, from, to, take: 1);
        var second = await f.Service.CalendarAsync(f.Db, f.Target, current, from, to, take: 1, continuation: first.Continuation);
        var third = await f.Service.CalendarAsync(f.Db, f.Target, current, from, to, take: 1, continuation: second.Continuation);
        Assert.True(first.HasMore); Assert.True(second.HasMore); Assert.False(third.HasMore);
        Assert.Null(third.Continuation); Assert.Equal(from, Assert.Single(first.Items).AtUtc);
        Assert.Equal(from.AddDays(1), Assert.Single(second.Items).AtUtc); Assert.Equal(from.AddDays(2), Assert.Single(third.Items).AtUtc);
        Assert.All(first.Items, i => { Assert.Equal("Planned", i.Status); Assert.Null(i.JobId); Assert.Null(i.RunState); });
        Assert.Empty(f.Db.ArtimationJobs); Assert.Empty(f.Db.ArtimationRunScheduleOccurrences); Assert.False(f.Db.ChangeTracker.HasChanges());
        Assert.DoesNotContain("InitialVariables", JsonSerializer.Serialize(first));
    }
    [Fact]
    public async Task PausedConfigurationHasNoPlannedEntriesAndDoesNotEraseItsVersion()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var s = await f.CreateScheduleAsync();
        await f.Service.PauseAsync(f.Db, f.Target, new(s.Id, s.ConcurrencyToken), f.Current);
        var page = await f.Service.CalendarAsync(f.Db, f.Target, Viewer(f.Current), s.Version.Recurrence.AnchorUtc,
            s.Version.Recurrence.AnchorUtc.AddDays(2));
        Assert.Empty(page.Items); Assert.False(page.HasMore); Assert.Single(f.Db.ArtimationRunScheduleVersions);
    }
    [Theory]
    [InlineData("calendar.view")]
    [InlineData("artimation.automation.view")]
    public async Task EachReadPermissionIsRequiredBeforeProjection(string permission)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var current = Viewer(f.Current);
        current = current with { Permissions = new HashSet<string>(current.Permissions.Where(p => p != permission)) };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.CalendarAsync(f.Db, f.Target, current,
            f.Draft.Recurrence.AnchorUtc, f.Draft.Recurrence.AnchorUtc.AddDays(1)));
        Assert.Empty(f.Db.ArtimationJobs);
    }
    [Theory]
    [InlineData("Planned")]
    [InlineData("Occurrences")]
    [InlineData("Observations")]
    public async Task CrossTargetContextIsDeniedForEveryProjectionKind(string kind)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.CalendarAsync(f.Db, Guid.NewGuid(), Viewer(f.Current),
            f.Draft.Recurrence.AnchorUtc, f.Draft.Recurrence.AnchorUtc.AddDays(1), kind));
    }
    [Theory]
    [InlineData("range")]
    [InlineData("zone")]
    [InlineData("take")]
    [InlineData("kind")]
    [InlineData("cursor")]
    public async Task UnboundedOrInvalidInputsDoNotInspectOrMutateHistory(string invalid)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var from = f.Draft.Recurrence.AnchorUtc;
        var error = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.Service.CalendarAsync(f.Db, f.Target,
            Viewer(f.Current), invalid == "zone" ? DateTime.SpecifyKind(from, DateTimeKind.Unspecified) : from,
            from.AddDays(invalid == "range" ? 91 : 1), invalid == "kind" ? "All" : "Planned",
            invalid == "take" ? 101 : 25, invalid == "cursor" ? "invalid" : null));
        Assert.Equal(400, error.StatusCode); Assert.Empty(f.Db.ArtimationJobs);
    }
    [Theory]
    [InlineData("Target")]
    [InlineData("User")]
    [InlineData("range")]
    [InlineData("kind")]
    public async Task ContinuationIsBoundToItsCurrentViewerTargetAndQuery(string changed)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync(); var s = await f.CreateScheduleAsync();
        var from = s.Version.Recurrence.AnchorUtc; var to = from.AddDays(4); var current = Viewer(f.Current);
        var first = await f.Service.CalendarAsync(f.Db, f.Target, current, from, to, take: 1);
        if (changed is "Target" or "User")
        {
            var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(first.Continuation!));
            json = json.Replace((changed == "Target" ? f.Target : current.UserId).ToString(), Guid.NewGuid().ToString());
            first = first with { Continuation = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json)) };
        }
        var error = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.Service.CalendarAsync(f.Db, f.Target,
            current, from, changed == "range" ? to.AddDays(1) : to, changed == "kind" ? "Occurrences" : "Planned", 1, first.Continuation));
        Assert.Equal(400, error.StatusCode);
    }
    [Fact]
    public async Task AssessmentPermissionAndScopeFilterBeforeAnyContinuation()
    {
        await using var f = await ArtimationStoredActorAuthorityFixture.CreateAsync(selectedAssessment: true);
        var viewer = Viewer(f.Current) with { Permissions = new HashSet<string>(Viewer(f.Current).Permissions.Where(p => p != ArtyPermissions.Assessment.View)) };
        var page = await f.Management.Service.CalendarAsync(f.Management.Db, f.Source.Target, viewer,
            f.Management.Draft.Recurrence.AnchorUtc, f.Management.Draft.Recurrence.AnchorUtc.AddDays(3), take: 1);
        Assert.Empty(page.Items); Assert.False(page.HasMore); Assert.Null(page.Continuation);
        var other = Viewer(f.Current) with { AssessmentId = Guid.NewGuid() };
        page = await f.Management.Service.CalendarAsync(f.Management.Db, f.Source.Target, other,
            f.Management.Draft.Recurrence.AnchorUtc, f.Management.Draft.Recurrence.AnchorUtc.AddDays(3));
        Assert.Empty(page.Items);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CommittedHistoryAfterPauseAndCreatorRevocationRevealsRunOnlyWithPermission(bool runs)
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(delegated: true); var admitted = await f.AdmitAsync();
        await using (var manager = f.Source.Open())
        {
            var root = await manager.ArtimationRunSchedules.SingleAsync();
            await f.Creator.Management.Service.PauseAsync(manager, f.Source.Target, new(root.Id, root.ConcurrencyToken), f.Creator.Current);
        }
        await f.Creator.MutateAsync("grant-revoked"); var current = Viewer(f.Creator.Management.Current);
        if (!runs) current = current with { Permissions = new HashSet<string>(current.Permissions.Where(p => p != ArtyPermissions.Artimation.Runs.View)) };
        await using var db = f.Source.Open();
        var page = await f.Creator.Management.Service.CalendarAsync(db, f.Source.Target, current, f.Command.ScheduledForUtc.AddDays(-1),
            f.Command.ScheduledForUtc.AddDays(1), "Occurrences");
        var item = Assert.Single(page.Items); Assert.Equal("Queued", item.Status); Assert.Equal("Paused", item.ConfigurationStatus);
        Assert.Equal(runs ? admitted.Admission!.Job.Id : (Guid?)null, item.JobId); Assert.Equal(runs ? "Queued" : null, item.RunState);
        Assert.False(db.ChangeTracker.HasChanges()); Assert.Single(await db.ArtimationRunScheduleAudits.Where(a => a.EventType == "Paused").ToArrayAsync()); await f.AssertCountsAsync(1, 1, additionalScheduleAudits: 1);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BlockedObservationIsDistinctFromOccurrenceAndDiagnosticsArePermissionBound(bool diagnostics)
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync();
        var service = new ArtimationRunScheduleDispatchService(f.Clock, new());
        ArtimationRunScheduleWorkerCandidate candidate;
        await using (var db = f.Source.Open()) candidate = Assert.Single(await service.ClaimDueAsync(db, f.Source.Target, 1, default));
        await using (var db = f.Source.Open()) await service.RecordObservationAsync(db, candidate, "BlockedAuthorizer", "AuthorizerDenied", null, default);
        var viewer = Viewer(f.Creator.Current);
        if (diagnostics) viewer = viewer with { Permissions = new HashSet<string>(viewer.Permissions.Append(ArtyPermissions.Artimation.Runs.ViewDiagnostics)) };
        await using var read = f.Source.Open();
        var page = await f.Creator.Management.Service.CalendarAsync(read, f.Source.Target, viewer, f.Command.ScheduledForUtc.AddDays(-1),
            f.Command.ScheduledForUtc.AddDays(1), "Observations");
        var item = Assert.Single(page.Items); Assert.Equal("BlockedAuthorizer", item.Status); Assert.Null(item.JobId);
        Assert.Equal(diagnostics ? "AuthorizerDenied" : null, item.DiagnosticCode); Assert.NotNull(item.NextAttemptAtUtc);
        Assert.Empty((await f.Creator.Management.Service.CalendarAsync(read, f.Source.Target, viewer, f.Command.ScheduledForUtc.AddDays(-1),
            f.Command.ScheduledForUtc.AddDays(1), "Occurrences")).Items);
        Assert.False(read.ChangeTracker.HasChanges()); await f.AssertCountsAsync(0, 0);
    }
}
