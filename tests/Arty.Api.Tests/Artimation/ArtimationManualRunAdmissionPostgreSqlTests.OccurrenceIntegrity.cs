using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData("occurrence")]
    [InlineData("receipt")]
    [InlineData("binding")]
    [InlineData("job-policy")]
    [InlineData("job-runtime")]
    public Task PostgreSql_scheduled_occurrence_corrupted_persisted_seals_or_job_policy_cannot_be_replayed(string corrupted) =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        await using var seed = f.OpenTenant(); var selection = await SeedTypedSchedulePublicationAsync(f, seed, f.Target, false, ct);
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, selection: selection);
        var command = OccurrenceCommand(schedule); var service = OccurrenceService(f, clock);
        ArtimationScheduledRunAdmissionResult committed;
        await using (var db = f.OpenTenant()) committed = await service.AdmitScheduledAsync(db, f.Target, command, ct);
        Guid originalToken;
        await using (var before = f.OpenTenant()) originalToken = (await before.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct)).ConcurrencyToken;
        await using (var writer = await f.OpenConnectionAsync(true, ct))
        {
            await using var mutation = writer.CreateCommand();
            // Unsupported trusted-store corruption must be rejected by the consumer, independently of ordinary immutable write guards.
            mutation.CommandText = corrupted switch
            {
                "occurrence" => "UPDATE artimation_run_schedule_occurrences SET \"Fingerprint\" = @hash WHERE \"Id\" = @id",
                "receipt" => "UPDATE artimation_run_admissions SET \"RequestFingerprint\" = @hash WHERE \"Id\" = @id",
                "binding" => "UPDATE artimation_execution_bindings SET \"ExecutionId\" = @execution WHERE \"Id\" = @id",
                "job-policy" => "UPDATE artimation_jobs SET \"MaxAttempts\" = 3 WHERE \"Id\" = @id",
                _ => "UPDATE artimation_jobs SET \"InitialVariablesJson\" = '{\"tenant\":\"tampered-data\"}'::jsonb WHERE \"Id\" = @id"
            };
            mutation.Parameters.AddWithValue("id", corrupted == "occurrence" ? committed.OccurrenceId : corrupted == "receipt" ? committed.Admission!.AdmissionId :
                corrupted == "binding" ? committed.Admission!.Job.ExecutionBindingId : committed.Admission!.Job.Id);
            if (corrupted is "occurrence" or "receipt") mutation.Parameters.AddWithValue("hash", new string('a', 64));
            if (corrupted == "binding") mutation.Parameters.AddWithValue("execution", Guid.NewGuid());
            Assert.Equal(1, await mutation.ExecuteNonQueryAsync(ct));
        }
        await using var restart = f.OpenTenant();
        var denied = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => service.AdmitScheduledAsync(restart, f.Target, command, ct));
        Assert.Equal(409, denied.StatusCode); Assert.Empty(restart.ChangeTracker.Entries()); Assert.Null(restart.Database.CurrentTransaction);
        await AssertOccurrenceRowsAsync(restart, 1, 1, ct);
        Assert.Equal(originalToken, (await restart.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct)).ConcurrencyToken);
    });

    [Fact]
    public Task PostgreSql_scheduled_occurrence_provider_recipe_wrong_persisted_owner_cannot_cross_its_canonical_scope() =>
        RunOccurrenceOwnerAsync(async (f, subject, clock, owner, ct) =>
    {
        var scopes = new ScheduleOwnerScopes(f.ActorOrganizationId, owner); var publications = new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes, scopes);
        await using var recipeDb = new TenantDbContext(owner.Options<TenantDbContext>());
        var selection = await SeedTypedSchedulePublicationAsync(f, recipeDb, f.ActorOrganizationId, true, ct);
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, selection: selection, publications: publications);
        await using (var writer = await owner.OpenAsync(ct))
        {
            await using var mutation = writer.CreateCommand();
            mutation.CommandText = "UPDATE artimation_definitions SET \"OwnerOrganizationId\" = @foreign WHERE \"Id\" = @id";
            mutation.Parameters.AddWithValue("foreign", f.ForeignTarget); mutation.Parameters.AddWithValue("id", schedule.Version.ArtimationDefinitionId);
            Assert.Equal(1, await mutation.ExecuteNonQueryAsync(ct));
        }
        await using var target = f.OpenTenant();
        var denied = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => OccurrenceService(f, clock, publications)
            .AdmitScheduledAsync(target, f.Target, OccurrenceCommand(schedule), ct));
        Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.run.recipe.invalid", denied.Code);
        await AssertOccurrenceRowsAsync(target, 0, 0, ct); Assert.All(scopes.Requested, id => Assert.Equal(f.ActorOrganizationId, id));
        Assert.Empty(await recipeDb.ArtimationJobs.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(schedule.ConcurrencyToken, (await target.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct)).ConcurrencyToken);
    });
}