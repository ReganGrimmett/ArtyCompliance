using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_scheduled_parent_retired_history_allows_fresh_direct_user_rerun_only_with_exact_original_occurrence(bool missingOccurrence) =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct); var service = OccurrenceService(f, clock);
        await using var db = f.OpenTenant(); var parent = await service.AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct);
        db.ChangeTracker.Clear(); var root = await db.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct);
        var retired = await OccurrenceManagement(f, clock).RetireAsync(db, f.Target,
            new(schedule.Id, root.ConcurrencyToken), OccurrenceCurrent(subject), ct);
        Assert.Equal("Retired", retired.Status); db.ChangeTracker.Clear();
        var originalActor = ArtimationRunAdmissionAuthority.Require(OccurrenceCurrent(subject), f.Target, null);
        var canceled = await new ArtimationJobTenantService(f.Authority).CancelAsync(db, f.Target,
            new(parent.Admission!.Job.Id, parent.Admission.Job.ConcurrencyToken, originalActor), ct);
        Assert.NotNull(canceled.CompletedAtUtc); db.ChangeTracker.Clear();
        var cancellation = Assert.Single(await db.ArtimationJobTransitions.AsNoTracking().Where(value => value.JobId == canceled.Id && value.ToState == "Cancelled").ToArrayAsync(ct));
        Assert.Equal(f.UserId, cancellation.UserId); Assert.Null(cancellation.AttemptId);
        Assert.Equal("job.cancelled.before_dispatch", cancellation.ReasonCode);
        await using (var central = f.OpenActorControl())
        {
            central.OrganizationMemberships.Add(new OrganizationMembership { UserId = f.UserId.ToString("D"),
                OrganizationId = f.Target, RoleId = subject.RoleId });
            foreach (var name in new[] { P.Runs.View, P.Runs.Rerun })
            {
                var permission = new Permission { Name = name, Module = "Artimation", Description = "Fresh direct continuation authority" };
                central.AddRange(permission, new RolePermission { RoleId = subject.RoleId, PermissionId = permission.Id });
            }
            (await central.ThirdPartyAccessGrants.SingleAsync(ct)).IsActive = false;
            await central.SaveChangesAsync(ct);
        }
        ActiveSecurityContext current;
        await using (var central = f.OpenActorControl()) current = await ArtimationPersistedActorAuthorityReader.ReadAtAsync(central,
            new(f.UserId, f.Target, f.Target, null, "DirectMember", null, null), clock.Now, ct)
            ?? throw new InvalidOperationException("The actual current target membership must authorize the fresh direct user.");
        Assert.True(current.HasPermission(P.Runs.Rerun)); Assert.Null(current.AccessGrantId); Assert.Equal(f.Target, current.ActorOrganizationId);
        if (missingOccurrence)
        {
            await using var writer = await f.OpenConnectionAsync(true, ct); await using var erase = writer.CreateCommand();
            // Unsupported trusted-store corruption: the receipt remains intact, but its required atomic occurrence is absent.
            erase.CommandText = "DELETE FROM artimation_run_schedule_occurrences WHERE \"Id\" = @id";
            erase.Parameters.AddWithValue("id", parent.OccurrenceId); Assert.Equal(1, await erase.ExecuteNonQueryAsync(ct));
            var denied = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => service.AdmitRerunAsync(db, f.Target,
                new(canceled.Id, canceled.ConcurrencyToken, "scheduled-history-child"), current, ct));
            Assert.Equal(409, denied.StatusCode); await AssertOccurrenceRowsAsync(db, 0, 1, ct, additionalTransitions: 1);
        }
        else
        {
            var child = await service.AdmitRerunAsync(db, f.Target, new(canceled.Id, canceled.ConcurrencyToken, "scheduled-history-child"), current, ct);
            Assert.NotEqual(canceled.Id, child.Job.Id); Assert.NotEqual(parent.Admission.Job.ExecutionId, child.Job.ExecutionId);
            Assert.NotEqual(parent.Admission.Job.ExecutionBindingId, child.Job.ExecutionBindingId);
            var receipt = await db.ArtimationRunAdmissions.AsNoTracking().SingleAsync(value => value.Id == child.AdmissionId, ct);
            Assert.Equal("Rerun", receipt.OperationKind); Assert.Equal(canceled.Id, receipt.ParentJobId);
            Assert.Equal(f.Target, receipt.ActorOrganizationId); Assert.Null(receipt.AccessGrantId);
            Assert.Null(receipt.ScheduleId); Assert.Null(receipt.ScheduleVersionId); Assert.Null(receipt.ScheduleFingerprint); Assert.Null(receipt.ScheduledForUtc);
            Assert.Equal(parent.OccurrenceId, (await db.ArtimationRunScheduleOccurrences.AsNoTracking().SingleAsync(ct)).Id);
            var retained = await db.ArtimationRunAdmissions.AsNoTracking().SingleAsync(value => value.Id == parent.Admission.AdmissionId, ct);
            Assert.Equal("Scheduled", retained.OperationKind); Assert.Equal(f.ActorOrganizationId, retained.ActorOrganizationId); Assert.Equal(f.AccessGrantId, retained.AccessGrantId);
            await AssertOccurrenceRowsAsync(db, 1, 2, ct, additionalTransitions: 1);
        }
        Assert.Equal(retired.ConcurrencyToken, (await db.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct)).ConcurrencyToken);
        Assert.Null(db.Database.CurrentTransaction);
    });
}