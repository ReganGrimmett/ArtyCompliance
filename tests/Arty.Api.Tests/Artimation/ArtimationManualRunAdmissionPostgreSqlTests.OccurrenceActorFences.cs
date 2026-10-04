using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(true, "user")]
    [InlineData(false, "member")]
    [InlineData(true, "member-role")]
    [InlineData(false, "grant")]
    [InlineData(false, "grant-role")]
    [InlineData(false, "relationship")]
    [InlineData(true, "mapping")]
    [InlineData(false, "permission")]
    public Task PostgreSql_scheduled_actor_actual_user_affiliation_grant_role_and_permission_rows_are_fenced_through_commit(bool direct, string revoke) =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct); var command = OccurrenceCommand(schedule);
        var gate = new CommitGate(); await using var db = f.OpenTenant(gate); var service = OccurrenceService(f, clock);
        await using var writer = await f.OpenConnectionAsync(false, ct); await using var mutation = writer.CreateCommand(); mutation.CommandTimeout = 30;
        mutation.CommandText = revoke switch
        {
            "user" => "UPDATE \"AspNetUsers\" SET \"IsActive\" = FALSE WHERE \"Id\" = @id",
            "member" => "DELETE FROM organization_memberships WHERE \"Id\" = @id",
            "member-role" => "UPDATE organization_memberships SET \"RoleId\" = (SELECT \"Id\" FROM arty_roles WHERE \"Id\" <> @role ORDER BY \"Id\" LIMIT 1) WHERE \"Id\" = @id",
            "grant" => "UPDATE third_party_access_grants SET \"IsActive\" = FALSE WHERE \"Id\" = @id",
            "grant-role" => "UPDATE third_party_access_grants SET \"RoleId\" = (SELECT \"Id\" FROM arty_roles WHERE \"Id\" <> @role ORDER BY \"Id\" LIMIT 1) WHERE \"Id\" = @id",
            "relationship" => "UPDATE organization_relationships SET \"IsActive\" = FALSE WHERE \"Id\" = @id",
            "mapping" => "DELETE FROM role_permissions WHERE \"Id\" = @id",
            _ => "UPDATE permissions SET \"Name\" = 'removed.current.collect' WHERE \"Id\" = (SELECT \"PermissionId\" FROM role_permissions WHERE \"Id\" = @id)"
        };
        object id = revoke == "user" ? f.UserId.ToString("D") : revoke is "member" or "member-role" ? subject.MembershipId :
            revoke is "grant" or "grant-role" ? f.AccessGrantId : revoke == "relationship" ? subject.RelationshipId : subject.CollectMappingId;
        mutation.Parameters.AddWithValue("id", id);
        if (revoke is "member-role" or "grant-role") mutation.Parameters.AddWithValue("role", subject.RoleId);
        var admission = ObserveOccurrenceAsync(() => service.AdmitScheduledAsync(db, f.Target, command, ct)); Task<int>? revocation = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct); revocation = mutation.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(writer.ProcessID, ct); Assert.False(revocation.IsCompleted);
            await using (var outside = f.OpenTenant()) await AssertOccurrenceRowsAsync(outside, 0, 0, ct);
            gate.Release(); var committed = await admission.WaitAsync(TimeSpan.FromSeconds(20), ct);
            Assert.Null(committed.Error); Assert.Equal("Queued", committed.Value!.Outcome);
            Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct));
            await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 1, 1, ct);
            var denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => service.AdmitScheduledAsync(restart, f.Target, command, ct));
            Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.schedule.actor.denied", denied.Code);
            await AssertOccurrenceRowsAsync(restart, 1, 1, ct); Assert.Null(restart.Database.CurrentTransaction);
        }
        finally { gate.Release(); await admission; if (revocation is not null) await revocation; }
    }, direct);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_scheduled_source_or_legacy_revocation_waits_for_atomic_occurrence_commit_and_denies_replay(bool legacy) =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, legacy); var command = OccurrenceCommand(schedule);
        var service = OccurrenceService(f, clock); var gate = new CommitGate(); await using var db = f.OpenTenant(gate);
        await using var writer = await f.OpenConnectionAsync(legacy, ct); await using var mutation = writer.CreateCommand(); mutation.CommandTimeout = 30;
        mutation.CommandText = legacy
            ? "UPDATE artimation_connections SET \"Status\" = 'Disabled', \"ConcurrencyToken\" = @token WHERE \"Id\" = @id"
            : "UPDATE application_user_sync_sources SET \"ConcurrencyToken\" = @token WHERE \"Id\" = @id";
        mutation.Parameters.AddWithValue("token", Guid.NewGuid()); mutation.Parameters.AddWithValue("id", legacy ? f.LegacyId : f.SourceId);
        var pending = ObserveOccurrenceAsync(() => service.AdmitScheduledAsync(db, f.Target, command, ct)); Task<int>? revoke = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct); revoke = mutation.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(writer.ProcessID, ct); Assert.False(revoke.IsCompleted);
            gate.Release(); var committed = await pending.WaitAsync(TimeSpan.FromSeconds(20), ct); Assert.Null(committed.Error);
            Assert.Equal(1, await revoke.WaitAsync(TimeSpan.FromSeconds(15), ct));
            await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 1, 1, ct);
            var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.AdmitScheduledAsync(restart, f.Target, command, ct));
            Assert.Equal(legacy ? "artimation.connection.execution.invalid" : "artimation.connection.source.not_current", denied.Code);
            await AssertOccurrenceRowsAsync(restart, 1, 1, ct);
        }
        finally { gate.Release(); await pending; if (revoke is not null) await revoke; }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_scheduled_actor_borrows_target_fence_after_organization_disable_writer_is_queued(bool legacy) =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, legacy); var command = OccurrenceCommand(schedule);
        var gate = new OccurrenceActorAcquireGate(new ArtimationStoredActorAuthority(f.ControlPlanes, clock));
        var service = OccurrenceService(f, clock, actors: gate); await using var db = f.OpenTenant();
        await using var writer = await f.OpenConnectionAsync(false, ct); await using var disable = writer.CreateCommand(); disable.CommandTimeout = 30;
        disable.CommandText = "UPDATE organizations SET \"IsActive\" = FALSE WHERE \"Id\" = @id"; disable.Parameters.AddWithValue("id", f.Target);
        var pending = ObserveOccurrenceAsync(() => service.AdmitScheduledAsync(db, f.Target, command, ct)); Task<int>? revocation = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct); revocation = disable.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(writer.ProcessID, ct); Assert.False(revocation.IsCompleted);
            gate.Release(); var committed = await pending.WaitAsync(TimeSpan.FromSeconds(15), ct);
            Assert.Null(committed.Error); Assert.Equal("Queued", committed.Value!.Outcome);
            Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct));
            await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 1, 1, ct); Assert.Null(db.Database.CurrentTransaction);
        }
        finally { gate.Release(); await pending; if (revocation is not null) await revocation; }
    });

    [Fact]
    public Task PostgreSql_scheduled_provider_owner_is_canonical_distinct_and_its_queued_writer_does_not_self_deadlock_actor() =>
        RunOccurrenceOwnerAsync(async (f, subject, clock, owner, ct) =>
    {
        var scopes = new ScheduleOwnerScopes(f.ActorOrganizationId, owner);
        var publications = new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes, scopes);
        await using var recipeDb = new TenantDbContext(owner.Options<TenantDbContext>());
        var selection = await SeedTypedSchedulePublicationAsync(f, recipeDb, f.ActorOrganizationId, true, ct);
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, selection: selection, publications: publications);
        var gate = new OccurrenceActorAcquireGate(new ArtimationStoredActorAuthority(f.ControlPlanes, clock));
        var service = OccurrenceService(f, clock, publications, gate); await using var db = f.OpenTenant();
        await using var writer = await f.OpenConnectionAsync(false, ct); await using var disable = writer.CreateCommand(); disable.CommandTimeout = 30;
        disable.CommandText = "UPDATE organizations SET \"IsActive\" = FALSE WHERE \"Id\" = @id"; disable.Parameters.AddWithValue("id", f.ActorOrganizationId);
        var pending = ObserveOccurrenceAsync(() => service.AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct)); Task<int>? revocation = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct); revocation = disable.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(writer.ProcessID, ct); Assert.False(revocation.IsCompleted);
            gate.Release(); var committed = await pending.WaitAsync(TimeSpan.FromSeconds(15), ct);
            Assert.Null(committed.Error); Assert.Equal("Queued", committed.Value!.Outcome);
            Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct));
            await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 1, 1, ct);
            var binding = await restart.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct);
            Assert.Equal(f.Target, binding.TargetOrganizationId); Assert.Equal(f.ActorOrganizationId, binding.ActorOrganizationId);
            Assert.Equal(f.ActorOrganizationId, binding.RecipeOwnerOrganizationId); Assert.All(scopes.Requested, id => Assert.Equal(f.ActorOrganizationId, id));
            Assert.Empty(await recipeDb.ArtimationJobs.AsNoTracking().ToArrayAsync(ct)); Assert.Empty(await recipeDb.ArtimationRunAdmissions.AsNoTracking().ToArrayAsync(ct));
        }
        finally { gate.Release(); await pending; if (revocation is not null) await revocation; }
    });

    [Theory]
    [InlineData("grant")]
    [InlineData("relationship")]
    public Task PostgreSql_scheduled_actor_period_expiry_after_real_save_rolls_back_the_entire_occurrence(string expires) =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct); var gate = new OccurrenceSaveGate();
        DateTime deadline;
        await using (var central = f.OpenActorControl()) deadline = expires == "grant"
            ? (await central.ThirdPartyAccessGrants.SingleAsync(ct)).ExpiresAtUtc!.Value
            : (await central.OrganizationRelationships.SingleAsync(ct)).ExpiresAtUtc!.Value;
        await using var db = f.OpenTenant(gate); var service = OccurrenceService(f, clock);
        var pending = ObserveOccurrenceAsync(() => service.AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct));
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using (var outside = f.OpenTenant()) await AssertOccurrenceRowsAsync(outside, 0, 0, ct);
            clock.Now = deadline; gate.Release(); var denied = await pending.WaitAsync(TimeSpan.FromSeconds(20), ct);
            var error = Assert.IsType<ArtimationStoredActorAuthorityException>(denied.Error); Assert.Equal(409, error.StatusCode);
            Assert.Empty(db.ChangeTracker.Entries()); Assert.Null(db.Database.CurrentTransaction);
            await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 0, 0, ct);
            var root = await restart.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct);
            Assert.Equal(schedule.ConcurrencyToken, root.ConcurrencyToken); Assert.Equal(OccurrenceCommand(schedule).ScheduledForUtc, root.NextOccurrenceUtc);
        }
        finally { gate.Release(); await pending; }
    });

    [Fact]
    public Task PostgreSql_scheduled_actor_cancellation_after_save_rolls_back_and_releases_actual_user_and_tenant_fences() =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct); var gate = new OccurrenceSaveGate();
        using var canceled = CancellationTokenSource.CreateLinkedTokenSource(ct); await using var db = f.OpenTenant(gate);
        await using var writer = await f.OpenConnectionAsync(false, ct); await using var disable = writer.CreateCommand(); disable.CommandTimeout = 30;
        disable.CommandText = "UPDATE \"AspNetUsers\" SET \"IsActive\" = FALSE WHERE \"Id\" = @id"; disable.Parameters.AddWithValue("id", f.UserId.ToString("D"));
        var pending = ObserveOccurrenceAsync(() => OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), canceled.Token));
        Task<int>? revocation = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct); revocation = disable.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(writer.ProcessID, ct); Assert.False(revocation.IsCompleted);
            canceled.Cancel(); gate.Release(); var denied = await pending.WaitAsync(TimeSpan.FromSeconds(20), ct);
            Assert.IsAssignableFrom<OperationCanceledException>(denied.Error); Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct));
            Assert.Empty(db.ChangeTracker.Entries()); Assert.Null(db.Database.CurrentTransaction);
            await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 0, 0, ct);
            Assert.Equal(schedule.ConcurrencyToken, (await restart.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct)).ConcurrencyToken);
        }
        finally { canceled.Cancel(); gate.Release(); await pending; if (revocation is not null) await revocation; }
    });

    [Fact]
    public Task PostgreSql_scheduled_actor_original_wide_grant_narrowed_to_the_same_selected_assessment_does_not_authorize_timer() =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        subject = await AddOccurrenceAssessmentPermissionAsync(f, subject, ct); var assessment = await SeedOccurrenceAssessmentAsync(f, ct);
        var selection = ScheduleDraft(f).Selection with { AssessmentId = assessment };
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, selection: selection);
        await using (var before = f.OpenTenant())
        { var version = await before.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync(ct); Assert.Equal(assessment, version.AssessmentId); Assert.Null(version.AuthorizerAssessmentId); }
        await using (var writer = await f.OpenConnectionAsync(false, ct))
        {
            await using var narrow = writer.CreateCommand(); narrow.CommandText = "UPDATE third_party_access_grants SET \"AssessmentId\" = @assessment WHERE \"Id\" = @id";
            narrow.Parameters.AddWithValue("assessment", assessment); narrow.Parameters.AddWithValue("id", f.AccessGrantId); Assert.Equal(1, await narrow.ExecuteNonQueryAsync(ct));
        }
        await using (var central = f.OpenActorControl())
        {
            var foreground = await ArtimationPersistedActorAuthorityReader.ReadAtAsync(central,
                ActorSelection(subject.Current) with { AssessmentId = assessment }, clock.Now, ct);
            Assert.NotNull(foreground); Assert.Equal(assessment, foreground.AssessmentId);
            ArtimationRunAdmissionAuthority.Require(foreground, f.Target, assessment);
        }
        await using var db = f.OpenTenant();
        var denied = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct));
        Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.schedule.actor.denied", denied.Code);
        await AssertOccurrenceRowsAsync(db, 0, 0, ct); Assert.Equal(schedule.ConcurrencyToken, (await db.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct)).ConcurrencyToken);
    });
}